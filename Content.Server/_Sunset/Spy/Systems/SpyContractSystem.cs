// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Maths.FixedPoint;
using Content.Server.Pinpointer;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Store.Systems;
using Content.Server.Emp;
using Content.Server.Station.Systems;
using Content.Server._Sunset.Spy.Components;
using Content.Server._Sunset.Spy.Events;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Pinpointer;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Content.Shared.Store.Components;
using Content.Shared.Whitelist;
using Content.Shared._Sunset.Spy;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Sunset.Spy.Systems;

/// <summary>
/// НОВАЯ МЕХАНИКА — ядро уникальной системы контрактов Spy (Bounty System).
///
/// Что НОВОГО (после расширения):
///  - принятие контракта через Spy Uplink (магазин как «доска контрактов»):
///    * листинг-СЛОТ по сложности (Easy/Medium/Hard) поднимает <see cref="SpyAcceptContractEvent"/>
///      c заданным <c>Difficulty</c> — система выбирает СЛУЧАЙНЫЙ контракт этой сложности,
///      у которого есть валидная цель на станции;
///    * листинг «Сбросить контракт» поднимает <see cref="SpyAbandonContractEvent"/>;
///  - четыре семейства контрактов: статичная слежка, слежка по близости (за экипажем/объектами),
///    саботаж устройств (с разными эффектами) и сбор данных;
///  - награда вычисляется автоматически из сложности (Easy/Medium/Hard => 50/100/200 SpyCredit)
///    и фиксируется на игроке в момент выдачи (<c>ActiveReward</c>);
///  - публичные методы <see cref="RollContract"/> и <see cref="ResetContracts"/> для админ-команд.
///
/// Что ПЕРЕИСПОЛЬЗОВАНО из существующих систем SS14:
///  - <see cref="StoreSystem"/> — выдача наград/валюты и UI аплинка;
///  - <see cref="PinpointerSystem"/> — визуальная подсказка цели (стрелка/дистанция);
///  - <see cref="SharedDoAfterSystem"/> — таймер слежки / установка устройства / скачивание данных;
///  - <see cref="EntityWhitelistSystem"/> — фильтрация допустимых целей;
///  - <see cref="BatterySystem"/>, <see cref="SharedDoorSystem"/>, <see cref="EmpSystem"/>,
///    <see cref="DamageableSystem"/> — эффекты саботажа;
///  - <see cref="SharedJobSystem"/>/<see cref="SharedMindSystem"/> — фильтр цели по должности.
///
/// Потокобезопасность: система — обычный <see cref="EntitySystem"/>; все обработчики
/// (события покупки, AfterInteract, DoAfter, Update) выполняются в основном потоке симуляции ECS.
/// Нет фоновых потоков, разделяемого изменяемого состояния и блокировок.
/// </summary>
public sealed class SpyContractSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly PinpointerSystem _pinpointer = default!;
    [Dependency] private readonly StoreSystem _store = default!;
    [Dependency] private readonly BatterySystem _battery = default!;
    [Dependency] private readonly PowerChargeSystem _powerCharge = default!;
    [Dependency] private readonly SharedDoorSystem _door = default!;
    [Dependency] private readonly EmpSystem _emp = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly StationSystem _station = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;

    /// <summary>
    /// НОВОЕ. Награда по умолчанию для каждой сложности. Используется, когда у контракта
    /// поле Reward == 0 («вычислить из сложности»). При необходимости легко правится здесь.
    /// ПЕРЕБАЛАНС ЭКОНОМИКИ: награды снижены (было 50/100/200), цены предметов в catalog.yml подняты.
    /// </summary>
    private static readonly Dictionary<SpyContractDifficulty, int> DifficultyReward = new()
    {
        [SpyContractDifficulty.Easy] = 25,
        [SpyContractDifficulty.Medium] = 50,
        [SpyContractDifficulty.Hard] = 100,
    };

    /// <summary>
    /// НОВОЕ. Вес сложности в очках репутации: насколько меняется репутация Spy при выполнении
    /// (плюс) или ручном сбросе (минус) контракта данной сложности. Чем тяжелее контракт —
    /// тем больше очков за выполнение и тем больнее штраф за резкий отказ.
    /// </summary>
    private static readonly Dictionary<SpyContractDifficulty, int> DifficultyReputation = new()
    {
        [SpyContractDifficulty.Easy] = 1,
        [SpyContractDifficulty.Medium] = 2,
        [SpyContractDifficulty.Hard] = 3,
    };

    /// <summary>
    /// НОВОЕ. На сколько процентов один пункт репутации меняет оплату (0.1 = +10% за пункт).
    /// </summary>
    private const float ReputationPayFactor = 0.1f;

    /// <summary>
    /// НОВОЕ. Нижняя граница множителя оплаты: даже при глубоко отрицательной репутации
    /// Spy получает не меньше четверти базовой награды за контракт.
    /// </summary>
    private const float MinPayMultiplier = 0.25f;

    // Параметры эффектов саботажа (вынесены для наглядности/тюнинга).
    private const float EmpEnergyConsumption = 100000f;
    private const float EmpDuration = 30f;
    private const float BreakDamage = 100000f;

    /// <summary>
    /// НОВОЕ. На сколько секунд эффект DisableMachine отключает зарядную машину
    /// (генератор гравитации) без её разрушения. 5 минут.
    /// </summary>
    private const float MachineLockoutSeconds = 300f;

    // Как часто (в секундах) перепроверять дистанцию для слежки по близости.
    private const float ProximityCheckInterval = 1f;

    public override void Initialize()
    {
        base.Initialize();

        // Интеграция со Store: «покупка» контракт-листинга => принятие контракта.
        SubscribeLocalEvent<SpyContractTrackerComponent, SpyAcceptContractEvent>(OnAcceptContract);
        // «Покупка» листинга сброса => отказ от текущего контракта.
        SubscribeLocalEvent<SpyContractTrackerComponent, SpyAbandonContractEvent>(OnAbandonContract);
        // Применение Spy Tracker на цель.
        SubscribeLocalEvent<SpyTrackerComponent, Content.Shared.Interaction.AfterInteractEvent>(OnTrackerAfterInteract);
        // Завершение работы трекера (короткий/длинный DoAfter).
        SubscribeLocalEvent<SpyContractTrackerComponent, SpyContractDoAfterEvent>(OnContractDoAfter);
        // НОВОЕ. Зачёт контракта-убийства: ловим смерть любой сущности (broadcast) и проверяем,
        // не была ли она целью убийства у кого-то из Spy, причём убил её именно этот Spy.
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
    }

    /// <summary>
    /// Принятие контракта из аплинка. Если уже есть активный контракт — отказ (нужно завершить
    /// или сбросить через листинг «Сбросить контракт»). Иначе:
    ///  - если задан Difficulty => выбираем случайный контракт этой сложности (слот «доски»);
    ///  - если задан Contract => принимаем конкретный контракт (старый путь/совместимость).
    /// </summary>
    private void OnAcceptContract(Entity<SpyContractTrackerComponent> spy, ref SpyAcceptContractEvent args)
    {
        if (spy.Comp.ActiveContract != null)
        {
            _popup.PopupEntity(Loc.GetString("spy-contract-already-active"), spy.Owner, spy.Owner, PopupType.MediumCaution);
            return;
        }

        if (args.Difficulty is { } difficulty)
        {
            RollContract(spy.Owner, difficulty);
            return;
        }

        if (args.Contract is { } contractId && _proto.TryIndex(contractId, out var contract))
            AssignSpecificContract(spy.Owner, contractId, contract);
    }

    /// <summary>
    /// Отказ от текущего контракта: чистим состояние и гасим пинпойнтер.
    /// </summary>
    private void OnAbandonContract(Entity<SpyContractTrackerComponent> spy, ref SpyAbandonContractEvent args)
    {
        if (spy.Comp.ActiveContract == null)
        {
            _popup.PopupEntity(Loc.GetString("spy-contract-nothing-to-abandon"), spy.Owner, spy.Owner);
            return;
        }

        // НОВОЕ. Резкий отказ от уже принятого контракта бьёт по репутации на вес его сложности.
        if (_proto.TryIndex(spy.Comp.ActiveContract.Value, out var contract))
            spy.Comp.Reputation -= GetReputationWeight(contract.Difficulty);

        ClearActiveContract(spy);
        _popup.PopupEntity(
            Loc.GetString("spy-contract-abandoned", ("reputation", spy.Comp.Reputation)),
            spy.Owner, spy.Owner, PopupType.Medium);
    }

    /// <summary>
    /// Применение Spy Tracker на цель. Поведение зависит от типа контракта:
    ///  - Sabotage/CollectData — короткий DoAfter (длительность из контракта), затем эффект/награда;
    ///  - Surveillance — длинный DoAfter «стоять рядом», прерывается при движении/уроне (как раньше);
    ///  - SurveillanceProximity — «установка жучка»: включает накопление времени в Update
    ///    (Spy может перемещаться, лишь бы оставался рядом с целью).
    /// </summary>
    private void OnTrackerAfterInteract(Entity<SpyTrackerComponent> tracker, ref Content.Shared.Interaction.AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target == null)
            return;

        if (!TryComp<SpyContractTrackerComponent>(args.User, out var state) || state.ActiveContract == null)
        {
            _popup.PopupEntity(Loc.GetString("spy-tracker-no-contract"), args.User, args.User);
            return;
        }

        if (!_proto.TryIndex(state.ActiveContract.Value, out var contract))
            return;

        // НОВОЕ. Убийство не выполняется трекером — только собственноручной смертью цели.
        if (contract.Type == SpyContractType.Assassinate)
        {
            _popup.PopupEntity(Loc.GetString("spy-tracker-assassinate-hint"), args.User, args.User, PopupType.MediumCaution);
            return;
        }

        // Цель должна совпадать с выбранной (или хотя бы подходить под whitelist+должность контракта).
        var valid = state.ActiveTarget == args.Target || IsValidTarget(contract, args.Target.Value);
        if (!valid)
        {
            _popup.PopupEntity(Loc.GetString("spy-tracker-wrong-target"), args.User, args.User, PopupType.MediumCaution);
            return;
        }

        // Все типы выполняются через DoAfter — так у игрока всегда есть видимый таймер-бар
        // (прогресс выполнения цели). Различается лишь поведение бара:
        //  - Surveillance (статичная) — длинный, прерывается движением/уроном (стоять рядом);
        //  - SurveillanceProximity — длинный, движение разрешено, но бар отменяется, если Spy
        //    уходит дальше радиуса контракта от цели (DistanceThreshold);
        //  - Sabotage/CollectData — короткий (длительность задаёт сам контракт).
        var isStaticSurveillance = contract.Type == SpyContractType.Surveillance;
        var isProximity = contract.Type == SpyContractType.SurveillanceProximity;
        var doAfter = new DoAfterArgs(
            EntityManager,
            args.User,
            TimeSpan.FromSeconds(contract.Duration),
            new SpyContractDoAfterEvent(),
            eventTarget: args.User,
            target: args.Target,
            used: tracker.Owner)
        {
            BreakOnMove = isStaticSurveillance,
            BreakOnDamage = isStaticSurveillance,
            NeedHand = true,
            MovementThreshold = 0.5f,
            // Для слежки по близости разрешаем перемещение, но удерживаем Spy у цели:
            // если он отойдёт дальше радиуса контракта — DoAfter (и таймер) прервётся.
            DistanceThreshold = isProximity ? contract.Radius : null,
        };

        if (_doAfter.TryStartDoAfter(doAfter))
        {
            _popup.PopupEntity(
                Loc.GetString(contract.Type switch
                {
                    SpyContractType.Sabotage => "spy-tracker-sabotage-start",
                    SpyContractType.CollectData => "spy-tracker-collect-start",
                    SpyContractType.SurveillanceProximity => "spy-tracker-proximity-start",
                    _ => "spy-tracker-surveillance-start",
                }),
                args.User, args.User);
            args.Handled = true;
        }
    }

    /// <summary>
    /// Завершение DoAfter (саботаж/сбор данных/статичная слежка) => общий путь выполнения.
    /// </summary>
    private void OnContractDoAfter(Entity<SpyContractTrackerComponent> spy, ref SpyContractDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || spy.Comp.ActiveContract == null)
            return;

        if (!_proto.TryIndex(spy.Comp.ActiveContract.Value, out var contract))
            return;

        CompleteContract(spy, contract, args.Target);
        args.Handled = true;
    }

    /// <summary>
    /// НОВОЕ. Обработчик смерти любой сущности (broadcast <see cref="MobStateChangedEvent"/>).
    /// Засчитывает контракт-убийство, если погибшая сущность была целью убийства у кого-то из Spy
    /// и причиной смерти (Origin) является сам этот Spy. Так контракт нельзя «закрыть» чужим
    /// убийством — только собственноручным.
    /// </summary>
    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;

        if (args.Origin is not { } killer)
            return;

        if (!TryComp<SpyContractTrackerComponent>(killer, out var state)
            || state.ActiveContract == null
            || state.ActiveTarget != args.Target)
            return;

        if (!_proto.TryIndex(state.ActiveContract.Value, out var contract)
            || contract.Type != SpyContractType.Assassinate)
            return;

        CompleteContract((killer, state), contract, args.Target);
    }

    /// <summary>
    /// НОВОЕ. Цикл слежки по близости: для каждого Spy с активным накоплением копим время,
    /// пока он в радиусе от цели на той же карте. Дистанцию проверяем не чаще раза в секунду.
    /// </summary>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<SpyContractTrackerComponent>();
        while (query.MoveNext(out var uid, out var state))
        {
            if (!state.SurveillanceActive || state.ActiveContract == null || state.ActiveTarget == null)
                continue;

            state.CheckAccumulator += frameTime;
            if (state.CheckAccumulator < ProximityCheckInterval)
                continue;

            var elapsed = state.CheckAccumulator;
            state.CheckAccumulator = 0f;

            if (!_proto.TryIndex(state.ActiveContract.Value, out var contract))
                continue;

            // Цель исчезла (например, удалена) — сбрасываем слежку.
            if (Deleted(state.ActiveTarget.Value))
            {
                ClearActiveContract((uid, state));
                _popup.PopupEntity(Loc.GetString("spy-contract-target-lost"), uid, uid, PopupType.MediumCaution);
                continue;
            }

            // Копим время только если Spy достаточно близко к цели.
            if (!InRange(uid, state.ActiveTarget.Value, contract.Radius))
                continue;

            state.Accumulated += elapsed;
            if (state.Accumulated >= contract.Duration)
                CompleteContract((uid, state), contract, state.ActiveTarget);
        }
    }

    /// <summary>
    /// Общий путь завершения контракта: применяем эффект саботажа (если есть),
    /// начисляем зафиксированную награду, увеличиваем счётчик выполненных, чистим состояние.
    /// </summary>
    private void CompleteContract(Entity<SpyContractTrackerComponent> spy, SpyContractPrototype contract, EntityUid? target)
    {
        ApplySabotage(contract, target);

        // ПЕРЕИСПОЛЬЗОВАНО: начисляем новую валюту в Spy Uplink через StoreSystem.
        RewardSpy(spy.Owner, spy.Comp.ActiveReward);

        spy.Comp.Completed += 1;

        // НОВОЕ. Растим репутацию на вес сложности выполненного контракта.
        spy.Comp.Reputation += GetReputationWeight(contract.Difficulty);

        var reward = spy.Comp.ActiveReward;
        var reputation = spy.Comp.Reputation;
        ClearActiveContract(spy);

        _popup.PopupEntity(
            Loc.GetString("spy-contract-completed", ("reward", reward), ("reputation", reputation)),
            spy.Owner, spy.Owner, PopupType.Large);
    }

    /// <summary>
    /// Применяет к цели эффект саботажа. Старое поле DrainBatteryOnComplete мапится на DrainBattery.
    /// </summary>
    private void ApplySabotage(SpyContractPrototype contract, EntityUid? target)
    {
        if (target is not { } uid)
            return;

        var effect = contract.SabotageEffect;
        if (effect == SpySabotageEffect.None && contract.DrainBatteryOnComplete)
            effect = SpySabotageEffect.DrainBattery; // совместимость со старыми контрактами

        switch (effect)
        {
            case SpySabotageEffect.DrainBattery:
                if (TryComp<BatteryComponent>(uid, out _))
                    _battery.SetCharge(uid, 0f);
                break;

            case SpySabotageEffect.BoltDoor:
                if (TryComp<DoorBoltComponent>(uid, out var bolt))
                    _door.SetBoltsDown((uid, bolt), true);
                break;

            case SpySabotageEffect.EmpPulse:
                _emp.DoEmpEffects(uid, EmpEnergyConsumption, EmpDuration);
                break;

            case SpySabotageEffect.BreakDevice:
                if (_proto.TryIndex<DamageTypePrototype>("Structural", out var structural))
                    _damageable.TryChangeDamage(uid, new DamageSpecifier(structural, FixedPoint2.New(BreakDamage)), ignoreResistances: true);
                break;

            // НОВОЕ. Временно отключаем зарядную машину (генератор гравитации) без разрушения:
            // мгновенно выключаем и обнуляем заряд, вешаем компонент блокировки на 5 минут.
            case SpySabotageEffect.DisableMachine:
                if (TryComp<PowerChargeComponent>(uid, out var charge))
                {
                    _powerCharge.SetSwitchedOn(uid, charge, false);
                    _powerCharge.SetCharge(charge, 0f);
                    EnsureComp<SpyMachineLockoutComponent>(uid).Remaining = MachineLockoutSeconds;
                }
                break;

            case SpySabotageEffect.None:
            default:
                break;
        }
    }

    /// <summary>
    /// НОВОЕ (публичный API для команд / SpyRuleSystem). Выдаёт Spy случайный контракт заданной
    /// сложности (или любой, если difficulty == null), у которого есть валидная цель на станции.
    /// Любой ранее активный контракт сбрасывается. Возвращает true, если контракт выдан.
    /// </summary>
    public bool RollContract(EntityUid spy, SpyContractDifficulty? difficulty)
    {
        if (!TryComp<SpyContractTrackerComponent>(spy, out var state))
            return false;

        // Собираем пары (контракт, конкретная цель) только для тех контрактов, цель которых
        // реально присутствует на карте Spy — так слот никогда не выдаст невыполнимое задание.
        var candidates = new List<(SpyContractPrototype Contract, EntityUid Target)>();
        foreach (var contract in _proto.EnumeratePrototypes<SpyContractPrototype>())
        {
            if (difficulty != null && contract.Difficulty != difficulty)
                continue;

            if (PickTarget(spy, contract) is { } target)
                candidates.Add((contract, target));
        }

        if (candidates.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("spy-contract-no-target"), spy, spy, PopupType.MediumCaution);
            return false;
        }

        var pick = _random.Pick(candidates);
        AssignContract((spy, state), pick.Contract, pick.Target);
        return true;
    }

    /// <summary>
    /// НОВОЕ (публичный API для команд). Полный сброс контрактов Spy: активный контракт и
    /// прогресс «зелёнки» обнуляются, пинпойнтер гаснет. Используется админ-командой сброса.
    /// </summary>
    public void ResetContracts(EntityUid spy)
    {
        if (!TryComp<SpyContractTrackerComponent>(spy, out var state))
            return;

        ClearActiveContract((spy, state));
        state.Completed = 0;
        state.Reputation = 0;
    }

    /// <summary>
    /// Принять конкретный контракт по ID (старый путь из каталога / админская выдача).
    /// </summary>
    private void AssignSpecificContract(EntityUid spy, ProtoId<SpyContractPrototype> id, SpyContractPrototype contract)
    {
        if (!TryComp<SpyContractTrackerComponent>(spy, out var state))
            return;

        var target = PickTarget(spy, contract);
        if (target == null)
        {
            _popup.PopupEntity(Loc.GetString("spy-contract-no-target"), spy, spy, PopupType.MediumCaution);
            return;
        }

        AssignContract((spy, state), contract, target.Value);
    }

    /// <summary>
    /// Назначает выбранный контракт и цель: фиксирует награду (из сложности), наводит пинпойнтер,
    /// сбрасывает таймеры слежки и показывает попап.
    /// </summary>
    private void AssignContract(Entity<SpyContractTrackerComponent> spy, SpyContractPrototype contract, EntityUid target)
    {
        spy.Comp.ActiveContract = contract.ID;
        spy.Comp.ActiveTarget = target;
        spy.Comp.ActiveReward = GetReward(contract, spy.Comp.Reputation);
        spy.Comp.SurveillanceActive = false;
        spy.Comp.Accumulated = 0f;
        spy.Comp.CheckAccumulator = 0f;

        PointPinpointer(spy.Owner, target);

        _popup.PopupEntity(
            Loc.GetString("spy-contract-accepted", ("name", Loc.GetString(contract.Name)), ("reputation", spy.Comp.Reputation)),
            spy.Owner, spy.Owner, PopupType.Medium);
    }

    /// <summary>
    /// Полностью очищает активный контракт (без сброса счётчика выполненных) и гасит пинпойнтер.
    /// </summary>
    private void ClearActiveContract(Entity<SpyContractTrackerComponent> spy)
    {
        spy.Comp.ActiveContract = null;
        spy.Comp.ActiveTarget = null;
        spy.Comp.ActiveReward = 0;
        spy.Comp.SurveillanceActive = false;
        spy.Comp.Accumulated = 0f;
        spy.Comp.CheckAccumulator = 0f;

        ClearPinpointer(spy.Owner);
    }

    /// <summary>
    /// Награда контракта: явный override (Reward &gt; 0) или значение по сложности,
    /// домноженное на множитель репутации Spy.
    /// РАСШИРЕНО: оплата = base × max(<see cref="MinPayMultiplier"/>, 1 + reputation × <see cref="ReputationPayFactor"/>).
    /// Базой считается явный Reward (если задан) либо значение из сложности.
    /// </summary>
    private int GetReward(SpyContractPrototype contract, int reputation)
    {
        var baseReward = contract.Reward > 0
            ? contract.Reward
            : DifficultyReward.GetValueOrDefault(contract.Difficulty);

        if (baseReward <= 0)
            return 0;

        var multiplier = MathF.Max(MinPayMultiplier, 1f + reputation * ReputationPayFactor);
        return Math.Max(1, (int) MathF.Round(baseReward * multiplier));
    }

    /// <summary>
    /// НОВОЕ. Вес сложности в очках репутации (для начисления/штрафа репутации).
    /// </summary>
    private int GetReputationWeight(SpyContractDifficulty difficulty)
    {
        return DifficultyReputation.GetValueOrDefault(difficulty, 1);
    }

    /// <summary>
    /// Начисляет SpyCredit в Spy Uplink, который носит игрок.
    /// </summary>
    private void RewardSpy(EntityUid spy, int reward)
    {
        if (reward <= 0)
            return;

        if (!TryFindItem<SpyUplinkComponent>(spy, out var uplink))
            return;

        if (!TryComp<StoreComponent>(uplink, out var store))
            return;

        var currency = new Dictionary<string, FixedPoint2> { { "SpyCredit", reward } };
        _store.TryAddCurrency(currency, uplink.Value, store);
    }

    /// <summary>
    /// Наводит Spy Pinpointer (если он есть в инвентаре) на цель.
    /// </summary>
    private void PointPinpointer(EntityUid spy, EntityUid target)
    {
        if (!TryFindItem<SpyPinpointerComponent>(spy, out var pin)
            || !TryComp<PinpointerComponent>(pin, out var pinComp))
            return;

        if (!pinComp.IsActive)
            _pinpointer.TogglePinpointer(pin.Value, pinComp);
        _pinpointer.SetTarget(pin.Value, target, pinComp);
    }

    /// <summary>
    /// Гасит Spy Pinpointer (если активен).
    /// </summary>
    private void ClearPinpointer(EntityUid spy)
    {
        if (TryFindItem<SpyPinpointerComponent>(spy, out var pin)
            && TryComp<PinpointerComponent>(pin, out var pinComp) && pinComp.IsActive)
        {
            _pinpointer.TogglePinpointer(pin.Value, pinComp);
        }
    }

    /// <summary>
    /// Проверяет, подходит ли сущность под контракт: whitelist + (опционально) фильтр должности.
    /// </summary>
    private bool IsValidTarget(SpyContractPrototype contract, EntityUid target)
    {
        if (contract.TargetWhitelist == null || !_whitelist.IsValid(contract.TargetWhitelist, target))
            return false;

        // ИСПРАВЛЕНО. Цель заказного убийства обязана быть живым персонажем (не труп/крит):
        // мёртвых и не-мобов в качестве цели убийства не выбираем.
        if (contract.Type == SpyContractType.Assassinate && !_mobState.IsAlive(target))
            return false;

        // Фильтр по должности (для слежки за конкретными членами экипажа).
        if (contract.TargetJobs.Count > 0)
        {
            if (!_mind.TryGetMind(target, out var mindId, out _))
                return false;
            if (!_jobs.MindTryGetJobId(mindId, out var job) || job == null)
                return false;
            if (!contract.TargetJobs.Contains(job.Value))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Проверяет, находится ли Spy в пределах указанного радиуса (в тайлах) от цели на той же карте.
    /// </summary>
    private bool InRange(EntityUid spy, EntityUid target, float radius)
    {
        var spyXform = Transform(spy);
        var targetXform = Transform(target);
        if (spyXform.MapID != targetXform.MapID || spyXform.MapID == MapId.Nullspace)
            return false;

        var delta = _xform.GetWorldPosition(spy) - _xform.GetWorldPosition(target);
        return delta.Length() <= radius;
    }

    /// <summary>
    /// Выбирает случайную допустимую цель контракта на той же карте, что и Spy
    /// (исключая самого Spy). Учитывает whitelist и фильтр должности.
    /// ИСПРАВЛЕНО: цель обязана находиться на станции (имеет owning station) — так контракт
    /// не выберет сущность, улетевшую за пределы станции (шаттл/космос/центком). Для убийства
    /// цель дополнительно обязана быть живым персонажем.
    /// </summary>
    private EntityUid? PickTarget(EntityUid spy, SpyContractPrototype contract)
    {
        if (contract.TargetWhitelist == null)
            return null;

        var spyMap = Transform(spy).MapID;
        var candidates = new List<EntityUid>();

        var query = AllEntityQuery<TransformComponent>();
        while (query.MoveNext(out var uid, out var xform))
        {
            if (uid == spy)
                continue;
            if (xform.MapID != spyMap)
                continue;
            if (!IsValidTarget(contract, uid))
                continue;
            // Цель должна быть на станции, а не за её пределами.
            if (!IsOnStation(uid))
                continue;

            candidates.Add(uid);
        }

        if (candidates.Count == 0)
            return null;

        return _random.Pick(candidates);
    }

    /// <summary>
    /// ИСПРАВЛЕНО. Проверяет, что сущность принадлежит станции (находится на станционной сетке),
    /// а не на шаттле/в космосе/на центкоме. Используется при выборе целей контрактов.
    /// </summary>
    private bool IsOnStation(EntityUid uid)
    {
        return _station.GetOwningStation(uid) != null;
    }

    /// <summary>
    /// Рекурсивно ищет предмет с компонентом <typeparamref name="T"/> в инвентаре/руках/рюкзаке.
    /// Используется, чтобы найти Spy Uplink или Spy Pinpointer у игрока.
    /// </summary>
    private bool TryFindItem<T>(EntityUid root, out EntityUid? found) where T : IComponent
    {
        found = null;
        var stack = new Stack<EntityUid>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var ent = stack.Pop();

            if (!TryComp<ContainerManagerComponent>(ent, out var manager))
                continue;

            foreach (var container in manager.Containers.Values)
            {
                foreach (var contained in container.ContainedEntities)
                {
                    if (HasComp<T>(contained))
                    {
                        found = contained;
                        return true;
                    }

                    stack.Push(contained);
                }
            }
        }

        return false;
    }
}

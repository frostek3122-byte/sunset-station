using Content.Server.Administration;
using Content.Server.Antag;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Heretic.EntitySystems;
using Content.Server.Popups;
using Content.Shared.Abilities.Homelander;
using Content.Shared.Antagonists.Homelander;
using Content.Shared.GameTicking;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.Antagonists.Homelander;

public sealed class HomelanderSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly HereticKnowledgeSystem _hereticKnowledge = default!;

    private const float ReputationRegenInterval = 1f;
    private const float HopeObjectiveRequiredTime = 600f; // 10 минут
    private const float DirtySecretsRequiredKills = 3;
    private const float NoOneEscapesRequiredKillPercentage = 0.7f;
    private float _accumulator = 0f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HomelanderComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<HomelanderComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<HomelanderComponent, EntityUnpausedEvent>(OnUnpaused);
        SubscribeLocalEvent<HomelanderComponent, MobStateChangedEvent>(OnMobStateChanged);

        // Подписываемся на сетевые события магазина
        SubscribeNetworkEvent<HomelanderShopOpenMessage>(OnShopOpen);
        SubscribeNetworkEvent<HomelanderPurchaseAbilityMessage>(OnPurchaseAbility);
    }

    private void OnInit(EntityUid uid, HomelanderComponent component, ComponentInit args)
    {
        // Устанавливаем случайную цель при инициализации
        component.CurrentObjective = (HomelanderObjectiveType)_random.Next(0, 3);
        
        // Инициализируем прогресс целей
        InitializeObjectiveProgress(uid, component);
        
        Dirty(uid, component);

        // Отправляем приветственное сообщение
        var message = Loc.GetString("homelander-welcome", ("objective", GetObjectiveName(component.CurrentObjective)));
        // TODO: Отправить сообщение игроку (требует интеграции с системой чата)

        // Объявляем по станции
        AnnounceHomelanderArrival(uid);
    }

    private void InitializeObjectiveProgress(EntityUid uid, HomelanderComponent component)
    {
        switch (component.CurrentObjective)
        {
            case HomelanderObjectiveType.Hope:
                component.HopeObjectiveStartTime = null;
                component.HopeObjectiveHeldTime = 0f;
                break;
            case HomelanderObjectiveType.DirtySecrets:
                component.DirtySecretsTargets = new HashSet<EntityUid>();
                component.DirtySecretsUnwitnessedKills = 0;
                break;
            case HomelanderObjectiveType.NoOneEscapes:
                component.NoOneEscapesInitialCrew = GetCrewCount();
                component.NoOneEscapesDestroyedSystems = new HashSet<string>();
                break;
        }
    }

    private int GetCrewCount()
    {
        var count = 0;
        var query = EntityQueryEnumerator<MobStateComponent>();
        while (query.MoveNext(out var uid, out var mobState))
        {
            if (HasComp<ActorComponent>(uid))
                count++;
        }
        return count;
    }

    private void OnShutdown(EntityUid uid, HomelanderComponent component, ComponentShutdown args)
    {
        // Очистка при удалении компонента
    }

    private void OnUnpaused(EntityUid uid, HomelanderComponent component, EntityUnpausedEvent args)
    {
        // Обработка паузы
    }

    private void OnMobStateChanged(EntityUid uid, HomelanderComponent component, MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
        {
            // Хоумлендер погиб
            // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < ReputationRegenInterval)
            return;

        _accumulator -= ReputationRegenInterval;

        var query = EntityQueryEnumerator<HomelanderComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            // Восстановление заряда V
            if (component.VCharge < component.MaxVCharge)
            {
                var regenRate = component.VChargeRegenRate;
                // Быстрее восстанавливается при высокой репутации
                if (component.Reputation >= 70)
                    regenRate *= 1.5f;
                else if (component.Reputation < 20)
                    regenRate *= 0.5f;

                component.VCharge = Math.Min(component.VCharge + regenRate, component.MaxVCharge);
                Dirty(uid, component);
            }

            // Проверка условий победы
            CheckVictoryConditions(uid, component, frameTime);
        }
    }

    private void AnnounceHomelanderArrival(EntityUid uid)
    {
        var announcement = Loc.GetString("homelander-arrival-announcement");
        _chat.DispatchGlobalAnnouncement(announcement, playSound: false, colorOverride: Color.Gold);
    }

    private string GetObjectiveName(HomelanderObjectiveType objective)
    {
        return objective switch
        {
            HomelanderObjectiveType.Hope => Loc.GetString("homelander-objective-hope"),
            HomelanderObjectiveType.DirtySecrets => Loc.GetString("homelander-objective-dirty-secrets"),
            HomelanderObjectiveType.NoOneEscapes => Loc.GetString("homelander-objective-no-one-escapes"),
            _ => "Unknown"
        };
    }

    private void CheckVictoryConditions(EntityUid uid, HomelanderComponent component, float frameTime)
    {
        switch (component.CurrentObjective)
        {
            case HomelanderObjectiveType.Hope:
                CheckHopeObjective(uid, component, frameTime);
                break;
            case HomelanderObjectiveType.DirtySecrets:
                CheckDirtySecretsObjective(uid, component);
                break;
            case HomelanderObjectiveType.NoOneEscapes:
                CheckNoOneEscapesObjective(uid, component);
                break;
        }
    }

    private void CheckHopeObjective(EntityUid uid, HomelanderComponent component, float frameTime)
    {
        // Цель: достичь репутации 95+ и держать 10 минут
        if (component.Reputation >= 95)
        {
            if (!component.HopeObjectiveStartTime.HasValue)
            {
                component.HopeObjectiveStartTime = (float?)_timing.CurTime.TotalSeconds;
                // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
            }

            component.HopeObjectiveHeldTime += frameTime;
            Dirty(uid, component);

            var remainingTime = HopeObjectiveRequiredTime - component.HopeObjectiveHeldTime;
            if (remainingTime <= 0)
            {
                // Победа!
                // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
                // TODO: Добавить логику победы
            }
            else if (remainingTime <= 60 && (int)remainingTime % 10 == 0)
            {
                // Уведомление каждую минуту
                // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
            }
        }
        else if (component.HopeObjectiveStartTime.HasValue)
        {
            // Репутация упала ниже 95, сбрасываем таймер
            component.HopeObjectiveStartTime = null;
            component.HopeObjectiveHeldTime = 0f;
            // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
            Dirty(uid, component);
        }
    }

    private void CheckDirtySecretsObjective(EntityUid uid, HomelanderComponent component)
    {
        // Цель: устранить 3 конкретных членов экипажа без свидетелей
        if (component.DirtySecretsUnwitnessedKills >= DirtySecretsRequiredKills)
        {
            // Победа!
            // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
            // TODO: Добавить логику победы
        }
    }

    private void CheckNoOneEscapesObjective(EntityUid uid, HomelanderComponent component)
    {
        // Цель: убить 70% экипажа или уничтожить ключевые системы
        var currentCrew = GetCrewCount();
        var killPercentage = 1.0 - ((double)currentCrew / component.NoOneEscapesInitialCrew);

        if (killPercentage >= NoOneEscapesRequiredKillPercentage)
        {
            // Победа!
            // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
            // TODO: Добавить логику победы
        }
    }

    /// <summary>
    /// Делает игрока Хоумлендером
    /// </summary>
    public void MakeHomelander(EntityUid uid)
    {
        if (HasComp<HomelanderComponent>(uid))
            return;

        var component = AddComp<HomelanderComponent>(uid);
        // TODO: Добавить роль антагониста (требует интеграции с системой антагонистов)

        // Выдаём стартовое снаряжение
        GiveStartingEquipment(uid);

        // Добавляем доступ к магазину еретика (Living Heart)
        if (!HasComp<HereticComponent>(uid))
        {
            var hereticComp = AddComp<HereticComponent>(uid);
            // Добавляем знание LivingHeart
            _hereticKnowledge.AddKnowledge(uid, hereticComp, "LivingHeart", silent: true);
        }
        else
        {
            var hereticComp = Comp<HereticComponent>(uid);
            // Добавляем знание LivingHeart
            _hereticKnowledge.AddKnowledge(uid, hereticComp, "LivingHeart", silent: true);
        }
    }

    private void GiveStartingEquipment(EntityUid uid)
    {
        // TODO: Выдать уникальный костюм Хоумлендера
        // TODO: Выдать поддельное удостоверение героя
        // TODO: Выдать молоко для антуража
    }

    /// <summary>
    /// Обрабатывает событие спасения экипажа
    /// </summary>
    public void OnRescueCrew(EntityUid uid, EntityUid target)
    {
        if (!TryComp<HomelanderComponent>(uid, out var component))
            return;

        component.RescueCount++;
        AddReputation(uid, 5, component);
        _popup.PopupEntity(Loc.GetString("homelander-rescue-reputation"), uid, uid);
    }

    /// <summary>
    /// Обрабатывает событие убийства
    /// </summary>
    public void OnKill(EntityUid uid, EntityUid target, bool witnessed)
    {
        if (!TryComp<HomelanderComponent>(uid, out var component))
            return;

        component.KillCount++;

        if (witnessed)
        {
            RemoveReputation(uid, 15, component);
            _popup.PopupEntity(Loc.GetString("homelander-kill-witnessed"), uid, uid);
        }
        else
        {
            RemoveReputation(uid, 5, component);
            
            // Если цель - DirtySecrets, увеличиваем счётчик убийств без свидетелей
            if (component.CurrentObjective == HomelanderObjectiveType.DirtySecrets)
            {
                component.DirtySecretsUnwitnessedKills++;
                Dirty(uid, component);
            }
        }
    }

    /// <summary>
    /// Добавляет репутацию
    /// </summary>
    public void AddReputation(EntityUid uid, int amount, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        component.Reputation = Math.Clamp(component.Reputation + amount, 0, 100);
        UpdateStatus(uid, component);
    }

    /// <summary>
    /// Убирает репутацию
    /// </summary>
    public void RemoveReputation(EntityUid uid, int amount, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        component.Reputation = Math.Clamp(component.Reputation - amount, 0, 100);
        UpdateStatus(uid, component);
    }

    /// <summary>
    /// Обновляет статус Хоумлендера
    /// </summary>
    public void UpdateStatus(EntityUid uid, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        var oldStatus = component.Status;

        if (component.Reputation >= 90)
            component.Status = HomelanderStatus.Idol;
        else if (component.Reputation >= 50)
            component.Status = HomelanderStatus.Hero;
        else if (component.Reputation >= 20)
            component.Status = HomelanderStatus.Suspicious;
        else
            component.Status = HomelanderStatus.Monster;

        // Обновляем визуальные эффекты
        component.CapeGlowing = component.Reputation >= 80;
        component.EyesGlowingRed = component.Reputation < 20;

        // Если статус изменился, уведомляем игрока
        if (oldStatus != component.Status)
        {
            var statusMessage = Loc.GetString($"homelander-status-{component.Status.ToString().ToLower()}");
            // TODO: Отправить сообщение игроку (требует интеграции с системой чата)
        }

        Dirty(uid, component);
    }

    /// <summary>
    /// Покупает способность
    /// </summary>
    public bool PurchaseAbility(EntityUid uid, string abilityId, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return false;

        if (!_prototype.TryIndex<HomelanderAbility>(abilityId, out var ability))
            return false;

        if (component.AbilityPoints < ability.Cost)
            return false;

        if (component.PurchasedAbilities.Contains(abilityId))
            return false;

        component.AbilityPoints -= ability.Cost;
        component.PurchasedAbilities.Add(abilityId);
        Dirty(uid, component);

        _popup.PopupEntity(Loc.GetString("homelander-ability-purchased", ("ability", ability.Name)), uid, uid);
        return true;
    }

    /// <summary>
    /// Открывает магазин способностей для игрока
    /// </summary>
    public void OpenShop(EntityUid uid)
    {
        if (!TryComp<HomelanderComponent>(uid, out var component))
            return;

        // Отправляем состояние магазина клиенту
        var state = new HomelanderShopStateMessage
        {
            AbilityPoints = component.AbilityPoints,
            VCharge = component.VCharge,
            MaxVCharge = component.MaxVCharge,
            PurchasedAbilities = component.PurchasedAbilities,
            Status = component.Status
        };

        RaiseNetworkEvent(state);
    }

    private void OnShopOpen(HomelanderShopOpenMessage msg, EntitySessionEventArgs args)
    {
        var uid = args.SenderSession.AttachedEntity;
        if (uid == null || !uid.Value.IsValid())
            return;

        if (!TryComp<HomelanderComponent>(uid.Value, out var component))
            return;

        // Отправляем состояние магазина клиенту
        var state = new HomelanderShopStateMessage
        {
            AbilityPoints = component.AbilityPoints,
            VCharge = component.VCharge,
            MaxVCharge = component.MaxVCharge,
            PurchasedAbilities = component.PurchasedAbilities,
            Status = component.Status
        };

        RaiseNetworkEvent(state, args.SenderSession);
    }

    private void OnPurchaseAbility(HomelanderPurchaseAbilityMessage msg, EntitySessionEventArgs args)
    {
        var uid = args.SenderSession.AttachedEntity;
        if (uid == null || !uid.Value.IsValid())
            return;

        if (!TryComp<HomelanderComponent>(uid.Value, out var component))
            return;

        if (PurchaseAbility(uid.Value, msg.AbilityId, component))
        {
            // Отправляем обновлённое состояние клиенту
            var state = new HomelanderShopStateMessage
            {
                AbilityPoints = component.AbilityPoints,
                VCharge = component.VCharge,
                MaxVCharge = component.MaxVCharge,
                PurchasedAbilities = component.PurchasedAbilities,
                Status = component.Status
            };

            RaiseNetworkEvent(state, args.SenderSession);
        }
    }
}

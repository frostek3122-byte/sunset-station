// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Roles;
using Content.Shared.Whitelist;
using Robust.Shared.Prototypes;

namespace Content.Shared._Sunset.Spy;

/// <summary>
/// НОВАЯ МЕХАНИКА (Spy Bounty System).
/// Описывает шаблон одного контракта Spy. Контракты — это уникальная цель-система Spy,
/// отличная от целей трейтора/вора: их не назначают в начале раунда, а игрок сам
/// принимает их через Spy Uplink (магазин выступает «доской контрактов»).
///
/// Сам прототип хранит только описание контракта. Выбор конкретной цели на станции,
/// выдача награды и отслеживание прогресса делает <c>SpyContractSystem</c> на сервере.
///
/// РАСШИРЕНО: к контракту добавлены уровень сложности (<see cref="Difficulty"/>),
/// тип эффекта саботажа (<see cref="SabotageEffect"/>), радиус слежки (<see cref="Radius"/>)
/// и фильтр цели по должности (<see cref="TargetJobs"/>). Награда теперь по умолчанию
/// вычисляется из сложности (см. <c>SpyContractSystem.GetReward</c>), поэтому поле
/// <see cref="Reward"/> стало необязательным override'ом.
/// </summary>
[Prototype("spyContract")]
public sealed partial class SpyContractPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Тип контракта определяет, как он выполняется (см. <see cref="SpyContractType"/>).
    /// YAML-ключ — "contractType", чтобы не конфликтовать с дискриминатором прототипа "type".
    /// </summary>
    [DataField("contractType")]
    public SpyContractType Type = SpyContractType.Surveillance;

    /// <summary>
    /// НОВОЕ. Уровень сложности контракта. От него по умолчанию зависит размер награды
    /// (Easy/Medium/Hard => 50/100/200 SpyCredit, см. <c>SpyContractSystem</c>), а также
    /// то, в каком слоте аплинка («доски контрактов») контракт может выпасть при рандоме.
    /// </summary>
    [DataField]
    public SpyContractDifficulty Difficulty = SpyContractDifficulty.Medium;

    /// <summary>
    /// Локализованное короткое имя (для попапов/брифинга).
    /// </summary>
    [DataField]
    public LocId Name = string.Empty;

    /// <summary>
    /// Локализованное описание.
    /// </summary>
    [DataField]
    public LocId Description = string.Empty;

    /// <summary>
    /// Награда в валюте SpyCredit, начисляемая в Spy Uplink при выполнении.
    /// РАСШИРЕНО: значение 0 (по умолчанию) означает «вычислить из <see cref="Difficulty"/>».
    /// Любое положительное значение — явный override награды для этого контракта.
    /// </summary>
    [DataField]
    public int Reward = 0;

    /// <summary>
    /// Сколько секунд нужно «работать» Spy Tracker'ом рядом с целью.
    /// Для слежки — это длительное удержание рядом (по умолчанию 5 минут),
    /// для саботажа/сбора данных — короткая установка/скачивание.
    /// </summary>
    [DataField]
    public float Duration = 300f;

    /// <summary>
    /// НОВОЕ. Радиус (в тайлах), в пределах которого Spy должен оставаться рядом с целью
    /// для контрактов типа <see cref="SpyContractType.SurveillanceProximity"/>. Время копится,
    /// только пока Spy находится в этом радиусе от цели; используется при «слежке за экипажем»
    /// (цель может двигаться) и «слежке за объектами».
    /// </summary>
    [DataField]
    public float Radius = 3f;

    /// <summary>
    /// Какие сущности на станции могут выступать целью этого контракта.
    /// Переиспользуем стандартный <see cref="EntityWhitelist"/> (как у пинпойнтера/целей).
    /// </summary>
    [DataField]
    public EntityWhitelist? TargetWhitelist;

    /// <summary>
    /// НОВОЕ. Опциональный фильтр цели по должности (например, слежка именно за Капитаном
    /// или Главой СБ). Применяется поверх <see cref="TargetWhitelist"/>: если список не пуст,
    /// цель обязана иметь разум с одной из перечисленных должностей. Должность определяется
    /// через <c>SharedJobSystem.MindTryGetJobId</c>.
    /// </summary>
    [DataField]
    public List<ProtoId<JobPrototype>> TargetJobs = new();

    /// <summary>
    /// НОВОЕ. Эффект, применяемый к цели при завершении контракта-саботажа
    /// (см. <see cref="SpySabotageEffect"/>). Для не-саботажных контрактов оставляйте
    /// <see cref="SpySabotageEffect.None"/>.
    /// </summary>
    [DataField]
    public SpySabotageEffect SabotageEffect = SpySabotageEffect.None;

    /// <summary>
    /// Совместимость со старыми контрактами: если true и цель — батарея/SMES, при выполнении
    /// она будет разряжена. Эквивалентно <see cref="SpySabotageEffect.DrainBattery"/>; новые
    /// контракты должны использовать <see cref="SabotageEffect"/>.
    /// </summary>
    [DataField]
    public bool DrainBatteryOnComplete;
}

/// <summary>
/// Тип контракта Spy. Определяет, как именно выполняется контракт в <c>SpyContractSystem</c>.
/// </summary>
public enum SpyContractType : byte
{
    /// <summary>
    /// Слежка (статичная): установить «жучок» (Spy Tracker) рядом с целью и продержаться
    /// рядом заданное время. Реализуется длинным DoAfter, прерывающимся при отходе/движении.
    /// Существующий тип — оставлен без изменений ради совместимости.
    /// </summary>
    Surveillance,

    /// <summary>
    /// Саботаж: применить Spy Tracker на устройство (SMES, дверь, генератор) — короткий DoAfter,
    /// после которого к цели применяется <see cref="SpyContractPrototype.SabotageEffect"/>.
    /// </summary>
    Sabotage,

    /// <summary>
    /// НОВОЕ. Слежка по близости: после установки жучка на цель время копится, пока Spy
    /// остаётся в радиусе <see cref="SpyContractPrototype.Radius"/> от цели. В отличие от
    /// <see cref="Surveillance"/>, Spy может перемещаться — поэтому подходит для слежки за
    /// движущимися членами экипажа и за объектами без необходимости стоять на месте.
    /// </summary>
    SurveillanceProximity,

    /// <summary>
    /// НОВОЕ. Сбор данных: применить Spy Tracker на источник данных (ID-карта, research-сервер,
    /// консоль связи) — короткий DoAfter «скачивания», после которого начисляется награда.
    /// Цель не повреждается (отличие от саботажа).
    /// </summary>
    CollectData,

    /// <summary>
    /// НОВОЕ. Заказное убийство: цель — конкретный член экипажа (фильтр по должности через
    /// <see cref="SpyContractPrototype.TargetJobs"/>). Контракт засчитывается, только если цель
    /// умирает (переходит в <see cref="Content.Shared.Mobs.MobState.Dead"/>) и причиной смерти
    /// (Origin) является сам Spy. Spy Tracker не используется — выполнение отслеживается через
    /// <c>MobStateChangedEvent</c> в <c>SpyContractSystem</c>.
    /// </summary>
    Assassinate,
}

/// <summary>
/// НОВОЕ. Уровень сложности контракта. Влияет на награду и на слот «доски контрактов».
/// </summary>
public enum SpyContractDifficulty : byte
{
    Easy,
    Medium,
    Hard,
}

/// <summary>
/// НОВОЕ. Эффект, применяемый к цели при завершении контракта-саботажа.
/// Каждый вариант реализуется в <c>SpyContractSystem.CompleteContract</c> через
/// переиспользование штатных систем SS14 (батарея/двери/ЭМИ/урон).
/// </summary>
public enum SpySabotageEffect : byte
{
    /// <summary>Эффект не применяется (например, для слежки/сбора данных).</summary>
    None,

    /// <summary>Разрядить батарею цели в ноль (SMES, APC). Переиспользует BatterySystem.</summary>
    DrainBattery,

    /// <summary>Заблокировать дверь болтами. Переиспользует SharedDoorSystem.</summary>
    BoltDoor,

    /// <summary>Кратковременный ЭМИ-импульс по цели. Переиспользует EmpSystem.</summary>
    EmpPulse,

    /// <summary>Нанести устройству большой урон («сломать»). Переиспользует DamageableSystem.</summary>
    BreakDevice,

    /// <summary>
    /// НОВОЕ. Временно отключить зарядную машину (генератор гравитации) без разрушения:
    /// машина выключается на <c>SpyContractSystem.MachineLockoutSeconds</c> секунд и не может быть
    /// включена вручную, после чего сама включается. Реализуется через SpyMachineLockoutComponent.
    /// </summary>
    DisableMachine,
}

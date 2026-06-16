using Content.Shared.GameTicking;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Antagonists.Homelander;

/// <summary>
/// Статус Хоумлендера
/// </summary>
public enum HomelanderStatus
{
    Idol,       // Кумир (90+ репутации)
    Hero,       // Герой (50-89 репутации)
    Suspicious, // Подозрительный (20-49 репутации)
    Monster     // Монстр (<20 репутации)
}

/// <summary>
/// Тип цели Хоумлендера
/// </summary>
public enum HomelanderObjectiveType
{
    Hope,           // Надежда - достичь репутации 95+ и держать 10 минут
    DirtySecrets,   // Грязные секреты - устранить 3 членов экипажа без свидетелей
    NoOneEscapes    // Никто не сбежит - убить 70% экипажа
}

/// <summary>
/// Компонент Хоумлендера
/// </summary>
[RegisterComponent]
[NetworkedComponent]
public sealed partial class HomelanderComponent : Component
{
    /// <summary>
    /// Текущая репутация (0-100)
    /// </summary>
    [DataField]
    public int Reputation { get; set; } = 50;

    /// <summary>
    /// Текущий статус
    /// </summary>
    [DataField]
    public HomelanderStatus Status { get; set; } = HomelanderStatus.Hero;

    /// <summary>
    /// Текущая цель
    /// </summary>
    [DataField]
    public HomelanderObjectiveType CurrentObjective { get; set; }

    /// <summary>
    /// Заряд V (0-100)
    /// </summary>
    [DataField]
    public float VCharge { get; set; } = 100f;

    /// <summary>
    /// Максимальный заряд V
    /// </summary>
    [DataField]
    public float MaxVCharge { get; set; } = 100f;

    /// <summary>
    /// Скорость восстановления заряда V
    /// </summary>
    [DataField]
    public float VChargeRegenRate { get; set; } = 2f;

    /// <summary>
    /// Очки способностей
    /// </summary>
    [DataField]
    public int AbilityPoints { get; set; } = 5;

    /// <summary>
    /// Купленные способности
    /// </summary>
    [DataField]
    public HashSet<string> PurchasedAbilities { get; set; } = new();

    /// <summary>
    /// Перезарядки способностей (abilityId -> время окончания перезарядки)
    /// </summary>
    [DataField]
    public Dictionary<string, float> AbilityCooldowns { get; set; } = new();

    /// <summary>
    /// Количество спасённых экипажей
    /// </summary>
    [DataField]
    public int RescueCount { get; set; }

    /// <summary>
    /// Количество убийств
    /// </summary>
    [DataField]
    public int KillCount { get; set; }

    /// <summary>
    /// Светится ли плащ
    /// </summary>
    [DataField]
    public bool CapeGlowing { get; set; }

    /// <summary>
    /// Светятся ли глаза красным
    /// </summary>
    [DataField]
    public bool EyesGlowingRed { get; set; }

    // Поля для отслеживания прогресса целей

    /// <summary>
    /// Время начала удержания репутации (для цели Hope)
    /// </summary>
    [DataField]
    public float? HopeObjectiveStartTime { get; set; }

    /// <summary>
    /// Общее время удержания репутации 95+ (для цели Hope)
    /// </summary>
    [DataField]
    public float HopeObjectiveHeldTime { get; set; }

    /// <summary>
    /// Цели для убийства (для цели DirtySecrets)
    /// </summary>
    [DataField]
    public HashSet<EntityUid> DirtySecretsTargets { get; set; } = new();

    /// <summary>
    /// Убийства без свидетелей (для цели DirtySecrets)
    /// </summary>
    [DataField]
    public int DirtySecretsUnwitnessedKills { get; set; }

    /// <summary>
    /// Начальное количество экипажа (для цели NoOneEscapes)
    /// </summary>
    [DataField]
    public int NoOneEscapesInitialCrew { get; set; }

    /// <summary>
    /// Уничтоженные ключевые системы (для цели NoOneEscapes)
    /// </summary>
    [DataField]
    public HashSet<string> NoOneEscapesDestroyedSystems { get; set; } = new();
}

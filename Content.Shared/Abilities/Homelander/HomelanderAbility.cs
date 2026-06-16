using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Abilities.Homelander;

/// <summary>
/// Прототип способности Хоумлендера
/// </summary>
[Prototype("homelanderAbility")]
public sealed partial class HomelanderAbility : IPrototype
{
    [IdDataField]
    public string ID { get; set; } = default!;

    [DataField]
    public string Name { get; set; } = string.Empty;

    [DataField]
    public string Description { get; set; } = string.Empty;

    [DataField]
    public float VCost { get; set; }

    [DataField]
    public int Cost { get; set; }

    [DataField]
    public float Damage { get; set; }

    [DataField]
    public float Cooldown { get; set; }

    [DataField]
    public float Duration { get; set; }

    [DataField]
    public float Range { get; set; }

    [DataField]
    public string? EffectType { get; set; }
}

public static class HomelanderAbilities
{
    public const string SuperStrength = "HomelanderSuperStrength";
    public const string Flight = "HomelanderFlight";
    public const string HeatVision = "HomelanderHeatVision";
    public const string XRayVision = "HomelanderXRayVision";
    public const string Invulnerability = "HomelanderInvulnerability";
    public const string SuperSpeed = "HomelanderSuperSpeed";
    public const string SuperHearing = "HomelanderSuperHearing";
    public const string FreezeBreath = "HomelanderFreezeBreath";
}

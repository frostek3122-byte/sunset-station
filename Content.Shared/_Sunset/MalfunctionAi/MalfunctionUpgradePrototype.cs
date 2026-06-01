using Content.Goobstation.Maths.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Sunset.MalfunctionAi;

/// <summary>
/// Prototype for Malfunction AI upgrades.
/// Defines tiered abilities that can be purchased with processing points.
/// </summary>
[Prototype("malfunctionUpgrade")]
public sealed partial class MalfunctionUpgradePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Localized name of the upgrade.
    /// </summary>
    [DataField(required: true)]
    public LocId Name = string.Empty;

    /// <summary>
    /// Localized description of the upgrade.
    /// </summary>
    [DataField(required: true)]
    public LocId Description = string.Empty;

    /// <summary>
    /// Processing point cost to purchase this upgrade.
    /// </summary>
    [DataField(required: true)]
    public FixedPoint2 Cost = FixedPoint2.Zero;

    /// <summary>
    /// Tier of the upgrade (1-4). Used for UI grouping and gating.
    /// </summary>
    [DataField(required: true)]
    public int Tier = 1;

    /// <summary>
    /// Icon sprite for the upgrade.
    /// </summary>
    [DataField]
    public SpriteSpecifier? Icon;

    /// <summary>
    /// Action entity prototypes to grant when this upgrade is purchased.
    /// </summary>
    [DataField]
    public List<EntProtoId> GrantActions = new();

    /// <summary>
    /// Prerequisite upgrade IDs that must be purchased first.
    /// </summary>
    [DataField]
    public List<ProtoId<MalfunctionUpgradePrototype>> Prerequisites = new();

    /// <summary>
    /// Components to add to the AI entity when purchased (optional).
    /// </summary>
    [DataField]
    public ComponentRegistry? Components;
}

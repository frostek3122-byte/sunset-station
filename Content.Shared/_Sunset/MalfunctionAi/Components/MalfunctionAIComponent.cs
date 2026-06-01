using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Silicons.Laws;
using Robust.Shared.Prototypes;

namespace Content.Shared._Sunset.MalfunctionAi.Components;

/// <summary>
/// Marks an AI entity as a Malfunction AI antagonist.
/// Tracks processing points, purchased upgrades, backup cores, and enslaved borgs.
/// State is server-authoritative; the client receives all UI data through the
/// <see cref="MalfunctionAiBuiState"/> bound user interface state.
/// </summary>
[RegisterComponent]
public sealed partial class MalfunctionAIComponent : Component
{
    /// <summary>
    /// Current available processing points.
    /// </summary>
    [DataField]
    public FixedPoint2 Points = FixedPoint2.Zero;

    /// <summary>
    /// Total points spent on upgrades.
    /// </summary>
    [DataField]
    public FixedPoint2 SpentPoints = FixedPoint2.Zero;

    /// <summary>
    /// Points gained per second passively.
    /// </summary>
    [DataField]
    public FixedPoint2 PointsPerSecond = 0.5f;

    /// <summary>
    /// Accumulator for fractional point gains.
    /// </summary>
    [DataField]
    public float Accumulator = 0f;

    /// <summary>
    /// Set of purchased upgrade prototype IDs.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<MalfunctionUpgradePrototype>> PurchasedUpgrades = new();

    /// <summary>
    /// List of backup core entity UIDs.
    /// </summary>
    [DataField]
    public List<EntityUid> BackupCores = new();

    /// <summary>
    /// Set of enslaved borg entity UIDs.
    /// </summary>
    [DataField]
    public HashSet<EntityUid> EnslavedBorgs = new();

    /// <summary>
    /// The silicon lawset granted to this AI on antag selection.
    /// </summary>
    [DataField]
    public ProtoId<Silicons.Laws.SiliconLawsetPrototype> Lawset = "MalfunctionAI";

    /// <summary>
    /// Points awarded for enslaving a borg.
    /// </summary>
    [DataField]
    public FixedPoint2 BorgSubjugationPoints = 50;

    /// <summary>
    /// Points awarded for building a backup core.
    /// </summary>
    [DataField]
    public FixedPoint2 CoreBuildPoints = 100;
}

/// <summary>
/// Marks a core entity as a Malfunction AI backup core.
/// </summary>
[RegisterComponent]
public sealed partial class MalfunctionCoreComponent : Component
{
    /// <summary>
    /// The Malfunction AI that owns this core.
    /// </summary>
    [DataField]
    public EntityUid? OwnerAi;

    /// <summary>
    /// Whether this core is currently active (registered as a backup point).
    /// </summary>
    [DataField]
    public bool IsActive;
}

/// <summary>
/// Marks a borg as enslaved by a Malfunction AI.
/// </summary>
[RegisterComponent]
public sealed partial class MalfunctionSlavedBorgComponent : Component
{
    /// <summary>
    /// The Malfunction AI that enslaved this borg.
    /// </summary>
    [DataField]
    public EntityUid? MasterAi;
}

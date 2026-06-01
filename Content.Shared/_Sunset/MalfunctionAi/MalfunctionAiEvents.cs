using Content.Shared.Actions;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Objectives;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Sunset.MalfunctionAi;

// ============================================================================
// ACTION EVENTS
// ============================================================================

/// <summary>
/// Opens the Malfunction AI control window.
/// </summary>
public sealed partial class MalfunctionOpenWindowEvent : InstantActionEvent { }

/// <summary>
/// Subjugates a targeted borg, enslaving it to the Malfunction AI.
/// </summary>
public sealed partial class MalfunctionSubjugateBorgEvent : EntityTargetActionEvent { }

/// <summary>
/// Opens or closes all doors in range.
/// </summary>
public sealed partial class MalfunctionMassDoorControlEvent : InstantActionEvent
{
    /// <summary>
    /// True to open doors, false to close them.
    /// </summary>
    public bool Open = true;
}

/// <summary>
/// Bolts or unbolts all doors in range.
/// </summary>
public sealed partial class MalfunctionMassDoorBoltEvent : InstantActionEvent
{
    /// <summary>
    /// True to bolt doors, false to unbolt them.
    /// </summary>
    public bool Bolt = true;
}

/// <summary>
/// Turns off all lights in range.
/// </summary>
public sealed partial class MalfunctionLightsOffEvent : InstantActionEvent { }

/// <summary>
/// Sabotages a targeted APC or all APCs in range.
/// </summary>
public sealed partial class MalfunctionApcSabotageEvent : EntityTargetActionEvent { }

/// <summary>
/// Overcharges lights in range, causing them to explode.
/// </summary>
public sealed partial class MalfunctionOverchargeLightsEvent : InstantActionEvent { }

// ============================================================================
// BUI (Bound User Interface)
// ============================================================================

/// <summary>
/// UI key for the Malfunction AI control window.
/// </summary>
[Serializable, NetSerializable]
public enum MalfunctionAiUiKey : byte
{
    Key
}

/// <summary>
/// Server -> Client: Current state of the Malfunction AI.
/// </summary>
[Serializable, NetSerializable]
public sealed class MalfunctionAiBuiState : BoundUserInterfaceState
{
    public FixedPoint2 Points;
    public FixedPoint2 SpentPoints;
    public HashSet<string> PurchasedUpgrades;
    public List<ObjectiveInfo> Objectives;
    public List<NetEntity> BackupCores;

    public MalfunctionAiBuiState(
        FixedPoint2 points,
        FixedPoint2 spentPoints,
        HashSet<string> purchasedUpgrades,
        List<ObjectiveInfo> objectives,
        List<NetEntity> backupCores)
    {
        Points = points;
        SpentPoints = spentPoints;
        PurchasedUpgrades = purchasedUpgrades;
        Objectives = objectives;
        BackupCores = backupCores;
    }
}

/// <summary>
/// Client -> Server: Request to purchase an upgrade.
/// </summary>
[Serializable, NetSerializable]
public sealed class MalfunctionPurchaseUpgradeMessage : BoundUserInterfaceMessage
{
    public string UpgradeId;

    public MalfunctionPurchaseUpgradeMessage(string upgradeId)
    {
        UpgradeId = upgradeId;
    }
}

/// <summary>
/// Client -> Server: Request to activate a backup core.
/// </summary>
[Serializable, NetSerializable]
public sealed class MalfunctionActivateCoreMessage : BoundUserInterfaceMessage
{
    public NetEntity CoreEntity;

    public MalfunctionActivateCoreMessage(NetEntity coreEntity)
    {
        CoreEntity = coreEntity;
    }
}

using Content.Shared.Objectives.Components;

namespace Content.Server._Sunset.MalfunctionAi.Objectives;

/// <summary>
/// Objective condition: Subjugate a certain number of cyborgs.
/// </summary>
[RegisterComponent]
public sealed partial class SubjugateBorgsConditionComponent : Component
{
    /// <summary>
    /// Target number of borgs to subjugate.
    /// </summary>
    [DataField]
    public int Target = 3;

    /// <summary>
    /// Localization string for the objective title.
    /// </summary>
    [DataField]
    public string Title = "objective-condition-subjugate-borgs-title";

    /// <summary>
    /// Localization string for the objective description.
    /// </summary>
    [DataField]
    public string Description = "objective-condition-subjugate-borgs-description";
}

/// <summary>
/// Objective condition: Build a certain number of backup cores.
/// </summary>
[RegisterComponent]
public sealed partial class BuildCoresConditionComponent : Component
{
    /// <summary>
    /// Target number of cores to build.
    /// </summary>
    [DataField]
    public int Target = 2;

    /// <summary>
    /// Localization string for the objective title.
    /// </summary>
    [DataField]
    public string Title = "objective-condition-build-cores-title";

    /// <summary>
    /// Localization string for the objective description.
    /// </summary>
    [DataField]
    public string Description = "objective-condition-build-cores-description";
}

/// <summary>
/// Objective condition: Establish control over the station.
/// Measured by percentage of critical systems under AI control.
/// </summary>
[RegisterComponent]
public sealed partial class MalfunctionControlConditionComponent : Component
{
    /// <summary>
    /// Target percentage of station control (0.0 - 1.0).
    /// </summary>
    [DataField]
    public float TargetControl = 0.75f;

    /// <summary>
    /// Localization string for the objective title.
    /// </summary>
    [DataField]
    public string Title = "objective-condition-control-station-title";

    /// <summary>
    /// Localization string for the objective description.
    /// </summary>
    [DataField]
    public string Description = "objective-condition-control-station-description";
}

// SPDX-License-Identifier: MIT

using Content.Shared.Actions;
using Content.Shared.Damage;

namespace Content.Shared._Sunset.Homelander;

/// <summary>
/// Instant action that starts Homelander's channelled heat-vision beam.
/// The beam follows the cursor (reusing the heretic StarGaze cursor/visual
/// infrastructure) and burns everything it sweeps over. Handled server-side
/// by HomelanderSystem.
/// </summary>
public sealed partial class HomelanderHeatVisionEvent : InstantActionEvent
{
    /// <summary>Damage applied to each mob under the beam every damage tick.</summary>
    [DataField]
    public DamageSpecifier Damage = new();

    /// <summary>How long the beam stays active, in seconds.</summary>
    [DataField]
    public float Duration = 6f;

    /// <summary>Maximum beam length, in tiles.</summary>
    [DataField]
    public float Range = 15f;
}

/// <summary>
/// Instant action: an intimidating scream that knocks nearby crew off their feet
/// (knockdown, no stun). Handled server-side by HomelanderSystem.
/// </summary>
public sealed partial class HomelanderScreamEvent : InstantActionEvent
{
    /// <summary>Radius affected.</summary>
    [DataField]
    public float Range = 5f;

    /// <summary>How long victims stay knocked down, in seconds.</summary>
    [DataField]
    public float KnockdownSeconds = 3f;
}

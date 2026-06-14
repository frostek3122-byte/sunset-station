// SPDX-License-Identifier: MIT

namespace Content.Shared._Sunset.Homelander;

/// <summary>
/// Marks the Homelander antagonist. On spawn / takeover the server applies a
/// body-wide damage modifier set so resistance reaches every body part
/// (a humanoid's damage is routed to its limbs, so a prototype-level
/// Damageable modifier alone does nothing).
/// </summary>
[RegisterComponent]
public sealed partial class HomelanderComponent : Component
{
    /// <summary>Damage modifier set propagated to every body part.</summary>
    [DataField]
    public string DamageModifierSet = "Homelander";

    /// <summary>Starting gear (costume) equipped once a player takes the body.</summary>
    [DataField]
    public string Gear = "HomelanderGear";

    /// <summary>Set once the costume has been equipped, so it only happens once.</summary>
    [DataField]
    public bool Dressed;

    /// <summary>Tracks flight state to detect landings (for the shockwave).</summary>
    [DataField]
    public bool WasFlying;

    /// <summary>Timer for the intimidation (fear) aura.</summary>
    [ViewVariables]
    public float FearAccumulator;
}

/// <summary>
/// Transient state for Homelander's twin heat-vision beams. Added while the
/// beam is active; holds the two visual endpoint entities so the update loop
/// can steer them with the cursor.
/// </summary>
[RegisterComponent]
public sealed partial class HomelanderBeamComponent : Component
{
    public EntityUid? Left;
    public EntityUid? Right;
}

/// <summary>
/// Lets the entity clearly hear whispers from far beyond normal earshot
/// (handled by HomelanderHearingSystem).
/// </summary>
[RegisterComponent]
public sealed partial class HyperHearingComponent : Component
{
}


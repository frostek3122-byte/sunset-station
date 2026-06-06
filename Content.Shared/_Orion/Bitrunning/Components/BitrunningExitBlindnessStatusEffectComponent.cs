using Robust.Shared.GameStates;

namespace Content.Shared._Orion.Bitrunning.Components;

/// <summary>
/// Status effect entity component that blinds its bearer for the lifetime of the effect.
/// Used for the disorientation a bitrunner suffers when forcibly ejected from a domain.
/// Use only in conjunction with <see cref="Content.Shared.StatusEffectNew.Components.StatusEffectComponent"/>, on the status effect entity.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BitrunningExitBlindnessStatusEffectComponent : Component;

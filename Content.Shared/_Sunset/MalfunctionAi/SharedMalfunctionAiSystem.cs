using Content.Shared._Sunset.MalfunctionAi.Components;

namespace Content.Shared._Sunset.MalfunctionAi;

/// <summary>
/// Shared system for Malfunction AI functionality.
/// </summary>
public abstract class SharedMalfunctionAiSystem : EntitySystem
{
    /// <summary>
    /// Checks if an entity is a Malfunction AI.
    /// </summary>
    public bool IsMalfunctionAi(EntityUid uid)
    {
        return HasComp<MalfunctionAIComponent>(uid);
    }
}

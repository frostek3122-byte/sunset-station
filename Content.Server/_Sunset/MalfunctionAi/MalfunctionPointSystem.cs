using Content.Server._Sunset.MalfunctionAi.Systems;
using Content.Shared._Sunset.MalfunctionAi.Components;
using Content.Goobstation.Maths.FixedPoint;

namespace Content.Server._Sunset.MalfunctionAi;

/// <summary>
/// Handles passive point accrual and event-driven point awards for Malfunction AIs.
/// </summary>
public sealed class MalfunctionPointSystem : EntitySystem
{
    [Dependency] private readonly MalfunctionAiSystem _malfunctionAi = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MalfunctionAIComponent, MalfunctionBorgSubjugatedEvent>(OnBorgSubjugated);
        SubscribeLocalEvent<MalfunctionAIComponent, MalfunctionCoreBuiltEvent>(OnCoreBuilt);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Passive point accrual for all Malfunction AIs
        var query = EntityQueryEnumerator<MalfunctionAIComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            comp.Accumulator += frameTime;

            // Award points every second
            if (comp.Accumulator >= 1.0f)
            {
                comp.Accumulator -= 1.0f;
                comp.Points += comp.PointsPerSecond;
            }
        }
    }

    private void OnBorgSubjugated(EntityUid uid, MalfunctionAIComponent component, MalfunctionBorgSubjugatedEvent args)
    {
        _malfunctionAi.AwardPoints(uid, component.BorgSubjugationPoints.Float(), component);
    }

    private void OnCoreBuilt(EntityUid uid, MalfunctionAIComponent component, MalfunctionCoreBuiltEvent args)
    {
        _malfunctionAi.AwardPoints(uid, component.CoreBuildPoints.Float(), component);
    }
}

/// <summary>
/// Raised when a Malfunction AI subjugates a borg.
/// </summary>
public sealed class MalfunctionBorgSubjugatedEvent : EntityEventArgs
{
    public EntityUid Borg;

    public MalfunctionBorgSubjugatedEvent(EntityUid borg)
    {
        Borg = borg;
    }
}

/// <summary>
/// Raised when a Malfunction AI builds a backup core.
/// </summary>
public sealed class MalfunctionCoreBuiltEvent : EntityEventArgs
{
    public EntityUid Core;

    public MalfunctionCoreBuiltEvent(EntityUid core)
    {
        Core = core;
    }
}

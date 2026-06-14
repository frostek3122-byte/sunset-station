// SPDX-License-Identifier: MIT

using System.Numerics;
using Content.Goobstation.Common.Physics;
using Content.Shared._EinsteinEngines.Flight;
using Content.Shared._EinsteinEngines.Flight.Events;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._Sunset.Homelander;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Humanoid;
using Content.Shared.Jittering;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Speech.EntitySystems;
using Content.Shared.Station;
using Content.Shared.Stunnable;
using Content.Shared.Tag;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Spawners;
using Robust.Shared.Timing;

namespace Content.Goobstation.Server.Homelander;

/// <summary>
/// Drives the Homelander antagonist:
///  - applies a body-wide damage modifier set (resistance) on spawn / takeover;
///  - dresses him in his costume when a player takes over;
///  - heat-vision: two thin red beams that follow the cursor and burn things;
///  - shockwave: repulses everything around him when he lands from flight;
///  - fear aura: nearby crew tremble and stutter.
/// </summary>
public sealed class HomelanderSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movement = default!;
    [Dependency] private readonly SharedStationSpawningSystem _stationSpawning = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly SharedJitteringSystem _jitter = default!;
    [Dependency] private readonly SharedStutteringSystem _stutter = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly TagSystem _tag = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    private EntityQuery<MobStateComponent> _mobQuery;

    // Structural damage the beam deals to walls each tick.
    private DamageSpecifier _wallDamage = default!;

    // Heat-vision beam.
    private const double BeamSpreadDegrees = 4.0;
    private const float BeamScale = 0.45f;
    private const float BeamThickness = 0.3f;
    // Solid walls carry the "Wall" tag; glass windows do not, so they're spared.
    private const string WallTag = "Wall";

    // Flight cooldown.
    private static readonly TimeSpan FlightCooldown = TimeSpan.FromSeconds(2);

    // Fear aura.
    private const float FearRange = 4f;
    private const float FearInterval = 2.5f;

    // Landing shockwave.
    private const float ShockwaveRange = 5f;
    private const float ShockwaveForce = 15f;

    public override void Initialize()
    {
        base.Initialize();

        _mobQuery = GetEntityQuery<MobStateComponent>();

        _wallDamage = new DamageSpecifier { DamageDict = new() { { "Structural", 50 } } };

        SubscribeLocalEvent<HomelanderComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<HomelanderComponent, MindAddedMessage>(OnMindAdded);
        SubscribeLocalEvent<HomelanderHeatVisionEvent>(OnHeatVision);
        SubscribeLocalEvent<HomelanderScreamEvent>(OnScream);
        SubscribeLocalEvent<HomelanderComponent, FlightEvent>(OnFlight);
    }

    // Flight's toggle event never sets Handled, so the action's useDelay is skipped.
    // Apply the cooldown ourselves whenever flight is toggled.
    private void OnFlight(EntityUid uid, HomelanderComponent comp, FlightEvent args)
    {
        if (TryComp<FlightComponent>(uid, out var flight) && flight.ToggleActionEntity != null)
            _actions.SetCooldown(flight.ToggleActionEntity.Value, FlightCooldown);
    }

    #region Resistance & costume

    private void OnMapInit(EntityUid uid, HomelanderComponent comp, ref MapInitEvent args)
    {
        ApplyResistance(uid, comp);
    }

    // Re-apply once a player takes the body; by then the body is fully assembled.
    private void OnMindAdded(EntityUid uid, HomelanderComponent comp, MindAddedMessage args)
    {
        ApplyResistance(uid, comp);

        if (!comp.Dressed)
        {
            _stationSpawning.EquipStartingGear(uid, comp.Gear);
            comp.Dressed = true;
        }
    }

    private void ApplyResistance(EntityUid uid, HomelanderComponent comp)
    {
        // Propagates the modifier set to the mob and every current body part.
        _damageable.SetDamageModifierSetId(uid, comp.DamageModifierSet);
    }

    #endregion

    #region Update (beams, shockwave, fear)

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        UpdateBeams(frameTime);
        UpdatePassive(frameTime);
    }

    private void UpdatePassive(float frameTime)
    {
        var query = EntityQueryEnumerator<HomelanderComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out _))
        {
            // Shockwave on landing: flight just turned off.
            var flying = TryComp<FlightComponent>(uid, out var flight) && flight.On;
            if (comp.WasFlying && !flying)
                Shockwave(uid);
            comp.WasFlying = flying;

            // Fear aura on an interval.
            comp.FearAccumulator += frameTime;
            if (comp.FearAccumulator < FearInterval)
                continue;

            comp.FearAccumulator = 0f;

            foreach (var other in _lookup.GetEntitiesInRange(uid, FearRange))
            {
                if (other == uid || !HasComp<HumanoidAppearanceComponent>(other))
                    continue;

                if (_mobQuery.TryGetComponent(other, out var mob) && mob.CurrentState == MobState.Dead)
                    continue;

                _jitter.DoJitter(other, TimeSpan.FromSeconds(2), true);
                _stutter.DoStutter(other, TimeSpan.FromSeconds(4), true);
            }
        }
    }

    private void Shockwave(EntityUid uid)
    {
        var mapPos = _xform.GetMapCoordinates(uid);
        if (mapPos.MapId == MapId.Nullspace)
            return;

        foreach (var (ent, physics) in _lookup.GetEntitiesInRange<PhysicsComponent>(mapPos, ShockwaveRange,
                     flags: LookupFlags.Dynamic | LookupFlags.Sundries))
        {
            if (ent == uid || physics.BodyType == BodyType.Static)
                continue;

            var displacement = _xform.GetWorldPosition(ent) - mapPos.Position;
            var dist = displacement.Length();
            if (dist < 0.01f)
                continue;

            // Impulse = mass * desired velocity, so everything gets the same shove regardless of weight.
            _physics.ApplyLinearImpulse(ent, displacement / dist * ShockwaveForce * physics.Mass, body: physics);

            if (HasComp<HumanoidAppearanceComponent>(ent))
                _stun.TryKnockdown(ent, TimeSpan.FromSeconds(2), true);
        }
    }

    private void OnScream(HomelanderScreamEvent ev)
    {
        if (ev.Handled)
            return;

        ev.Handled = true;

        var uid = ev.Performer;
        foreach (var other in _lookup.GetEntitiesInRange(uid, ev.Range))
        {
            if (other == uid || !HasComp<HumanoidAppearanceComponent>(other))
                continue;

            if (_mobQuery.TryGetComponent(other, out var mob) && mob.CurrentState == MobState.Dead)
                continue;

            // Knockdown only - they fall over but aren't fully stunned.
            _stun.TryKnockdown(other, TimeSpan.FromSeconds(ev.KnockdownSeconds), true);
        }
    }

    #endregion

    #region Heat vision

    private void OnHeatVision(HomelanderHeatVisionEvent ev)
    {
        if (ev.Handled)
            return;

        var uid = ev.Performer;

        // Already firing.
        if (HasComp<StarGazeComponent>(uid))
            return;

        ev.Handled = true;

        var sg = EnsureComp<StarGazeComponent>(uid);
        sg.Damage = ev.Damage;
        sg.Duration = ev.Duration;
        sg.LaserDuration = ev.Duration;
        sg.MinMaxLaserRange = new Vector2(1f, ev.Range);
        sg.TimeSinceBeamCreation = 0f;
        sg.DamageAccumulator = 0f;
        sg.StartedBlasting = false;
        sg.Endpoint = null;
        // Halve the StarGaze slowdown (default 0.1 = 90% slow -> 0.55 = 45% slow).
        sg.Slowdown = new Vector2(0.55f, 0.55f);
        Dirty(uid, sg);

        EnsureComp<HomelanderBeamComponent>(uid);

        // Re-apply movement modifiers so the lighter slowdown takes effect now.
        _movement.RefreshMovementSpeedModifiers(uid);
    }

    private void UpdateBeams(float frameTime)
    {
        var query = EntityQueryEnumerator<HomelanderComponent, HomelanderBeamComponent, StarGazeComponent>();
        while (query.MoveNext(out var uid, out _, out var beam, out var starGaze))
        {
            starGaze.TimeSinceBeamCreation += frameTime;
            if (starGaze.TimeSinceBeamCreation > starGaze.Duration)
            {
                StopBeam(uid, beam);
                continue;
            }

            // Wait for the client to report where the cursor is.
            if (starGaze.CursorPosition == null)
                continue;

            if (beam.Left == null || !Exists(beam.Left) || beam.Right == null || !Exists(beam.Right))
            {
                SetupBeams(uid, beam, starGaze);
                if (beam.Left == null)
                    continue;
            }

            var xform = Transform(uid);
            var cursor = starGaze.CursorPosition.Value;
            if (cursor.MapId != xform.MapID)
                continue;

            var gazerPos = _xform.GetWorldPosition(xform);
            var dir = cursor.Position - gazerPos;
            var len = dir.Length();
            if (len < 0.1f)
                continue;

            var clampedLen = MathF.Min(len, starGaze.MinMaxLaserRange.Y);
            var norm = dir / len;

            // Steer the two endpoints slightly apart so the beams fan out like two eyes.
            var leftDir = Angle.FromDegrees(BeamSpreadDegrees).RotateVec(norm);
            var rightDir = Angle.FromDegrees(-BeamSpreadDegrees).RotateVec(norm);
            MoveEndpoint(beam.Left!.Value, gazerPos + leftDir * clampedLen, xform.MapID);
            MoveEndpoint(beam.Right!.Value, gazerPos + rightDir * clampedLen, xform.MapID);

            // Damage along the central line on the interval.
            starGaze.DamageAccumulator += frameTime;
            if (starGaze.DamageAccumulator < starGaze.DamageInterval)
                continue;

            starGaze.DamageAccumulator = 0f;

            var box = new Box2(gazerPos + new Vector2(0f, -BeamThickness), gazerPos + new Vector2(clampedLen, BeamThickness));
            var boxRot = new Box2Rotated(box, dir.ToAngle(), gazerPos);

            foreach (var hit in _lookup.GetEntitiesIntersecting(xform.MapID, boxRot, LookupFlags.Dynamic | LookupFlags.Static))
            {
                if (hit == uid)
                    continue;

                // Living things take the heat damage.
                if (_mobQuery.HasComponent(hit))
                {
                    _damageable.TryChangeDamage(hit,
                        starGaze.Damage,
                        origin: uid,
                        targetPart: TargetBodyPart.All,
                        splitDamage: SplitDamageBehavior.SplitEnsureAll);
                    continue;
                }

                // Solid walls take structural damage; glass windows (not tagged Wall) are spared.
                if (_tag.HasTag(hit, WallTag))
                    _damageable.TryChangeDamage(hit, _wallDamage, ignoreResistances: true, origin: uid);
            }
        }
    }

    private void SetupBeams(EntityUid uid, HomelanderBeamComponent beam, StarGazeComponent starGaze)
    {
        if (starGaze.CursorPosition == null)
            return;

        var coords = _xform.ToCoordinates(starGaze.CursorPosition.Value);
        var visuals = EnsureComp<ComplexJointVisualsComponent>(uid);

        beam.Left = SpawnEndpoint(coords, visuals, starGaze, "homelander_beam_l");
        beam.Right = SpawnEndpoint(coords, visuals, starGaze, "homelander_beam_r");

        starGaze.StartedBlasting = true;
        Dirty(uid, starGaze);
        Dirty(uid, visuals);
    }

    private EntityUid SpawnEndpoint(EntityCoordinates coords,
        ComplexJointVisualsComponent visuals,
        StarGazeComponent starGaze,
        string jointId)
    {
        var ep = Spawn(null, coords);
        EnsureComp<LaserBeamEndpointComponent>(ep);
        EnsureComp<TimedDespawnComponent>(ep).Lifetime = starGaze.Duration + 1f;

        visuals.Data[GetNetEntity(ep)] = new ComplexJointVisualsData(
            jointId,
            starGaze.Beam1,
            Color.Red,
            starGaze.Start1,
            starGaze.End1,
            _timing.CurTime)
        {
            Scale = new Vector2(BeamScale),
        };

        return ep;
    }

    private void MoveEndpoint(EntityUid ep, Vector2 worldPos, MapId mapId)
    {
        if (TryComp(ep, out TransformComponent? xf))
            _xform.SetMapCoordinates((ep, xf), new MapCoordinates(worldPos, mapId));
    }

    private void StopBeam(EntityUid uid, HomelanderBeamComponent beam)
    {
        if (Exists(beam.Left))
            QueueDel(beam.Left!.Value);
        if (Exists(beam.Right))
            QueueDel(beam.Right!.Value);

        RemCompDeferred<ComplexJointVisualsComponent>(uid);
        RemCompDeferred<StarGazeComponent>(uid);
        RemCompDeferred<HomelanderBeamComponent>(uid);
    }

    #endregion
}

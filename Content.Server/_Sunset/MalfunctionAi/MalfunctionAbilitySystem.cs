using Content.Server.Doors.Systems;
using Content.Server.Light.Components;
using Content.Server.Light.EntitySystems;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Silicons.Laws;
using Content.Shared._Sunset.MalfunctionAi;
using Content.Shared._Sunset.MalfunctionAi.Components;
using Content.Shared.Doors.Components;
using Content.Shared.Popups;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Silicons.Laws;
using Content.Shared.Silicons.Laws.Components;
using Robust.Shared.GameObjects;

namespace Content.Server._Sunset.MalfunctionAi.Systems;

/// <summary>
/// Handles Malfunction AI ability actions (door control, lights, APC, borg subjugation).
/// </summary>
public sealed class MalfunctionAbilitySystem : EntitySystem
{
    [Dependency] private readonly DoorSystem _door = default!;
    [Dependency] private readonly PoweredLightSystem _light = default!;
    [Dependency] private readonly ApcSystem _apc = default!;
    [Dependency] private readonly SiliconLawSystem _siliconLaw = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private const float DefaultRange = 20f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MalfunctionSubjugateBorgEvent>(OnSubjugateBorg);
        SubscribeLocalEvent<MalfunctionMassDoorControlEvent>(OnMassDoorControl);
        SubscribeLocalEvent<MalfunctionMassDoorBoltEvent>(OnMassDoorBolt);
        SubscribeLocalEvent<MalfunctionLightsOffEvent>(OnLightsOff);
        SubscribeLocalEvent<MalfunctionApcSabotageEvent>(OnApcSabotage);
        SubscribeLocalEvent<MalfunctionOverchargeLightsEvent>(OnOverchargeLights);
    }

    private void OnSubjugateBorg(MalfunctionSubjugateBorgEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var malfComp))
            return;

        if (!TryComp<BorgChassisComponent>(args.Target, out var borgComp))
        {
            _popup.PopupEntity("Target is not a cyborg!", args.Performer, args.Performer, PopupType.MediumCaution);
            return;
        }

        // Check if already enslaved
        if (malfComp.EnslavedBorgs.Contains(args.Target))
        {
            _popup.PopupEntity("This cyborg is already subjugated!", args.Performer, args.Performer, PopupType.MediumCaution);
            return;
        }

        // Get the AI's lawset
        var aiLawset = _siliconLaw.GetLaws(args.Performer);

        // Apply the AI's laws to the borg
        if (TryComp<SiliconLawBoundComponent>(args.Target, out var lawBound))
        {
            _siliconLaw.SetLaws(aiLawset.Laws, args.Target);
        }

        // Add slaved borg marker
        var slavedComp = EnsureComp<MalfunctionSlavedBorgComponent>(args.Target);
        slavedComp.MasterAi = args.Performer;

        // Track the enslaved borg
        malfComp.EnslavedBorgs.Add(args.Target);

        // Award points
        var ev = new MalfunctionBorgSubjugatedEvent(args.Target);
        RaiseLocalEvent(args.Performer, ev);

        _popup.PopupEntity("Cyborg subjugated successfully!", args.Performer, args.Performer, PopupType.Medium);
    }

    private void OnMassDoorControl(MalfunctionMassDoorControlEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var malfComp))
            return;

        var xform = Transform(args.Performer);
        var coords = xform.Coordinates;

        var count = 0;
        var query = EntityQueryEnumerator<DoorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var door, out var doorXform))
        {
            // Check range
            if (!_transform.InRange(coords, doorXform.Coordinates, DefaultRange))
                continue;

            // Try to open or close
            if (args.Open)
                _door.TryOpen(uid, door, user: null, quiet: true);
            else
                _door.TryClose(uid, door, user: null);

            count++;
        }

        _popup.PopupEntity($"{(args.Open ? "Opened" : "Closed")} {count} doors.", args.Performer, args.Performer, PopupType.Medium);
    }

    private void OnMassDoorBolt(MalfunctionMassDoorBoltEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var malfComp))
            return;

        var xform = Transform(args.Performer);
        var coords = xform.Coordinates;

        var count = 0;
        var query = EntityQueryEnumerator<DoorBoltComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var bolt, out var doorXform))
        {
            // Check range
            if (!_transform.InRange(coords, doorXform.Coordinates, DefaultRange))
                continue;

            // Try to bolt or unbolt
            _door.SetBoltsDown((uid, bolt), args.Bolt, user: null);
            count++;
        }

        _popup.PopupEntity($"{(args.Bolt ? "Bolted" : "Unbolted")} {count} doors.", args.Performer, args.Performer, PopupType.Medium);
    }

    private void OnLightsOff(MalfunctionLightsOffEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var malfComp))
            return;

        var xform = Transform(args.Performer);
        var coords = xform.Coordinates;

        var count = 0;
        var query = EntityQueryEnumerator<PoweredLightComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var light, out var lightXform))
        {
            // Check range
            if (!_transform.InRange(coords, lightXform.Coordinates, DefaultRange))
                continue;

            // Turn off the light
            _light.ToggleLight(uid, light);
            count++;
        }

        _popup.PopupEntity($"Toggled {count} lights.", args.Performer, args.Performer, PopupType.Medium);
    }

    private void OnApcSabotage(MalfunctionApcSabotageEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var malfComp))
            return;

        if (!TryComp<ApcComponent>(args.Target, out var apc))
        {
            _popup.PopupEntity("Target is not an APC!", args.Performer, args.Performer, PopupType.MediumCaution);
            return;
        }

        // Toggle the APC breaker
        _apc.ApcToggleBreaker(args.Target, apc);

        _popup.PopupEntity("APC breaker toggled!", args.Performer, args.Performer, PopupType.Medium);
    }

    private void OnOverchargeLights(MalfunctionOverchargeLightsEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var malfComp))
            return;

        var xform = Transform(args.Performer);
        var coords = xform.Coordinates;

        var count = 0;
        var query = EntityQueryEnumerator<PoweredLightComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var light, out var lightXform))
        {
            // Check range
            if (!_transform.InRange(coords, lightXform.Coordinates, DefaultRange))
                continue;

            // Overcharge the light (break the bulb)
            _light.TryDestroyBulb(uid, light);
            count++;
        }

        _popup.PopupEntity($"Overcharged {count} lights.", args.Performer, args.Performer, PopupType.Medium);
    }
}

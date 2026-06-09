// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Spawners.Components;
using Content.Server.Station.Components;
using Content.Server.Station.Events;
using Content.Server.Station.Systems;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._Sunset.Bitrunner;

/// <summary>
/// Scales the number of round-start Bitrunner job slots on a station to the number of Bitrunner
/// spawn point markers (<c>SpawnPointBitrunner</c>) placed on its grids. This lets mappers drop
/// 3-4 bitrunner spots on a map (the SunSet "SS" stations) and get a matching number of slots
/// without editing the station job config by hand. Stations with no bitrunner spawners get no
/// bitrunner role, so the gating is effectively "maps that placed bitrunner spawners".
/// </summary>
public sealed class BitrunnerSpawnerJobSystem : EntitySystem
{
    [Dependency] private readonly StationJobsSystem _stationJobs = default!;

    private static readonly ProtoId<JobPrototype> BitrunnerJob = "Bitrunner";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<StationPostInitEvent>(OnStationPostInit);
    }

    private void OnStationPostInit(ref StationPostInitEvent ev)
    {
        if (!TryComp<StationJobsComponent>(ev.Station, out var stationJobs))
            return;

        var grids = ev.Station.Comp.Grids;
        if (grids.Count == 0)
            return;

        // Count the bitrunner spawn points that belong to this station's grids.
        var count = 0;
        var query = EntityQueryEnumerator<SpawnPointComponent, TransformComponent>();
        while (query.MoveNext(out _, out var spawn, out var xform))
        {
            if (spawn.Job != BitrunnerJob)
                continue;

            if (xform.GridUid is { } grid && grids.Contains(grid))
                count++;
        }

        if (count == 0)
            return;

        _stationJobs.SetupRoundStartJobSlot(ev.Station, BitrunnerJob, count, stationJobs);
    }
}

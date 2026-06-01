// SPDX-FileCopyrightText: 2026 sunset-station contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Shared.Genetics.Components;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.Server.Genetics;

/// <summary>
///     Rescales the carrier of a <see cref="GeneticSizeComponent"/> gene using the engine ScaleVisuals
///     appearance scale, so gigantism/dwarfism are clearly visible (the humanoid height slider is clamped
///     per species, this is not). The scale is multiplied in on activation and divided back out on removal.
///     Mirrors how <see cref="Content.Server._Goobstation.Wizard.Systems.HulkSystem"/> scales its hulk.
/// </summary>
public sealed class GeneticSizeSystem : EntitySystem
{
    [Dependency] private readonly AppearanceSystem _appearance = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GeneticSizeComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GeneticSizeComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<GeneticSizeComponent> ent, ref ComponentStartup args)
    {
        Rescale(ent, ent.Comp.Scale);
    }

    private void OnShutdown(Entity<GeneticSizeComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent) || ent.Comp.Scale == 0f)
            return;

        // Undo the multiplication so other scale sources are preserved.
        Rescale(ent, 1f / ent.Comp.Scale);
    }

    private void Rescale(EntityUid uid, float factor)
    {
        EnsureComp<ScaleVisualsComponent>(uid);
        var appearance = EnsureComp<AppearanceComponent>(uid);

        if (!_appearance.TryGetData<Vector2>(uid, ScaleVisuals.Scale, out var oldScale, appearance))
            oldScale = Vector2.One;

        _appearance.SetData(uid, ScaleVisuals.Scale, oldScale * factor, appearance);
    }
}

using Content.Shared._Orion.Bitrunning.Components;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared.StatusEffectNew;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;

namespace Content.Shared._Orion.Bitrunning.Systems;

/// <summary>
/// Bridges the new status effect system to the temporary blindness used when a bitrunner is ejected from a domain.
/// While the status effect entity exists, its bearer carries a <see cref="TemporaryBlindnessComponent"/>.
/// </summary>
public sealed class BitrunningExitBlindnessSystem : EntitySystem
{
    [Dependency] private readonly INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BitrunningExitBlindnessStatusEffectComponent, StatusEffectAppliedEvent>(OnApplied);
        SubscribeLocalEvent<BitrunningExitBlindnessStatusEffectComponent, StatusEffectRemovedEvent>(OnRemoved);
    }

    private void OnApplied(Entity<BitrunningExitBlindnessStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        // Server-authoritative only. TemporaryBlindnessComponent is networked, so adding it on the server
        // replicates to the client through normal state sync. Adding it on the client here would run during
        // ResetPredictedEntities and mutate the component collection mid-enumeration, throwing
        // "Collection was modified; enumeration operation may not execute."
        if (_net.IsClient)
            return;

        if (!Exists(args.Target) || TerminatingOrDeleted(args.Target))
            return;

        EnsureComp<TemporaryBlindnessComponent>(args.Target);
    }

    private void OnRemoved(Entity<BitrunningExitBlindnessStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (_net.IsClient)
            return;

        if (!Exists(args.Target) || TerminatingOrDeleted(args.Target))
            return;

        RemComp<TemporaryBlindnessComponent>(args.Target);
    }
}

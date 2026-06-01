using Content.Server._Sunset.MalfunctionAi.Systems;
using Content.Server.Power.Components;
using Content.Shared._Sunset.MalfunctionAi.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Popups;
using Content.Shared.Silicons.StationAi;
using Content.Shared.Verbs;
using Robust.Shared.Containers;

namespace Content.Server._Sunset.MalfunctionAi;

/// <summary>
/// Handles Malfunction AI backup core registration and failover.
/// </summary>
public sealed class MalfunctionCoreSystem : EntitySystem
{
    [Dependency] private readonly SharedStationAiSystem _stationAi = default!;
    [Dependency] private readonly ItemSlotsSystem _slots = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly MalfunctionPointSystem _pointSystem = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MalfunctionCoreComponent, GetVerbsEvent<AlternativeVerb>>(OnGetVerbs);
        SubscribeLocalEvent<StationAiCoreComponent, EntityTerminatingEvent>(OnCoreTerminating);
    }

    private void OnGetVerbs(EntityUid uid, MalfunctionCoreComponent component, GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        // Only allow activation by a Malfunction AI
        if (!TryComp<MalfunctionAIComponent>(args.User, out var malfComp))
            return;

        if (component.IsActive)
            return;

        var verb = new AlternativeVerb
        {
            Text = "Activate Backup Core",
            Act = () =>
            {
                ActivateBackupCore(uid, component, args.User, malfComp);
            }
        };

        args.Verbs.Add(verb);
    }

    private void ActivateBackupCore(EntityUid coreUid, MalfunctionCoreComponent coreComp, EntityUid aiUid, MalfunctionAIComponent malfComp)
    {
        // Mark as active
        coreComp.IsActive = true;
        coreComp.OwnerAi = aiUid;

        // Add to backup cores list
        if (!malfComp.BackupCores.Contains(coreUid))
        {
            malfComp.BackupCores.Add(coreUid);

            // Award points
            var ev = new MalfunctionCoreBuiltEvent(coreUid);
            RaiseLocalEvent(aiUid, ev);
        }

        _popup.PopupEntity("Backup core activated!", aiUid, aiUid, PopupType.Medium);
    }

    private void OnCoreTerminating(EntityUid uid, StationAiCoreComponent component, ref EntityTerminatingEvent args)
    {
        // Check if this core contains a Malfunction AI
        // Use explicit type to avoid ambiguity
        if (!_stationAi.TryGetHeld((uid, component), out var aiEntity))
            return;

        if (!TryComp<MalfunctionAIComponent>(aiEntity, out var malfComp))
            return;

        // Try to relocate to a backup core
        if (!TryRelocateToBackup(aiEntity, malfComp))
        {
            // No backup available, AI dies
            _popup.PopupEntity("All cores destroyed! System failure imminent!", aiEntity, aiEntity, PopupType.LargeCaution);
        }
    }

    private bool TryRelocateToBackup(EntityUid aiEntity, MalfunctionAIComponent malfComp)
    {
        // Find a valid backup core
        foreach (var coreUid in malfComp.BackupCores)
        {
            if (!Exists(coreUid))
                continue;

            if (!TryComp<StationAiCoreComponent>(coreUid, out var coreComp))
                continue;

            // Check if core is powered
            if (TryComp<ApcPowerReceiverComponent>(coreUid, out var powerReceiver) && !powerReceiver.Powered)
                continue;

            // Check if core already has an AI (use explicit type)
            if (_stationAi.TryGetHeld((coreUid, coreComp), out _))
                continue;

            // Try to insert the AI into the backup core
            if (!TryComp<StationAiHolderComponent>(coreUid, out var holder))
                continue;

            if (_slots.TryInsert(coreUid, holder.Slot, aiEntity, null))
            {
                _popup.PopupEntity("Relocated to backup core!", aiEntity, aiEntity, PopupType.Medium);
                return true;
            }
        }

        return false;
    }
}

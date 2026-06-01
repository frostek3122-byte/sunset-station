using Content.Server._Sunset.MalfunctionAi.Objectives;
using Content.Server.Objectives.Systems;
using Content.Shared._Sunset.MalfunctionAi.Components;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;
using Robust.Shared.Localization;

namespace Content.Server._Sunset.MalfunctionAi.Systems;

/// <summary>
/// Handles the "subjugate N borgs" objective condition.
/// </summary>
public sealed class SubjugateBorgsConditionSystem : EntitySystem
{
    [Dependency] private readonly MetaDataSystem _metaData = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SubjugateBorgsConditionComponent, ObjectiveAfterAssignEvent>(OnAfterAssign);
        SubscribeLocalEvent<SubjugateBorgsConditionComponent, ObjectiveGetProgressEvent>(OnGetProgress);
    }

    private void OnAfterAssign(EntityUid uid, SubjugateBorgsConditionComponent comp, ref ObjectiveAfterAssignEvent args)
    {
        var title = Loc.GetString(comp.Title, ("count", comp.Target));
        var description = Loc.GetString(comp.Description, ("count", comp.Target));

        _metaData.SetEntityName(uid, title, args.Meta);
        _metaData.SetEntityDescription(uid, description, args.Meta);
    }

    private void OnGetProgress(EntityUid uid, SubjugateBorgsConditionComponent comp, ref ObjectiveGetProgressEvent args)
    {
        var owned = args.Mind.OwnedEntity;
        if (owned == null || !TryComp<MalfunctionAIComponent>(owned.Value, out var malfComp))
        {
            args.Progress = 0f;
            return;
        }

        var current = malfComp.EnslavedBorgs.Count;
        args.Progress = comp.Target <= 0 ? 1f : MathF.Min(1f, (float)current / comp.Target);
    }
}

/// <summary>
/// Handles the "build N backup cores" objective condition.
/// </summary>
public sealed class BuildCoresConditionSystem : EntitySystem
{
    [Dependency] private readonly MetaDataSystem _metaData = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BuildCoresConditionComponent, ObjectiveAfterAssignEvent>(OnAfterAssign);
        SubscribeLocalEvent<BuildCoresConditionComponent, ObjectiveGetProgressEvent>(OnGetProgress);
    }

    private void OnAfterAssign(EntityUid uid, BuildCoresConditionComponent comp, ref ObjectiveAfterAssignEvent args)
    {
        var title = Loc.GetString(comp.Title, ("count", comp.Target));
        var description = Loc.GetString(comp.Description, ("count", comp.Target));

        _metaData.SetEntityName(uid, title, args.Meta);
        _metaData.SetEntityDescription(uid, description, args.Meta);
    }

    private void OnGetProgress(EntityUid uid, BuildCoresConditionComponent comp, ref ObjectiveGetProgressEvent args)
    {
        var owned = args.Mind.OwnedEntity;
        if (owned == null || !TryComp<MalfunctionAIComponent>(owned.Value, out var malfComp))
        {
            args.Progress = 0f;
            return;
        }

        var current = malfComp.BackupCores.Count;
        args.Progress = comp.Target <= 0 ? 1f : MathF.Min(1f, (float)current / comp.Target);
    }
}

/// <summary>
/// Handles the "control the station" objective condition.
/// </summary>
public sealed class MalfunctionControlConditionSystem : EntitySystem
{
    [Dependency] private readonly MetaDataSystem _metaData = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MalfunctionControlConditionComponent, ObjectiveAfterAssignEvent>(OnAfterAssign);
        SubscribeLocalEvent<MalfunctionControlConditionComponent, ObjectiveGetProgressEvent>(OnGetProgress);
    }

    private void OnAfterAssign(EntityUid uid, MalfunctionControlConditionComponent comp, ref ObjectiveAfterAssignEvent args)
    {
        var targetPercent = (int)(comp.TargetControl * 100);
        var title = Loc.GetString(comp.Title, ("percent", targetPercent));
        var description = Loc.GetString(comp.Description, ("percent", targetPercent));

        _metaData.SetEntityName(uid, title, args.Meta);
        _metaData.SetEntityDescription(uid, description, args.Meta);
    }

    private void OnGetProgress(EntityUid uid, MalfunctionControlConditionComponent comp, ref ObjectiveGetProgressEvent args)
    {
        var owned = args.Mind.OwnedEntity;
        if (owned == null || !TryComp<MalfunctionAIComponent>(owned.Value, out var malfComp))
        {
            args.Progress = 0f;
            return;
        }

        // Calculate control based on enslaved borgs and backup cores.
        // Simple heuristic: each borg = 10% control, each core = 15% control.
        var borgControl = malfComp.EnslavedBorgs.Count * 0.10f;
        var coreControl = malfComp.BackupCores.Count * 0.15f;
        var totalControl = MathF.Min(1f, borgControl + coreControl);

        args.Progress = comp.TargetControl <= 0 ? 1f : MathF.Min(1f, totalControl / comp.TargetControl);
    }
}

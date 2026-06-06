// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Sunset.Spy.Components;
using Content.Shared.Objectives.Components;
using Content.Shared.Objectives.Systems;

namespace Content.Server._Sunset.Spy.Objectives;

/// <summary>
/// НОВАЯ МЕХАНИКА. Считает прогресс цели Spy «выполнить N контрактов».
/// Переиспользует стандартный паттерн условий целей: подписка на
/// <see cref="ObjectiveGetProgressEvent"/> (как <c>StealConditionSystem</c>).
/// </summary>
public sealed class SpyContractConditionSystem : EntitySystem
{
    [Dependency] private readonly MetaDataSystem _metaData = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SpyContractConditionComponent, ObjectiveAfterAssignEvent>(OnAfterAssign);
        SubscribeLocalEvent<SpyContractConditionComponent, ObjectiveGetProgressEvent>(OnGetProgress);
    }

    // Локализуем заголовок/описание цели (паттерн StealConditionSystem.OnAfterAssign).
    private void OnAfterAssign(Entity<SpyContractConditionComponent> condition, ref ObjectiveAfterAssignEvent args)
    {
        var title = Loc.GetString(condition.Comp.Title, ("count", condition.Comp.Target));
        var description = Loc.GetString(condition.Comp.Description);

        _metaData.SetEntityName(condition.Owner, title, args.Meta);
        _metaData.SetEntityDescription(condition.Owner, description, args.Meta);
    }

    private void OnGetProgress(Entity<SpyContractConditionComponent> condition, ref ObjectiveGetProgressEvent args)
    {
        var target = condition.Comp.Target;
        if (target <= 0)
        {
            args.Progress = 1f;
            return;
        }

        // Состояние контрактов хранится на теле игрока.
        var body = args.Mind.OwnedEntity;
        if (body == null || !TryComp<SpyContractTrackerComponent>(body, out var tracker))
        {
            args.Progress = 0f;
            return;
        }

        args.Progress = Math.Clamp((float) tracker.Completed / target, 0f, 1f);
    }
}

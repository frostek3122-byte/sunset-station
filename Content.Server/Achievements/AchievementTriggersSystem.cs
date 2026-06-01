using Content.Server.Atmos.EntitySystems;
using Content.Server.Body.Systems;
using Content.Server.Cuffs;
using Content.Server.Medical;
using Content.Server.Mind;
using Content.Shared.Achievements;
using Content.Shared.Atmos.Components;
using Content.Shared.Body.Components;
using Content.Shared.Body.Events;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Buckle.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles.Jobs;
using Content.Server.Atmos.Components;
using Content.Goobstation.Shared.Changeling.Components;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Content.Shared.Xenoarchaeology.Artifact; // Sunset - Achievements
using Content.Shared.Xenoarchaeology.Artifact.Components; // Sunset - Achievements

namespace Content.Server.Achievements;

/// <summary>
/// System for handling additional achievement triggers
/// </summary>
public sealed class AchievementTriggersSystem : EntitySystem
{
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly SharedBodySystem _body = default!;

    private readonly Dictionary<EntityUid, float> _spaceTimeTracking = new();
    // Tracks how long each player has been continuously on fire, so the "Hot Stuff" achievement
    // fires once they have burned for a full minute (and resets when the fire goes out).
    private readonly Dictionary<EntityUid, float> _fireTimeTracking = new();

    private const float HotStuffBurnSeconds = 60f;

    public override void Initialize()
    {
        base.Initialize();

        // Subscribe to events for achievement triggers
        SubscribeLocalEvent<CuffableComponent, CuffedEvent>(OnCuffed);
        SubscribeLocalEvent<FlammableComponent, FlameExtinguishedEvent>(OnFlameExtinguished);
        SubscribeLocalEvent<DidEquipEvent>(OnDidEquip); // Изменено с OnDidUnequip на OnDidEquip
        // Directed: XenoArtifactNodeActivatedEvent is a directed [ByRefEvent] raised on the node,
        // so a broadcast subscription would never fire.
        SubscribeLocalEvent<XenoArtifactNodeComponent, XenoArtifactNodeActivatedEvent>(OnArtifactActivated); // Sunset - Achievements
        // Directed: BuckledEvent is raised directed on the buckled entity (broadcast: false),
        // so it must be subscribed per-component, not as a broadcast subscription.
        SubscribeLocalEvent<BuckleComponent, BuckledEvent>(OnBuckled); // Всадник без головы
        // Note: потеря головы сидя на Trevor обрабатывается напрямую в SharedBodySystem.RemovePart,
        // т.к. <BodyComponent, BodyPartRemovedEvent> уже занят SharedBodySystem.PartAppearance
        // (Robust допускает лишь одну подписку на пару компонент+событие).
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Track time in space without suit
        var query = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var actor, out var xform))
        {
            // Check if in space and not wearing a suit
            if (IsInSpace(uid, xform) && !IsWearingSuit(uid))
            {
                if (!_spaceTimeTracking.ContainsKey(uid))
                    _spaceTimeTracking[uid] = 0f;

                _spaceTimeTracking[uid] += frameTime;

                // Trigger achievement every second
                if (_spaceTimeTracking[uid] >= 1f)
                {
                    RaiseLocalEvent(new AchievementTriggerEvent("space_without_suit_second", uid));
                    _spaceTimeTracking[uid] = 0f;
                }
            }
            else
            {
                _spaceTimeTracking.Remove(uid);
            }

            // Trigger: severe_fire - burn continuously for a minute (HotStuff).
            if (TryComp<FlammableComponent>(uid, out var flammable) && flammable.OnFire)
            {
                var burned = _fireTimeTracking.GetValueOrDefault(uid) + frameTime;

                if (burned >= HotStuffBurnSeconds)
                {
                    RaiseLocalEvent(new AchievementTriggerEvent("severe_fire", uid));
                    _fireTimeTracking.Remove(uid);
                }
                else
                {
                    _fireTimeTracking[uid] = burned;
                }
            }
            else
            {
                _fireTimeTracking.Remove(uid);
            }
        }
    }

    // Trigger: self_cuffed - надевание наручников на себя
    // Trigger: dead_player_cuffed - надевание наручников на мертвого (только офицер СБ)
    private void OnCuffed(EntityUid uid, CuffableComponent component, CuffedEvent args)
    {
        // Check if player cuffed themselves
        if (args.User == uid)
        {
            RaiseLocalEvent(new AchievementTriggerEvent("self_cuffed", args.User, uid));
        }

        // Check if target is dead and user is security officer
        if (TryComp<MobStateComponent>(uid, out var mobState) && _mobState.IsDead(uid, mobState))
        {
            // Проверяем, что пользователь - офицер СБ
            if (_mind.TryGetMind(args.User, out var mindId, out _) &&
                _jobs.MindTryGetJobId(mindId, out var job) &&
                job != null && job.Value.Id == "SecurityOfficer")
            {
                RaiseLocalEvent(new AchievementTriggerEvent("dead_player_cuffed", args.User, uid));
            }
        }
    }

    // Trigger: extinguish_foreign_fire - тушение чужого пожара
    private void OnFlameExtinguished(EntityUid uid, FlammableComponent component, FlameExtinguishedEvent args)
    {
        // If someone else extinguished the fire
        if (args.Extinguisher != uid && args.Extinguisher != null)
        {
            RaiseLocalEvent(new AchievementTriggerEvent("extinguish_foreign_fire", args.Extinguisher.Value, uid));
        }
    }

    // Trigger: steal_captain_hat - надевание капитанской шляпы клоуном
    private void OnDidEquip(DidEquipEvent args)
    {
        // Check if the equipped item is a captain's hat
        if (TryComp<MetaDataComponent>(args.Equipment, out var meta))
        {
            var prototypeId = meta.EntityPrototype?.ID ?? "";
            if (prototypeId.Contains("Captain") && prototypeId.Contains("Hat"))
            {
                // Check if the person who equipped is a clown
                if (_mind.TryGetMind(args.Equipee, out var mindId, out _) &&
                    _jobs.MindTryGetJobId(mindId, out var job) &&
                    job != null && job.Value.Id == "Clown")
                {
                    RaiseLocalEvent(new AchievementTriggerEvent("steal_captain_hat", args.Equipee, args.Equipment, prototypeId));
                }
            }
        }
    }

    // Trigger: artifact_singularity - создание сингулярности из артефакта (Miscalculated).
    // The activated node entity itself carries the effect prototype, and the event already
    // tells us who activated it, so we credit that player directly.
    private void OnArtifactActivated(EntityUid uid, XenoArtifactNodeComponent component, ref XenoArtifactNodeActivatedEvent args)
    {
        if (args.User is not { } user)
            return;

        if (!TryComp<MetaDataComponent>(uid, out var meta))
            return;

        if (meta.EntityPrototype?.ID == "XenoArtifactSingularity")
            RaiseLocalEvent(new AchievementTriggerEvent("artifact_singularity", user));
    }

    private bool IsInSpace(EntityUid uid, TransformComponent xform)
    {
        // Simple check - if not on a grid, assume in space
        return xform.GridUid == null;
    }

    private bool IsWearingSuit(EntityUid uid)
    {
        // Check if wearing a space suit or hardsuit
        if (_inventory.TryGetSlotEntity(uid, "outerClothing", out var suit))
        {
            var meta = MetaData(suit.Value);
            var protoId = meta.EntityPrototype?.ID ?? "";
            return protoId.Contains("Hardsuit") || protoId.Contains("SpaceSuit") || protoId.Contains("EVA");
        }
        return false;
    }

    // Trigger: headless_changeling_trevor - безголовый генокрад садится на Тревора
    private void OnBuckled(Entity<BuckleComponent> ent, ref BuckledEvent args)
    {
        var rider = ent.Owner;
        var mount = args.Strap.Owner;

        // Проверяем, что это игрок
        if (!TryComp<ActorComponent>(rider, out _))
            return;

        // Проверяем, что это генокрад (антагонист-чейнджлинг)
        if (!HasComp<ChangelingIdentityComponent>(rider))
            return;

        // Проверяем, что у игрока нет головы
        if (!IsHeadless(rider))
            return;

        // Проверяем, что это Тревор
        if (IsTrevor(mount))
        {
            RaiseLocalEvent(new AchievementTriggerEvent("headless_changeling_trevor", rider, mount));
        }
    }

    private bool IsHeadless(EntityUid uid)
    {
        if (!TryComp<BodyComponent>(uid, out var bodyComp))
            return false;

        // Используем систему для получения частей тела
        var parts = _body.GetBodyChildren(uid, bodyComp);
        foreach (var part in parts)
        {
            if (part.Component.PartType == BodyPartType.Head)
                return false;
        }

        return true;
    }

    private bool IsTrevor(EntityUid uid)
    {
        return TryComp<MetaDataComponent>(uid, out var meta) && meta.EntityPrototype?.ID == "MobTrevor";
    }
}

/// <summary>
/// Event raised when someone is cuffed
/// </summary>
public sealed class CuffedEvent : EntityEventArgs
{
    public EntityUid User;
    public EntityUid Target;

    public CuffedEvent(EntityUid user, EntityUid target)
    {
        User = user;
        Target = target;
    }
}

/// <summary>
/// Event raised when a flame is extinguished
/// </summary>
public sealed class FlameExtinguishedEvent : EntityEventArgs
{
    public EntityUid? Extinguisher;

    public FlameExtinguishedEvent(EntityUid? extinguisher)
    {
        Extinguisher = extinguisher;
    }
}

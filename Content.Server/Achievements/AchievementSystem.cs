using System.Linq;
using Content.Server.GameTicking;
using Content.Server.KillTracking;
using Content.Shared.Achievements;
using Content.Shared.GameTicking;
using Content.Shared.Medical;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Content.Shared.Slippery;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Content.Server.Dragon; // Sunset - for dragon check
using Content.Goobstation.Shared.Changeling.Components; // Sunset - for changeling check

namespace Content.Server.Achievements;

public sealed class AchievementSystem : EntitySystem
{
    private const string DeathTrigger = "death";
    private const string SlipTrigger = "slip";
    private const string ReviveTrigger = "revive";
    private const string KillTrigger = "kill";
    private const string SurviveRoundTrigger = "survive_round";
    private const string CriticalRoundEndTrigger = "critical_round_end";
    private const string FirstJoinTrigger = "first_join";
    private const string HereticAscensionTrigger = "heretic_ascension";
    private const string DragonDevourTrigger = "dragon_devour";
    private const string DragonDevourChangelingTrigger = "dragon_devour_changeling";
    private const string ChangelingDevouredByDragonTrigger = "changeling_devoured_by_dragon";
    private const string DocumentSignedTrigger = "document_signed";
    private const string CargoOrderCreditsTrigger = "cargo_order_credits";
    private const string ExamineTrigger = "examine";
    private const string PuddleCleanedTrigger = "puddle_cleaned";
    private const string AntagObjectivesCompleteTrigger = "antag_objectives_complete";
    private const string EatOrganTrigger = "eat_organ";
    private const string LostLegTrigger = "lost_leg";
    private const string ForeignLimbAttachedTrigger = "foreign_limb_attached";
    private const string FoldingChairKillTrigger = "folding_chair_kill";
    private const string HeadlessChangelingTrevorTrigger = "headless_changeling_trevor";
    private const string ArtifactSingularityTrigger = "artifact_singularity";
    private const string BibleBanishDevilTrigger = "bible_banish_devil";
    private const string DevilContractTrigger = "devil_contract";
    private const string ExtinguishForeignFireTrigger = "extinguish_foreign_fire";
    private const string SevereFireTrigger = "severe_fire";
    private const string SpaceWithoutSuitSecondTrigger = "space_without_suit_second";
    private const string StealCaptainHatTrigger = "steal_captain_hat";
    private const string WantedWithoutKillsTrigger = "wanted_without_kills";
    private const string SelfCuffedTrigger = "self_cuffed";
    private const string StrangePillFedTrigger = "strange_pill_fed";
    private const string DeadPlayerCuffedTrigger = "dead_player_cuffed";
    private const string EmergencyMedipenNoncritTrigger = "emergency_medipen_noncrit";
    private const string HamletKillTrigger = "hamlet_kill";

    [Dependency] private readonly ISharedAchievementsManager _achievements = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly ISharedPlayerManager _players = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly Content.Shared.Hands.EntitySystems.SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<MobStateComponent, TargetDefibrillatedEvent>(OnTargetDefibrillated);
        SubscribeLocalEvent<SlipperyComponent, SlipEvent>(OnSlip);
        SubscribeLocalEvent<KillReportedEvent>(OnKillReported);
        SubscribeLocalEvent<RoundEndMessageEvent>(OnRoundEnd);
        SubscribeLocalEvent<AchievementTriggerEvent>(OnAchievementTrigger);
    }

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent ev)
    {
        EnsureComp<AchievementComponent>(ev.Mob);
        ProcessTrigger(ev.Player, FirstJoinTrigger, ev.Mob);
    }

    private void OnMobStateChanged(MobStateChangedEvent ev)
    {
        if (ev.NewMobState != MobState.Dead || ev.OldMobState == MobState.Dead)
            return;

        if (TryComp<ActorComponent>(ev.Target, out var actor))
            ProcessTrigger(actor.PlayerSession, DeathTrigger, ev.Target);
        // Sunset - Route kills of non-player victims (Shiva, Hierophant, ...) here.
        // Player victims are credited via KillReportedEvent; NPCs have no KillTracker, so we use
        // the death's damage Origin to credit the killing player.
        else if (ev.Origin is { } killer && TryComp<ActorComponent>(killer, out var killerActor))
            ProcessTrigger(killerActor.PlayerSession, KillTrigger, killer, ev.Target);

        // Sunset - Revenge: the "Hamlet" ghost-role hamster kills any creature.
        if (ev.Origin is { } hamlet && IsHamlet(hamlet) && TryComp<ActorComponent>(hamlet, out var hamletActor))
            ProcessTrigger(hamletActor.PlayerSession, HamletKillTrigger, hamlet, ev.Target);

        // Sunset - DangerousFurniture: killing anyone (player or NPC) while holding a folding chair.
        // The melee damage Origin is the attacker, so we inspect their active hand for the chair.
        if (ev.Origin is { } chairKiller
            && chairKiller != ev.Target
            && TryComp<ActorComponent>(chairKiller, out var chairActor)
            && _hands.TryGetActiveItem(chairKiller, out var held)
            && TryComp<MetaDataComponent>(held, out var heldMeta)
            && (heldMeta.EntityPrototype?.ID?.Contains("ChairFolding") ?? false))
        {
            ProcessTrigger(chairActor.PlayerSession, FoldingChairKillTrigger, chairKiller, ev.Target);
        }
    }

    private bool IsHamlet(EntityUid uid)
    {
        if (!TryComp<MetaDataComponent>(uid, out var meta))
            return false;

        if (meta.EntityPrototype?.ID == "MobHamsterHamlet")
            return true;

        var name = meta.EntityName;
        return name != null && (name.Contains("Гамлет") || name.Contains("Hamlet"));
    }

    private void OnTargetDefibrillated(EntityUid target, MobStateComponent component, ref TargetDefibrillatedEvent ev)
    {
        if (!TryComp<ActorComponent>(ev.User, out var actor))
            return;

        // Проверяем, что цель была оживлена и теперь жива или в критическом состоянии
        if (component.CurrentState is (MobState.Alive or MobState.Critical))
        {
            ProcessTrigger(actor.PlayerSession, ReviveTrigger, ev.User, target);
        }
    }

    private void OnSlip(EntityUid uid, SlipperyComponent component, ref SlipEvent ev)
    {
        if (!TryComp<ActorComponent>(ev.Slipped, out var actor))
            return;

        ProcessTrigger(actor.PlayerSession, SlipTrigger, ev.Slipped);
    }

    private void OnKillReported(ref KillReportedEvent ev)
    {
        if (ev.Primary is not KillPlayerSource player || !_players.TryGetSessionById(player.PlayerId, out var session))
            return;

        ProcessTrigger(session, KillTrigger, session.AttachedEntity ?? EntityUid.Invalid, ev.Entity);
    }

    private void OnRoundEnd(RoundEndMessageEvent ev)
    {
        foreach (var player in _players.Sessions)
        {
            if (player.AttachedEntity is not { } entity || !TryComp<MobStateComponent>(entity, out var mobState))
                continue;

            if (mobState.CurrentState == MobState.Alive)
                ProcessTrigger(player, SurviveRoundTrigger, entity);
            else if (mobState.CurrentState == MobState.Critical)
                ProcessTrigger(player, CriticalRoundEndTrigger, entity);
        }
    }

    private void OnAchievementTrigger(AchievementTriggerEvent ev)
    {
        if (!TryComp<ActorComponent>(ev.Performer, out var actor))
            return;

        ProcessTrigger(actor.PlayerSession,
            ev.Trigger,
            ev.Performer,
            ev.Target,
            ev.TargetPrototype,
            ev.TargetName,
            ev.Amount);
    }

    public void ProcessTrigger(
        ICommonSession session,
        string trigger,
        EntityUid performer,
        EntityUid? target = null,
        string? targetPrototype = null,
        string? targetName = null,
        int amount = 1)
    {
        // Sunset - Filter dragon/changeling triggers
        if (trigger == "dragon_devour" || trigger == "dragon_devour_changeling")
        {
            // Only process if performer is actually a dragon
            if (!HasComp<DragonComponent>(performer))
                return;
        }

        if (trigger == "dragon_devour_changeling")
        {
            // Only process if target is actually a changeling
            if (target == null || !HasComp<ChangelingIdentityComponent>(target.Value))
                return;
        }

        if (trigger == "changeling_devoured_by_dragon")
        {
            // Only process if performer (victim) is changeling and target (devourer) is dragon
            if (!HasComp<ChangelingIdentityComponent>(performer))
                return;
            if (target == null || !HasComp<DragonComponent>(target.Value))
                return;
        }

        foreach (var achievement in _prototype.EnumeratePrototypes<AchievementPrototype>())
        {
            if (achievement.Triggers.Count == 0 || !achievement.Triggers.Contains(trigger))
                continue;

            if (!MatchesFilters(session, performer, target, targetPrototype, targetName, achievement))
                continue;

            var id = new ProtoId<AchievementPrototype>(achievement.ID);
            _achievements.AddProgress(session, id, amount, BuildDetails(trigger, achievement));
        }
    }

    private bool MatchesFilters(
        ICommonSession session,
        EntityUid performer,
        EntityUid? target,
        string? targetPrototype,
        string? targetName,
        AchievementPrototype achievement)
    {
        if (achievement.JobWhitelist.Count != 0 && !HasJob(performer, achievement.JobWhitelist))
            return false;

        if (achievement.AntagWhitelist.Count != 0 && !HasAntagRole(performer, achievement.AntagWhitelist))
            return false;

        if (achievement.TargetPrototype != null)
        {
            var actualPrototype = targetPrototype ?? GetPrototypeId(target);
            if (actualPrototype != achievement.TargetPrototype)
                return false;
        }

        if (achievement.TargetName != null)
        {
            var actualName = targetName ?? GetName(target);
            if (!string.Equals(actualName, achievement.TargetName, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private bool HasJob(EntityUid performer, IReadOnlyCollection<string> jobs)
    {
        if (!TryGetMind(performer, out var mind))
            return false;

        return _jobs.MindTryGetJobId(mind, out var job) &&
               job != null &&
               jobs.Contains(job.Value.Id);
    }

    private bool HasAntagRole(EntityUid performer, IReadOnlyCollection<string> antags)
    {
        if (!TryGetMind(performer, out var mind))
            return false;

        var roles = EntityQueryEnumerator<MindRoleComponent>();
        while (roles.MoveNext(out _, out var role))
        {
            if (role.Mind.Owner != mind)
                continue;

            if (role.AntagPrototype != null && antags.Contains(role.AntagPrototype.Value.Id))
                return true;
        }

        return false;
    }

    private bool TryGetMind(EntityUid performer, out EntityUid mind)
    {
        mind = default;
        if (!TryComp<MindContainerComponent>(performer, out var container) || container.Mind == null)
            return false;

        mind = container.Mind.Value;
        return true;
    }

    private string? GetPrototypeId(EntityUid? entity)
    {
        if (entity == null || !TryComp<MetaDataComponent>(entity, out var meta))
            return null;

        return meta.EntityPrototype?.ID;
    }

    private string? GetName(EntityUid? entity)
    {
        if (entity == null)
            return null;

        return TryName(entity.Value, out var name) ? name : null;
    }

    private string BuildDetails(string trigger, AchievementPrototype achievement)
    {
        if (achievement.Target <= 1)
            return string.Empty;

        return Loc.GetString("achievement-round-end-progress-details",
            ("trigger", trigger),
            ("target", achievement.Target));
    }
}

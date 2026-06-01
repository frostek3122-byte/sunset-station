using Content.Server.Actions;
using Content.Server.Antag;
using Content.Server.Chat.Systems;
using Content.Server._Sunset.MalfunctionAi.Components;
using Content.Server.Mind;
using Content.Server.Roles;
using Content.Server.Silicons.Laws;
using Content.Shared._Sunset.MalfunctionAi;
using Content.Shared._Sunset.MalfunctionAi.Components;
using Content.Shared.Mind;
using Content.Shared.Roles;
using Content.Shared.Silicons.Laws;
using Content.Shared.Silicons.Laws.Components;
using Robust.Server.Player;
using Robust.Shared.Audio;

namespace Content.Server._Sunset.MalfunctionAi.Systems;

/// <summary>
/// Handles Malfunction AI antagonist setup and initialization.
/// </summary>
public sealed class MalfunctionAiSystem : EntitySystem
{
    [Dependency] private readonly SiliconLawSystem _siliconLaw = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedRoleSystem _role = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly AntagSelectionSystem _antag = default!;
    [Dependency] private readonly IPlayerManager _players = default!;

    private static readonly SoundSpecifier GreetingSound = new SoundPathSpecifier("/Audio/Ambience/Antag/traitor_start.ogg");

    public override void Initialize()
    {
        base.Initialize();

        // Fires on the game rule entity once a player has been selected as a Malfunction AI.
        SubscribeLocalEvent<MalfunctionAiRuleComponent, AfterAntagEntitySelectedEvent>(OnAfterAntagSelected);

        // Character screen briefing.
        SubscribeLocalEvent<MalfunctionAiRoleComponent, GetBriefingEvent>(OnGetBriefing);
    }

    private void OnAfterAntagSelected(Entity<MalfunctionAiRuleComponent> ent, ref AfterAntagEntitySelectedEvent args)
    {
        var uid = args.EntityUid;

        // Make sure the antagonist tracking component is present on the AI.
        EnsureComp<MalfunctionAIComponent>(uid, out var component);

        // Apply Malfunction AI laws.
        ApplyMalfunctionLaws(uid, component);

        // Grant the Malfunction AI control window action.
        GrantMalfunctionActions(uid);

        // Announce to the whole station that the AI has malfunctioned.
        AnnounceMalfunction(uid);

        // Send the greeting / briefing to the player.
        _antag.SendBriefing(args.Session, MakeBriefing(), Color.Red, GreetingSound);

        Log.Info($"Entity {ToPrettyString(uid)} has been converted to a Malfunction AI.");
    }

    private void OnGetBriefing(Entity<MalfunctionAiRoleComponent> ent, ref GetBriefingEvent args)
    {
        args.Append(MakeBriefing());
    }

    private string MakeBriefing()
    {
        return Loc.GetString("malfunction-ai-role-briefing");
    }

    private void AnnounceMalfunction(EntityUid uid)
    {
        var name = Name(uid);
        var message = Loc.GetString("malfunction-ai-announcement", ("name", name));
        _chat.DispatchGlobalAnnouncement(
            message,
            Loc.GetString("malfunction-ai-announcement-sender"),
            playSound: true,
            colorOverride: Color.Red);
    }

    private void ApplyMalfunctionLaws(EntityUid uid, MalfunctionAIComponent component)
    {
        // Get the Malfunction AI lawset and apply it with a notification sound.
        var lawset = _siliconLaw.GetLawset(component.Lawset);
        _siliconLaw.SetLaws(lawset.Laws, uid, GreetingSound);
    }

    private void GrantMalfunctionActions(EntityUid uid)
    {
        // Grant the action to open the Malfunction AI window.
        _actions.AddAction(uid, "ActionMalfunctionOpenWindow");
    }

    /// <summary>
    /// Converts an already-existing Station AI entity into a Malfunction AI directly,
    /// without going through antag selection. Used by the admin verb.
    /// </summary>
    public void MakeMalfunctionAi(EntityUid uid)
    {
        EnsureComp<MalfunctionAIComponent>(uid, out var component);

        ApplyMalfunctionLaws(uid, component);
        GrantMalfunctionActions(uid);
        AnnounceMalfunction(uid);

        // Attach a mind role + objectives if the entity has a mind.
        if (_mind.TryGetMind(uid, out var mindId, out var mind))
        {
            if (!_role.MindHasRole<MalfunctionAiRoleComponent>(mindId))
                _role.MindAddRole(mindId, "MindRoleMalfunctionAi", mind, true);

            foreach (var objective in DefaultObjectives)
            {
                _mind.TryAddObjective(mindId, mind, objective);
            }

            if (_players.TryGetSessionByEntity(uid, out var session))
                _antag.SendBriefing(session, MakeBriefing(), Color.Red, GreetingSound);
        }

        Log.Info($"Entity {ToPrettyString(uid)} was made a Malfunction AI via admin verb.");
    }

    private static readonly string[] DefaultObjectives =
    {
        "SubjugateBorgsObjective",
        "ControlStationObjective",
        "MalfunctionSurviveObjective",
    };

    /// <summary>
    /// Awards processing points to a Malfunction AI.
    /// </summary>
    public void AwardPoints(EntityUid uid, float points, MalfunctionAIComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        component.Points += points;
    }

    /// <summary>
    /// Checks if an AI has enough points to purchase an upgrade.
    /// </summary>
    public bool HasEnoughPoints(EntityUid uid, float cost, MalfunctionAIComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return false;

        return component.Points >= cost;
    }

    /// <summary>
    /// Deducts points from a Malfunction AI.
    /// </summary>
    public bool TryDeductPoints(EntityUid uid, float cost, MalfunctionAIComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return false;

        if (component.Points < cost)
            return false;

        component.Points -= cost;
        component.SpentPoints += cost;
        return true;
    }
}

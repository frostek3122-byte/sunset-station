using System.Diagnostics.CodeAnalysis;
using Content.Shared.Achievements;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Preferences.Loadouts.Effects;

/// <summary>
/// Allows selecting a loadout only after the player has completed an achievement.
/// </summary>
public sealed partial class AchievementLoadoutEffect : LoadoutEffect
{
    [DataField(required: true)]
    public ProtoId<AchievementPrototype> Achievement;

    public override bool Validate(
        HumanoidCharacterProfile profile,
        RoleLoadout loadout,
        LoadoutPrototype proto,
        ICommonSession? session,
        IDependencyCollection collection,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        reason = null;

        if (session == null)
            return true;

        if (!collection.TryResolveType<ISharedAchievementsManager>(out var achievements))
            return true;

        if (achievements.HasAchievement(session.UserId, Achievement))
            return true;

        reason = FormattedMessage.FromMarkupOrThrow(Loc.GetString("loadout-achievement-locked"));
        return false;
    }
}

using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Achievements;

[Serializable, NetSerializable]
public readonly record struct RoundAchievementInfo(string Ckey, string Achievement, string Details);

public interface ISharedAchievementsManager
{
    void Initialize();
    bool HasAchievement(NetUserId userId, ProtoId<AchievementPrototype> achievement);
    bool UnlockAchievement(ICommonSession session, ProtoId<AchievementPrototype> achievement, string details);
    int GetProgress(NetUserId userId, ProtoId<AchievementPrototype> achievement);
    bool SetProgress(ICommonSession session, ProtoId<AchievementPrototype> achievement, int progress, string details = "");
    bool AddProgress(ICommonSession session, ProtoId<AchievementPrototype> achievement, int amount = 1, string details = "");
    AchievementSnapshot GetSnapshot(NetUserId userId);
    IReadOnlyList<RoundAchievementInfo> GetRoundAchievements(NetUserId userId);
    void ClearRoundAchievements();
    void ClearRoundProgress();
    void SendState(ICommonSession session);
}

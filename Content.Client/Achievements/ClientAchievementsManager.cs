using Content.Shared.Achievements;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Client.Achievements;

public sealed class ClientAchievementsManager : ISharedAchievementsManager
{
    [Dependency] private readonly IClientNetManager _net = default!;

    private AchievementSnapshot _snapshot = new([]);
    private readonly Dictionary<string, AchievementEntryState> _entries = new();

    public event Action? AchievementStateChanged;

    public void Initialize()
    {
        _net.RegisterNetMessage<MsgAchievementState>(OnAchievementState);
    }

    private void OnAchievementState(MsgAchievementState message)
    {
        _snapshot = message.Snapshot;
        _entries.Clear();

        foreach (var entry in _snapshot.Entries)
            _entries[entry.Id.Id] = entry;

        AchievementStateChanged?.Invoke();
    }

    public bool HasAchievement(NetUserId userId, ProtoId<AchievementPrototype> achievement)
    {
        return _entries.TryGetValue(achievement.Id, out var entry) && entry.Unlocked;
    }

    public bool UnlockAchievement(ICommonSession session, ProtoId<AchievementPrototype> achievement, string details)
    {
        return false;
    }

    public int GetProgress(NetUserId userId, ProtoId<AchievementPrototype> achievement)
    {
        return _entries.TryGetValue(achievement.Id, out var entry)
            ? entry.Progress
            : 0;
    }

    public bool SetProgress(ICommonSession session, ProtoId<AchievementPrototype> achievement, int progress, string details = "")
    {
        return false;
    }

    public bool AddProgress(ICommonSession session, ProtoId<AchievementPrototype> achievement, int amount = 1, string details = "")
    {
        return false;
    }

    public AchievementSnapshot GetSnapshot(NetUserId userId)
    {
        return _snapshot;
    }

    public IReadOnlyList<RoundAchievementInfo> GetRoundAchievements(NetUserId userId)
    {
        return Array.Empty<RoundAchievementInfo>();
    }

    public void ClearRoundAchievements()
    {
    }

    public void ClearRoundProgress()
    {
    }

    public void SendState(ICommonSession session)
    {
    }
}

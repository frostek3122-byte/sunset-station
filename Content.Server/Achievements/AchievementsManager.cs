using System.IO;
using System.Linq;
using System.Text.Json;
using Content.Server.Chat.Managers;
using Content.Shared.Achievements;
using Content.Shared.Chat;
using Robust.Server.Player;
using Robust.Shared.ContentPack;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server.Achievements;

public sealed class AchievementsManager : ISharedAchievementsManager
{
    [Dependency] private readonly IServerNetManager _net = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly IChatManager _chat = default!;
    [Dependency] private readonly IResourceManager _resources = default!;
    [Dependency] private readonly IEntityManager _entityManager = default!;

    private readonly Dictionary<NetUserId, HashSet<string>> _achievements = new();
    private readonly Dictionary<NetUserId, Dictionary<string, int>> _progress = new();
    private readonly Dictionary<NetUserId, List<RoundAchievementInfo>> _roundAchievements = new();

    private string? _filePath;

    public void Initialize()
    {
        _net.RegisterNetMessage<MsgAchievementState>();
        _players.PlayerStatusChanged += OnPlayerStatusChanged;
        Load();
    }

    public bool HasAchievement(NetUserId userId, ProtoId<AchievementPrototype> achievement)
    {
        return _achievements.TryGetValue(userId, out var achievements) && achievements.Contains(achievement.Id);
    }

    public int GetProgress(NetUserId userId, ProtoId<AchievementPrototype> achievement)
    {
        if (HasAchievement(userId, achievement) && _prototypes.TryIndex(achievement, out var proto))
            return proto.Target;

        return _progress.TryGetValue(userId, out var progress) &&
               progress.TryGetValue(achievement.Id, out var value)
            ? value
            : 0;
    }

    public bool AddProgress(ICommonSession session, ProtoId<AchievementPrototype> achievement, int amount = 1, string details = "")
    {
        if (amount == 0)
            return false;

        var current = GetProgress(session.UserId, achievement);
        return SetProgress(session, achievement, current + amount, details);
    }

    public bool SetProgress(ICommonSession session, ProtoId<AchievementPrototype> achievement, int progress, string details = "")
    {
        if (!_prototypes.TryIndex(achievement, out var achievementPrototype))
            return false;

        if (HasAchievement(session.UserId, achievement))
            return false;

        progress = Math.Clamp(progress, 0, achievementPrototype.Target);

        var userProgress = GetOrCreateProgress(session.UserId);
        userProgress[achievement.Id] = progress;

        if (progress >= achievementPrototype.Target)
            return UnlockAchievement(session, achievement, details);

        SendState(session);
        return true;
    }

    public bool UnlockAchievement(ICommonSession session, ProtoId<AchievementPrototype> achievement, string details)
    {
        if (!_prototypes.TryIndex(achievement, out var achievementPrototype))
            return false;

        var achievements = GetOrCreateAchievements(session.UserId);
        if (!achievements.Add(achievement.Id))
            return false;

        GetOrCreateProgress(session.UserId).Remove(achievement.Id);

        Save();
        SendState(session);

        var name = Loc.GetString(achievementPrototype.Name);
        var message = Loc.GetString("achievement-unlocked-chat", ("achievement", name));
        _chat.ChatMessageToOne(ChatChannel.Server, message, message, EntityUid.Invalid, false, session.Channel, Color.LimeGreen);

        if (!_roundAchievements.TryGetValue(session.UserId, out var roundAchievements))
        {
            roundAchievements = new List<RoundAchievementInfo>();
            _roundAchievements[session.UserId] = roundAchievements;
        }

        roundAchievements.Add(new RoundAchievementInfo(session.Name, name, details));

        // Spawn reward item if achievement has one.
        // The reward is dropped at the player's feet instead of being placed into their hand.
        if (achievementPrototype.Reward != null && session.AttachedEntity != null)
        {
            _entityManager.SpawnEntity(achievementPrototype.Reward, _entityManager.GetComponent<TransformComponent>(session.AttachedEntity.Value).Coordinates);

            var rewardName = achievementPrototype.RewardName != null
                ? Loc.GetString(achievementPrototype.RewardName.Value)
                : achievementPrototype.Reward.Value.Id;
            var rewardMessage = Loc.GetString("achievement-reward-received", ("reward", rewardName));
            _chat.ChatMessageToOne(ChatChannel.Server, rewardMessage, rewardMessage, EntityUid.Invalid, false, session.Channel, Color.Gold);
        }

        return true;
    }

    public AchievementSnapshot GetSnapshot(NetUserId userId)
    {
        var entries = _prototypes.EnumeratePrototypes<AchievementPrototype>()
            .OrderBy(prototype => Loc.GetString(prototype.Name))
            .Select(prototype =>
            {
                var id = new ProtoId<AchievementPrototype>(prototype.ID);
                var unlocked = HasAchievement(userId, id);
                var progress = unlocked ? prototype.Target : GetProgress(userId, id);
                var reward = prototype.RewardName != null
                    ? Loc.GetString(prototype.RewardName.Value)
                    : prototype.Reward?.Id;

                return new AchievementEntryState(
                    id,
                    Loc.GetString(prototype.Name),
                    Loc.GetString(prototype.Description),
                    unlocked,
                    progress,
                    prototype.Target,
                    prototype.RoundProgress,
                    reward);
            })
            .ToArray();

        return new AchievementSnapshot(entries);
    }

    public IReadOnlyList<RoundAchievementInfo> GetRoundAchievements(NetUserId userId)
    {
        return _roundAchievements.TryGetValue(userId, out var achievements)
            ? achievements
            : Array.Empty<RoundAchievementInfo>();
    }

    public void ClearRoundAchievements()
    {
        _roundAchievements.Clear();
        ClearRoundProgress();
    }

    public void ClearRoundProgress()
    {
        var roundAchievements = _prototypes.EnumeratePrototypes<AchievementPrototype>()
            .Where(proto => proto.RoundProgress)
            .Select(proto => proto.ID)
            .ToHashSet();

        if (roundAchievements.Count == 0)
            return;

        foreach (var (_, progress) in _progress)
        {
            foreach (var id in roundAchievements)
                progress.Remove(id);
        }

        SendStateToAll();
    }

    public void SendState(ICommonSession session)
    {
        _net.ServerSendMessage(new MsgAchievementState
        {
            Snapshot = GetSnapshot(session.UserId)
        }, session.Channel);
    }

    private HashSet<string> GetOrCreateAchievements(NetUserId userId)
    {
        if (!_achievements.TryGetValue(userId, out var achievements))
        {
            achievements = new HashSet<string>();
            _achievements[userId] = achievements;
        }

        return achievements;
    }

    private Dictionary<string, int> GetOrCreateProgress(NetUserId userId)
    {
        if (!_progress.TryGetValue(userId, out var progress))
        {
            progress = new Dictionary<string, int>();
            _progress[userId] = progress;
        }

        return progress;
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus != SessionStatus.Connected)
            return;

        SendState(args.Session);
    }

    private void SendStateToAll()
    {
        foreach (var session in _players.Sessions)
            SendState(session);
    }

    private void Load()
    {
        if (_resources.UserData.RootDir == null)
            return;

        _filePath = Path.Combine(_resources.UserData.RootDir, "achievements.json");

        if (!File.Exists(_filePath))
            return;

        var data = JsonSerializer.Deserialize<Dictionary<Guid, List<string>>>(File.ReadAllText(_filePath));
        if (data == null)
            return;

        foreach (var (userId, achievements) in data)
        {
            _achievements[new NetUserId(userId)] = achievements.ToHashSet();
        }
    }

    private void Save()
    {
        if (_filePath == null)
            return;

        var data = _achievements.ToDictionary(
            pair => (Guid) pair.Key,
            pair => pair.Value.ToList());

        File.WriteAllText(_filePath, JsonSerializer.Serialize(data));
    }
}

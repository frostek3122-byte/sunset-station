using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Achievements;

[Serializable, NetSerializable]
public readonly record struct AchievementEntryState(
    ProtoId<AchievementPrototype> Id,
    string Name,
    string Description,
    bool Unlocked,
    int Progress,
    int Target,
    bool RoundProgress,
    string? Reward);

[Serializable, NetSerializable]
public readonly record struct AchievementSnapshot(
    AchievementEntryState[] Entries);

public readonly record struct AchievementTriggerEvent(
    string Trigger,
    EntityUid Performer,
    EntityUid? Target = null,
    string? TargetPrototype = null,
    string? TargetName = null,
    int Amount = 1);

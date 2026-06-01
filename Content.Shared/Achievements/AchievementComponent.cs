using Robust.Shared.Prototypes;

namespace Content.Shared.Achievements;

[RegisterComponent]
public sealed partial class AchievementComponent : Component
{
    [DataField]
    public HashSet<ProtoId<AchievementPrototype>> Unlocked = new();

    [DataField]
    public Dictionary<ProtoId<AchievementPrototype>, int> Progress = new();
}

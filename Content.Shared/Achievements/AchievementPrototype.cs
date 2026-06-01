using Robust.Shared.Prototypes;

namespace Content.Shared.Achievements;

[Prototype("achievement")]
public sealed partial class AchievementPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    [DataField]
    public int Target = 1;

    [DataField]
    public bool RoundProgress;

    [DataField]
    public List<string> Triggers = new();

    [DataField]
    public List<string> JobWhitelist = new();

    [DataField]
    public List<string> AntagWhitelist = new();

    [DataField]
    public string? TargetPrototype;

    [DataField]
    public string? TargetName;

    [DataField]
    public EntProtoId? Reward;

    [DataField]
    public LocId? RewardName;
}

using Content.Shared.Roles;

namespace Content.Server._Sunset.MalfunctionAi.Components;

/// <summary>
/// Added to the game rule entity that selects Malfunction AI antagonists.
/// </summary>
[RegisterComponent]
public sealed partial class MalfunctionAiRuleComponent : Component
{
}

/// <summary>
/// Added to mind role entities to tag that they are a Malfunction AI.
/// Used to display the briefing in the character screen.
/// </summary>
[RegisterComponent]
public sealed partial class MalfunctionAiRoleComponent : BaseMindRoleComponent
{
}

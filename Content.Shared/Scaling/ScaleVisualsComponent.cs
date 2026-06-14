using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared.Scaling;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ScaleVisualsComponent : Component
{
    [AutoNetworkedField]
    public Vector2 Scale = Vector2.One;
}

public enum ScaleVisuals : byte
{
    Scale,
}

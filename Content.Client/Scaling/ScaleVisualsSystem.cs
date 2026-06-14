using System.Numerics;
using Content.Shared.Scaling;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.Client.Scaling;

public sealed class ScaleVisualsSystem : EntitySystem
{
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ScaleVisualsComponent, AppearanceChangeEvent>(OnAppearanceChange);
    }

    private void OnAppearanceChange(EntityUid uid, ScaleVisualsComponent component, AppearanceChangeEvent args)
    {
        if (!_appearance.TryGetData<Vector2>(uid, ScaleVisuals.Scale, out var scale, args.Component))
            return;

        if (args.Sprite == null)
            return;

        _sprite.SetScale((uid, args.Sprite), scale);
    }
}

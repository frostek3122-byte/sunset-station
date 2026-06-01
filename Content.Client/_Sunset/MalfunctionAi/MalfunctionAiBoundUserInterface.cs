using Content.Client.UserInterface.Controls;
using Content.Shared._Sunset.MalfunctionAi;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Objectives;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._Sunset.MalfunctionAi;

[UsedImplicitly]
public sealed class MalfunctionAiBoundUserInterface : BoundUserInterface
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    private MalfunctionAiWindow? _window;

    public MalfunctionAiBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MalfunctionAiWindow>();
        _window.Title = "Malfunction AI Control";
        _window.OnUpgradePurchase += OnUpgradePurchase;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not MalfunctionAiBuiState malfState)
            return;

        _window?.UpdateState(malfState, _prototype);
    }

    private void OnUpgradePurchase(string upgradeId)
    {
        SendMessage(new MalfunctionPurchaseUpgradeMessage(upgradeId));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _window?.Dispose();
        }
    }
}

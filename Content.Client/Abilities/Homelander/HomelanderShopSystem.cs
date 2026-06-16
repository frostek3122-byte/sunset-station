using Content.Shared.Abilities.Homelander;
using JetBrains.Annotations;
using Robust.Shared.Prototypes;

namespace Content.Client.Abilities.Homelander;

/// <summary>
/// Клиентская система магазина способностей Хоумлендера
/// </summary>
[UsedImplicitly]
public sealed class HomelanderShopSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    private HomelanderShopWindow? _shopWindow;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<HomelanderShopStateMessage>(OnShopState);
    }

    private void OnShopState(HomelanderShopStateMessage msg)
    {
        if (_shopWindow == null)
        {
            _shopWindow = new HomelanderShopWindow();
            _shopWindow.OnPurchaseAbility += PurchaseAbility;
        }

        _shopWindow.UpdateState(msg);
        _shopWindow.OpenCentered();
    }

    private void PurchaseAbility(string abilityId)
    {
        Logger.Debug($"Покупка способности: {abilityId}");
        RaiseNetworkEvent(new HomelanderPurchaseAbilityMessage { AbilityId = abilityId });
    }
}

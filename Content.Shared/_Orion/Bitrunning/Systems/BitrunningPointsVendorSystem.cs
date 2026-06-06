using Content.Shared._DV.VendingMachines;
using Content.Shared._Orion.Bitrunning.Components;

namespace Content.Shared._Orion.Bitrunning.Systems;

/// <summary>
/// Makes a <see cref="ShopVendorComponent"/> tagged with <see cref="BitrunningPointsVendorComponent"/>
/// pay using bitrunning points stored on the buyer's ID card.
/// </summary>
public sealed class BitrunningPointsVendorSystem : EntitySystem
{
    [Dependency] private readonly BitrunningPointsSystem _bitrunningPoints = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BitrunningPointsVendorComponent, ShopVendorBalanceEvent>(OnBalance);
        SubscribeLocalEvent<BitrunningPointsVendorComponent, ShopVendorPurchaseEvent>(OnPurchase);
    }

    private void OnBalance(Entity<BitrunningPointsVendorComponent> ent, ref ShopVendorBalanceEvent args)
    {
        args.Balance = _bitrunningPoints.GetPointComp(args.User)?.Comp?.Points ?? 0;
    }

    private void OnPurchase(Entity<BitrunningPointsVendorComponent> ent, ref ShopVendorPurchaseEvent args)
    {
        if (args.Paid)
            return;

        if (_bitrunningPoints.GetPointComp(args.User) is { } account && _bitrunningPoints.RemovePoints(account, args.Cost))
            args.Paid = true;
    }
}

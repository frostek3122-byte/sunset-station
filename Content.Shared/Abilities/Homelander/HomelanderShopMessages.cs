using Content.Shared.Antagonists.Homelander;
using Robust.Shared.Serialization;

namespace Content.Shared.Abilities.Homelander;

/// <summary>
/// Запрос на открытие магазина способностей
/// </summary>
[Serializable, NetSerializable]
public sealed class HomelanderShopOpenMessage : EntityEventArgs
{
}

/// <summary>
/// Состояние магазина способностей
/// </summary>
[Serializable, NetSerializable]
public sealed class HomelanderShopStateMessage : EntityEventArgs
{
    public int AbilityPoints { get; set; }
    public float VCharge { get; set; }
    public float MaxVCharge { get; set; }
    public HashSet<string> PurchasedAbilities { get; set; } = new();
    public HomelanderStatus Status { get; set; }
}

/// <summary>
/// Запрос на покупку способности
/// </summary>
[Serializable, NetSerializable]
public sealed class HomelanderPurchaseAbilityMessage : EntityEventArgs
{
    public string AbilityId { get; set; } = string.Empty;
}

/// <summary>
/// Запрос на использование способности
/// </summary>
[Serializable, NetSerializable]
public sealed class HomelanderUseAbilityMessage : EntityEventArgs
{
    public string AbilityId { get; set; } = string.Empty;
}

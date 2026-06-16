using Content.Shared.Abilities.Homelander;
using Content.Shared.Antagonists.Homelander;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared.Abilities.Homelander;

/// <summary>
/// Общая система способностей Хоумлендера
/// </summary>
public sealed class SharedHomelanderAbilitySystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Обновляем перезарядки способностей
        var query = EntityQueryEnumerator<HomelanderComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            var currentTime = _timing.CurTime.TotalSeconds;
            var cooldownsToRemove = new List<string>();

            foreach (var (abilityId, cooldownEnd) in component.AbilityCooldowns)
            {
                if (currentTime >= cooldownEnd)
                {
                    cooldownsToRemove.Add(abilityId);
                }
            }

            foreach (var abilityId in cooldownsToRemove)
            {
                component.AbilityCooldowns.Remove(abilityId);
                Dirty(uid, component);
            }
        }
    }

    /// <summary>
    /// Проверяет, может ли игрок использовать способность
    /// </summary>
    public bool CanUseAbility(EntityUid uid, string abilityId, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return false;

        if (!_prototype.TryIndex<HomelanderAbility>(abilityId, out var ability))
            return false;

        if (!component.PurchasedAbilities.Contains(abilityId))
            return false;

        if (component.VCharge < ability.VCost)
            return false;

        // Проверяем перезарядку
        if (component.AbilityCooldowns.TryGetValue(abilityId, out var cooldownEnd))
        {
            var currentTime = _timing.CurTime.TotalSeconds;
            if (currentTime < cooldownEnd)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Использует способность
    /// </summary>
    public bool UseAbility(EntityUid uid, string abilityId, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return false;

        if (!_prototype.TryIndex<HomelanderAbility>(abilityId, out var ability))
            return false;

        if (!CanUseAbility(uid, abilityId, component))
            return false;

        component.VCharge -= ability.VCost;

        // Устанавливаем перезарядку
        if (ability.Cooldown > 0)
        {
            component.AbilityCooldowns[abilityId] = (float)(_timing.CurTime.TotalSeconds + ability.Cooldown);
        }

        Dirty(uid, component);

        return true;
    }

    /// <summary>
    /// Получает оставшееся время перезарядки способности
    /// </summary>
    public float GetRemainingCooldown(EntityUid uid, string abilityId, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return 0;

        if (!component.AbilityCooldowns.TryGetValue(abilityId, out var cooldownEnd))
            return 0;

        var currentTime = _timing.CurTime.TotalSeconds;
        var remaining = cooldownEnd - currentTime;
        return Math.Max(0f, (float)remaining);
    }

    /// <summary>
    /// Получает список всех доступных способностей
    /// </summary>
    public List<HomelanderAbility> GetAllAbilities()
    {
        var abilities = new List<HomelanderAbility>();
        foreach (var proto in _prototype.EnumeratePrototypes<HomelanderAbility>())
        {
            abilities.Add(proto);
        }
        return abilities;
    }

    /// <summary>
    /// Получает список купленных способностей
    /// </summary>
    public List<HomelanderAbility> GetPurchasedAbilities(EntityUid uid, HomelanderComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return new List<HomelanderAbility>();

        var abilities = new List<HomelanderAbility>();
        foreach (var abilityId in component.PurchasedAbilities)
        {
            if (_prototype.TryIndex<HomelanderAbility>(abilityId, out var ability))
            {
                abilities.Add(ability);
            }
        }
        return abilities;
    }
}

// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Sunset.Spy.Systems;
using Content.Shared._Sunset.Spy;
using Robust.Shared.Prototypes;

namespace Content.Server._Sunset.Spy.Components;

/// <summary>
/// НОВАЯ МЕХАНИКА. Конфигурация game rule антагониста Spy.
/// Аналог <c>ThiefRuleComponent</c>, но хранит параметры контрактов.
/// Логика — в <see cref="SpyRuleSystem"/>.
/// </summary>
[RegisterComponent, Access(typeof(SpyRuleSystem))]
public sealed partial class SpyRuleComponent : Component
{
    /// <summary>
    /// Сколько контрактов нужно выполнить для «зелёнки» (отражается в цели).
    /// </summary>
    [DataField]
    public int RequiredContracts = 3;

    /// <summary>
    /// Пул контрактов, которые попадут в Spy Uplink в начале раунда.
    /// Если пусто — берутся все контракты, выложенные в каталоге аплинка статически.
    /// </summary>
    [DataField]
    public List<ProtoId<SpyContractPrototype>> ContractPool = new();
}

// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Sunset.Spy;
using Robust.Shared.Prototypes;

namespace Content.Server._Sunset.Spy.Events;

/// <summary>
/// НОВАЯ МЕХАНИКА (интеграция со Store). Поднимается на покупателе, когда Spy «покупает»
/// контракт-листинг (цена 0 SpyCredit) в Spy Uplink. Так магазин работает как доска
/// контрактов без отдельного UI: каждый контракт — это listing с
/// <c>productEvent: !type:SpyAcceptContractEvent</c> и <c>raiseProductEventOnUser: true</c>.
///
/// РАСШИРЕНО: листинг может задавать либо конкретный контракт (<see cref="Contract"/>, старый
/// путь — совместимость), либо уровень сложности (<see cref="Difficulty"/>) — тогда система
/// выбирает СЛУЧАЙНЫЙ контракт этой сложности из пула (слоты Easy/Medium/Hard на «доске»).
///
/// Должен быть [DataDefinition] + EntityEventArgs, чтобы сериализоваться из YAML как productEvent.
/// </summary>
[DataDefinition]
public sealed partial class SpyAcceptContractEvent : EntityEventArgs
{
    /// <summary>
    /// Конкретный контракт для принятия (старый путь). Если не задан — используется
    /// <see cref="Difficulty"/> для случайного выбора.
    /// </summary>
    [DataField]
    public ProtoId<SpyContractPrototype>? Contract;

    /// <summary>
    /// НОВОЕ. Сложность слота: при покупке выбирается случайный контракт этой сложности,
    /// у которого есть валидная цель на станции. Игнорируется, если задан <see cref="Contract"/>.
    /// </summary>
    [DataField]
    public SpyContractDifficulty? Difficulty;
}

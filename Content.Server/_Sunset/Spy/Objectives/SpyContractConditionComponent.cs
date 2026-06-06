// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Sunset.Spy.Objectives;

/// <summary>
/// НОВАЯ МЕХАНИКА. Условие уникальной цели Spy: выполнить N контрактов.
/// Прогресс считается по <c>SpyContractTrackerComponent.Completed</c> на теле игрока.
/// Переиспользует стандартный пайплайн целей (ObjectiveGetProgressEvent), как StealCondition.
/// </summary>
[RegisterComponent]
public sealed partial class SpyContractConditionComponent : Component
{
    /// <summary>
    /// Сколько контрактов нужно выполнить для 100% прогресса.
    /// </summary>
    [DataField]
    public int Target = 3;

    /// <summary>
    /// Loc-id заголовка цели (подставляется число контрактов).
    /// </summary>
    [DataField]
    public LocId Title = "spy-objective-contracts-name";

    /// <summary>
    /// Loc-id описания цели.
    /// </summary>
    [DataField]
    public LocId Description = "spy-objective-contracts-desc";
}

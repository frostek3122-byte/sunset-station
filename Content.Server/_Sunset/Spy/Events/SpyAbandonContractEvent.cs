// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Sunset.Spy.Events;

/// <summary>
/// НОВАЯ МЕХАНИКА (интеграция со Store). Поднимается на Spy, когда он «покупает» листинг
/// «Сбросить/сменить контракт» (цена 0) в Spy Uplink. Позволяет отказаться от текущего
/// активного контракта, чтобы взять новый слот другой сложности.
///
/// Обработчик в <c>SpyContractSystem</c> очищает активный контракт/цель/таймер слежки и гасит
/// Spy Pinpointer. Должен быть [DataDefinition] + EntityEventArgs для сериализации из YAML.
/// </summary>
[DataDefinition]
public sealed partial class SpyAbandonContractEvent : EntityEventArgs
{
}

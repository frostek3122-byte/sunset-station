// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Sunset.Spy.Components;

/// <summary>
/// НОВОЕ (саботаж Spy). Временная блокировка зарядной машины (например, генератора гравитации):
/// пока компонент висит на сущности, <see cref="SpyMachineLockoutSystem"/> держит её выключенной
/// (SwitchedOn = false) и не даёт включить вручную. По истечении <see cref="Remaining"/> секунд
/// машина снова включается и компонент удаляется. Машина при этом НЕ разрушается и не взрывается.
/// </summary>
[RegisterComponent]
public sealed partial class SpyMachineLockoutComponent : Component
{
    /// <summary>
    /// Сколько секунд ещё держать машину выключенной.
    /// </summary>
    [DataField]
    public float Remaining = 300f;
}

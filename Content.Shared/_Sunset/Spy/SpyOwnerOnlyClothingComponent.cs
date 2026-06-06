// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Sunset.Spy;

/// <summary>
/// НОВОЕ. Одежда, которую может снять только её носитель: любая попытка снять её другим
/// игроком (через меню обыска) отменяется. В отличие от
/// <c>SelfUnremovableClothingComponent</c> (который запрещает снимать одежду самому носителю),
/// этот компонент работает наоборот — он разрешает носителю снять одежду, но запрещает это
/// делать всем остальным. Используется для «скрытной брони» Spy.
/// </summary>
[NetworkedComponent]
[RegisterComponent]
public sealed partial class SpyOwnerOnlyClothingComponent : Component
{
}

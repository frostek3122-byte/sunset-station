// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Roles;

namespace Content.Server._Sunset.Spy.Roles;

/// <summary>
/// ПЕРЕИСПОЛЬЗОВАНО (паттерн <c>ThiefRoleComponent</c>).
/// Маркерный компонент mind-role, помечающий разум как Spy. Нужен для брифинга,
/// гейтинга покупок в магазине и привязки уникальной цели Spy.
/// </summary>
[RegisterComponent]
public sealed partial class SpyRoleComponent : BaseMindRoleComponent
{
}

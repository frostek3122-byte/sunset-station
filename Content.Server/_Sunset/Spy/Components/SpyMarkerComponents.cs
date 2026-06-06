// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Sunset.Spy.Components;

/// <summary>
/// НОВАЯ МЕХАНИКА. Маркер предмета Spy Uplink — центрального аплинка контрактов.
/// Позволяет надёжно найти аплинк в инвентаре Spy при начислении награды.
/// Сам магазин/UI переиспользуют стандартные StoreComponent/UplinkComponent.
/// </summary>
[RegisterComponent]
public sealed partial class SpyUplinkComponent : Component
{
}

/// <summary>
/// НОВАЯ МЕХАНИКА. Маркер предмета Spy Pinpointer — указателя цели контракта.
/// Сам пинпойнтер переиспользует стандартный PinpointerComponent/PinpointerSystem.
/// </summary>
[RegisterComponent]
public sealed partial class SpyPinpointerComponent : Component
{
}

/// <summary>
/// НОВАЯ МЕХАНИКА. Маркер предмета Spy Tracker — двойного инструмента
/// (жучок для слежки / саботажный инструмент для SMES).
/// Логика применения — в <c>SpyContractSystem</c> через AfterInteract + DoAfter.
/// </summary>
[RegisterComponent]
public sealed partial class SpyTrackerComponent : Component
{
}

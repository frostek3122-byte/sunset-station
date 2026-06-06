// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Sunset.Spy;

/// <summary>
/// НОВАЯ МЕХАНИКА. Событие завершения применения Spy Tracker на цель контракта.
/// Переиспользует стандартную систему DoAfter SS14: «удержание рядом 5 минут» (слежка)
/// или «короткая установка» (саботаж) — это один и тот же DoAfter, длительность берётся
/// из принятого контракта. Тип события networked/serializable, как требует DoAfter.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class SpyContractDoAfterEvent : SimpleDoAfterEvent
{
}

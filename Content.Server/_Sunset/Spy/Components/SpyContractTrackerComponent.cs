// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Sunset.Spy.Systems;
using Content.Shared._Sunset.Spy;
using Robust.Shared.Prototypes;

namespace Content.Server._Sunset.Spy.Components;

/// <summary>
/// НОВАЯ МЕХАНИКА. Хранит рантайм-состояние контрактов конкретного Spy.
/// Вешается на тело игрока (mob) при выборе антага. Серверный, без сети —
/// вся логика контрактов исполняется в основном потоке ECS (потокобезопасно).
/// </summary>
[RegisterComponent, Access(typeof(SpyContractSystem))]
public sealed partial class SpyContractTrackerComponent : Component
{
    /// <summary>
    /// Сейчас принятый контракт (или null, если активного нет).
    /// </summary>
    [DataField]
    public ProtoId<SpyContractPrototype>? ActiveContract;

    /// <summary>
    /// Конкретная цель на станции, выбранная под активный контракт.
    /// </summary>
    [DataField]
    public EntityUid? ActiveTarget;

    /// <summary>
    /// Сколько контрактов уже выполнено (используется целью для «зелёнки»).
    /// </summary>
    [DataField]
    public int Completed;

    /// <summary>
    /// НОВОЕ. Репутация Spy у Куратора. Стартует с 0. Растёт при выполнении контракта
    /// (на вес сложности) и падает при ручном сбросе уже принятого контракта. От репутации
    /// зависит множитель оплаты будущих контрактов (см. <c>SpyContractSystem.GetReward</c>):
    /// чем выше репутация — тем больше платят, минус-репутация замедляет выплаты, но не опускает
    /// оплату ниже четверти базы.
    /// </summary>
    [DataField]
    public int Reputation;

    /// <summary>
    /// НОВОЕ. Награда (SpyCredit) за текущий активный контракт. Фиксируется в момент выдачи
    /// контракта (вычисляется из сложности), чтобы при завершении начислить ровно её,
    /// независимо от возможных правок прототипа.
    /// </summary>
    [DataField]
    public int ActiveReward;

    /// <summary>
    /// НОВОЕ. Идёт ли сейчас «слежка по близости» (тип <c>SurveillanceProximity</c>).
    /// Включается после установки жучка на цель; пока true — система в Update копит время.
    /// </summary>
    [DataField]
    public bool SurveillanceActive;

    /// <summary>
    /// НОВОЕ. Накопленное время (в секундах) нахождения рядом с целью для слежки по близости.
    /// Когда достигает <c>Duration</c> контракта — контракт выполняется.
    /// </summary>
    [DataField]
    public float Accumulated;

    /// <summary>
    /// НОВОЕ. Аккумулятор троттлинга проверки дистанции (раз в ~1 секунду), чтобы не считать
    /// расстояние каждый кадр. Внутреннее служебное поле.
    /// </summary>
    [DataField]
    public float CheckAccumulator;
}

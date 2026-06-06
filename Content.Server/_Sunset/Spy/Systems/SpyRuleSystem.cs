// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Antag;
using Content.Server.GameTicking.Rules;
using Content.Server.Roles;
using Content.Server._Sunset.Spy.Components;
using Content.Server._Sunset.Spy.Roles;
using Content.Shared.Humanoid;
using Content.Shared.Roles;
using Content.Shared._Sunset.Spy;
using Robust.Shared.Audio;

namespace Content.Server._Sunset.Spy.Systems;

/// <summary>
/// НОВАЯ МЕХАНИКА (паттерн переиспользован у <c>ThiefRuleSystem</c>).
/// Настраивает антагониста Spy при его выборе:
/// 1) выдаёт брифинг (через стандартный <see cref="AntagSelectionSystem"/>);
/// 2) вешает на тело <see cref="SpyContractTrackerComponent"/> — рантайм-состояние контрактов.
///
/// Экипировка (Spy Uplink / Tracker / Pinpointer) выдаётся стандартным механизмом
/// AntagSelection через startingGear: SpyGear (см. spy.yml), поэтому здесь её не трогаем.
///
/// Потокобезопасность: это обычный GameRuleSystem, все обработчики исполняются в основном
/// потоке симуляции через события ECS — общего изменяемого состояния между потоками нет.
/// </summary>
public sealed class SpyRuleSystem : GameRuleSystem<SpyRuleComponent>
{
    [Dependency] private readonly AntagSelectionSystem _antag = default!;
    [Dependency] private readonly SpyContractSystem _contracts = default!;

    /// <summary>
    /// НОВОЕ. Звук, который проигрывается игроку в момент становления Шпионом (как у трейтора).
    /// </summary>
    private static readonly SoundSpecifier GreetingSound = new SoundPathSpecifier("/Audio/_SunSet/Spy/spy.ogg");

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SpyRuleComponent, AfterAntagEntitySelectedEvent>(AfterAntagSelected);
        SubscribeLocalEvent<SpyRoleComponent, GetBriefingEvent>(OnGetBriefing);
    }

    private void AfterAntagSelected(Entity<SpyRuleComponent> rule, ref AfterAntagEntitySelectedEvent args)
    {
        var ent = args.EntityUid;

        // Рантайм-состояние контрактов живёт на теле игрока.
        EnsureComp<SpyContractTrackerComponent>(ent);

        _antag.SendBriefing(ent, MakeBriefing(ent), null, GreetingSound);

        // НОВОЕ: «генерация цели при старте раунда» — сразу выдаём один случайный простой
        // контракт, чтобы Spy не начинал с пустой «доски». Остальные контракты игрок берёт
        // сам через слоты Spy Uplink. Если подходящей цели на станции нет — просто пропускаем.
        _contracts.RollContract(ent, SpyContractDifficulty.Easy);
    }

    private void OnGetBriefing(Entity<SpyRoleComponent> role, ref GetBriefingEvent args)
    {
        var ent = args.Mind.Comp.OwnedEntity;
        if (ent is null)
            return;

        args.Append(MakeBriefing(ent.Value));
    }

    private string MakeBriefing(EntityUid ent)
    {
        var isHuman = HasComp<HumanoidAppearanceComponent>(ent);
        var briefing = isHuman
            ? Loc.GetString("spy-role-greeting")
            : Loc.GetString("spy-role-greeting");

        briefing += "\n\n" + Loc.GetString("spy-role-greeting-equipment");
        briefing += "\n\n" + Loc.GetString("spy-role-greeting-reputation");
        return briefing;
    }
}

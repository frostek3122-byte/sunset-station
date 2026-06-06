// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Administration.Managers;
using Content.Server.Antag;
using Content.Server._Sunset.Spy.Components;
using Content.Shared.Administration;
using Content.Shared.Database;
using Content.Shared.Mind.Components;
using Content.Shared.Verbs;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._Sunset.Spy.Systems;

/// <summary>
/// НОВАЯ МЕХАНИКА (админка). Добавляет в админское контекстное (ПКМ) меню пункт
/// «Сделать Шпионом» в категории Antag — по аналогии с уже существующими пунктами
/// «Сделать Предателем/Вором» из <c>AdminVerbSystem.Antags.cs</c>.
///
/// Реализовано ОТДЕЛЬНОЙ additive-системой (подписка на <see cref="GetVerbsEvent{Verb}"/>),
/// чтобы НЕ править общий админский файл и ничего не ломать в существующем коде. Само
/// превращение игрока в антага делает штатный <see cref="AntagSelectionSystem.ForceMakeAntag{T}"/>
/// над нашим game rule <c>Spy</c> (компонент <see cref="SpyRuleComponent"/>).
/// </summary>
public sealed class SpyAdminVerbSystem : EntitySystem
{
    [Dependency] private readonly IAdminManager _adminManager = default!;
    [Dependency] private readonly AntagSelectionSystem _antag = default!;

    /// <summary>Прототип game rule антагониста Spy (см. _Sunset/Spy/game_rule.yml).</summary>
    private const string SpyRule = "Spy";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GetVerbsEvent<Verb>>(AddSpyVerb);
    }

    private void AddSpyVerb(GetVerbsEvent<Verb> args)
    {
        // Меню вызывает игрок-админ; проверяем флаг Fun (как и остальные антаг-вербы).
        if (!TryComp<ActorComponent>(args.User, out var actor))
            return;

        if (!_adminManager.HasAdminFlag(actor.PlayerSession, AdminFlags.Fun))
            return;

        // Цель должна быть игроком (иметь разум и сессию).
        if (!HasComp<MindContainerComponent>(args.Target) || !TryComp<ActorComponent>(args.Target, out var targetActor))
            return;

        var targetPlayer = targetActor.PlayerSession;

        var name = Loc.GetString("admin-verb-text-make-spy");
        var verb = new Verb
        {
            Text = name,
            Category = VerbCategory.Antag,
            Icon = new SpriteSpecifier.Rsi(new ResPath("/Textures/Interface/Misc/job_icons.rsi"), "Syndicate"),
            Act = () =>
            {
                _antag.ForceMakeAntag<SpyRuleComponent>(targetPlayer, SpyRule);
            },
            Impact = LogImpact.High,
            Message = string.Join(": ", name, Loc.GetString("admin-verb-make-spy")),
        };
        args.Verbs.Add(verb);
    }
}

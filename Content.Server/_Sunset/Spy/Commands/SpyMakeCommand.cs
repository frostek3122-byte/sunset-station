// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Administration;
using Content.Server.Antag;
using Content.Server._Sunset.Spy.Components;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Localization;
using Robust.Shared.Player;

namespace Content.Server._Sunset.Spy.Commands;

/// <summary>
/// НОВАЯ МЕХАНИКА (админка). Консольная команда <c>spymake &lt;игрок&gt;</c> — вручную делает
/// указанного игрока антагонистом Spy. Дублирует пункт ПКМ-меню «Сделать Шпионом», но удобна
/// для скриптов/быстрой выдачи по нику.
///
/// Под капотом — штатный <see cref="AntagSelectionSystem.ForceMakeAntag{T}"/> над game rule
/// <c>Spy</c> (как делают админ-вербы для трейтора/вора).
/// </summary>
[AdminCommand(AdminFlags.Fun)]
public sealed class SpyMakeCommand : LocalizedCommands
{
    [Dependency] private readonly IEntityManager _entMan = default!;
    [Dependency] private readonly ISharedPlayerManager _players = default!;

    private const string SpyRule = "Spy";

    public override string Command => "spymake";
    public override string Description => Loc.GetString("cmd-spymake-desc");
    public override string Help => Loc.GetString("cmd-spymake-help", ("command", Command));

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!_players.TryGetSessionByUsername(args[0], out var session))
        {
            shell.WriteError(Loc.GetString("shell-target-player-does-not-exist"));
            return;
        }

        _entMan.System<AntagSelectionSystem>().ForceMakeAntag<SpyRuleComponent>(session, SpyRule);
        shell.WriteLine(Loc.GetString("cmd-spymake-success", ("player", args[0])));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            var options = _players.Sessions.OrderBy(s => s.Name).Select(s => s.Name);
            return CompletionResult.FromHintOptions(options, Loc.GetString("shell-argument-username-hint"));
        }

        return CompletionResult.Empty;
    }
}

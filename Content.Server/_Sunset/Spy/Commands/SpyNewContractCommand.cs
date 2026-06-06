// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Administration;
using Content.Server._Sunset.Spy.Components;
using Content.Server._Sunset.Spy.Systems;
using Content.Shared.Administration;
using Content.Shared._Sunset.Spy;
using Robust.Shared.Console;
using Robust.Shared.Localization;
using Robust.Shared.Player;

namespace Content.Server._Sunset.Spy.Commands;

/// <summary>
/// НОВАЯ МЕХАНИКА (админка). Консольная команда
/// <c>spynewcontract &lt;игрок&gt; [easy|medium|hard]</c> — по требованию выдаёт указанному Spy
/// новый случайный контракт (по желанию — заданной сложности). Текущий контракт при этом
/// перезаписывается. Реализует «генерацию новых целей по требованию» для админов.
///
/// Делегирует в <see cref="SpyContractSystem.RollContract"/> (тот же механизм, что и слоты
/// аплинка), поэтому всегда выдаёт контракт с реально существующей на станции целью.
/// </summary>
[AdminCommand(AdminFlags.Fun)]
public sealed class SpyNewContractCommand : LocalizedCommands
{
    [Dependency] private readonly IEntityManager _entMan = default!;
    [Dependency] private readonly ISharedPlayerManager _players = default!;

    public override string Command => "spynewcontract";
    public override string Description => Loc.GetString("cmd-spynewcontract-desc");
    public override string Help => Loc.GetString("cmd-spynewcontract-help", ("command", Command));

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1 || args.Length > 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!_players.TryGetSessionByUsername(args[0], out var session) || session.AttachedEntity is not { } ent)
        {
            shell.WriteError(Loc.GetString("shell-target-player-does-not-exist"));
            return;
        }

        if (!_entMan.HasComponent<SpyContractTrackerComponent>(ent))
        {
            shell.WriteError(Loc.GetString("cmd-spy-not-a-spy", ("player", args[0])));
            return;
        }

        // Второй аргумент (необязательный): сложность. Без него — любая.
        SpyContractDifficulty? difficulty = null;
        if (args.Length == 2)
        {
            if (!Enum.TryParse<SpyContractDifficulty>(args[1], true, out var parsed))
            {
                shell.WriteError(Loc.GetString("cmd-spynewcontract-bad-difficulty", ("value", args[1])));
                return;
            }

            difficulty = parsed;
        }

        if (_entMan.System<SpyContractSystem>().RollContract(ent, difficulty))
            shell.WriteLine(Loc.GetString("cmd-spynewcontract-success", ("player", args[0])));
        else
            shell.WriteError(Loc.GetString("cmd-spynewcontract-failed", ("player", args[0])));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            var options = _players.Sessions.OrderBy(s => s.Name).Select(s => s.Name);
            return CompletionResult.FromHintOptions(options, Loc.GetString("shell-argument-username-hint"));
        }

        if (args.Length == 2)
        {
            return CompletionResult.FromHintOptions(
                new[] { "easy", "medium", "hard" },
                Loc.GetString("cmd-spynewcontract-arg-difficulty"));
        }

        return CompletionResult.Empty;
    }
}

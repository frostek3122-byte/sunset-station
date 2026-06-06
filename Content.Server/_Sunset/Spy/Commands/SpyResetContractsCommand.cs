// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Administration;
using Content.Server._Sunset.Spy.Components;
using Content.Server._Sunset.Spy.Systems;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Localization;
using Robust.Shared.Player;

namespace Content.Server._Sunset.Spy.Commands;

/// <summary>
/// НОВАЯ МЕХАНИКА (админка). Консольная команда <c>spyresetcontracts &lt;игрок&gt;</c> —
/// сбрасывает текущий контракт и счётчик выполненных контрактов у указанного Spy,
/// а также гасит его пинпойнтер. Полезно, если цель «застряла» или нужно перевыдать задания.
///
/// Делегирует в <see cref="SpyContractSystem.ResetContracts"/>; работает только если у игрока
/// есть рантайм-состояние контрактов (т.е. он действительно Spy).
/// </summary>
[AdminCommand(AdminFlags.Fun)]
public sealed class SpyResetContractsCommand : LocalizedCommands
{
    [Dependency] private readonly IEntityManager _entMan = default!;
    [Dependency] private readonly ISharedPlayerManager _players = default!;

    public override string Command => "spyresetcontracts";
    public override string Description => Loc.GetString("cmd-spyresetcontracts-desc");
    public override string Help => Loc.GetString("cmd-spyresetcontracts-help", ("command", Command));

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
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

        _entMan.System<SpyContractSystem>().ResetContracts(ent);
        shell.WriteLine(Loc.GetString("cmd-spyresetcontracts-success", ("player", args[0])));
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

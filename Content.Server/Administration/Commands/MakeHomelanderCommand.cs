using Content.Server.Administration;
using Content.Server.Antagonists.Homelander;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Administration.Commands;

[AdminCommand(AdminFlags.Admin)]
public sealed class MakeHomelanderCommand : IConsoleCommand
{
    public string Command => "makehomelander";
    public string Description => "Makes the target a Homelander antagonist";
    public string Help => "makehomelander [entityUid]";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!EntityUid.TryParse(args[0], out var targetUid))
        {
            shell.WriteError(Loc.GetString("shell-entity-uid-must-be-number"));
            return;
        }

        var entityManager = IoCManager.Resolve<IEntityManager>();
        var homelanderSystem = entityManager.System<HomelanderSystem>();

        if (!entityManager.EntityExists(targetUid))
        {
            shell.WriteError(Loc.GetString("shell-entity-not-found"));
            return;
        }

        homelanderSystem.MakeHomelander(targetUid);
        shell.WriteLine($"Made {targetUid} a Homelander");
    }
}

using Content.Client.Abilities.Homelander;
using Content.Shared.Abilities.Homelander;
using Content.Shared.Administration;
using Content.Shared.Interaction;
using Robust.Shared.Console;

namespace Content.Client.Abilities.Homelander;

[AnyCommand]
public sealed class OpenHomelanderShopCommand : LocalizedCommands
{
    public override string Command => "openhomelandershop";

    public override string Help => "Открывает магазин способностей Хоумлендера";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var entMan = IoCManager.Resolve<IEntityManager>();
        var player = IoCManager.Resolve<Robust.Client.Player.IPlayerManager>().LocalEntity;

        if (player == null)
        {
            shell.WriteError("No local player");
            return;
        }

        entMan.RaisePredictiveEvent(new HomelanderShopOpenMessage());
    }
}

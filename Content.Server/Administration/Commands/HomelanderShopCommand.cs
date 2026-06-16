using Content.Server.Administration;
using Content.Server.Antagonists.Homelander;
using Content.Shared.Abilities.Homelander;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Administration.Commands;

[AdminCommand(AdminFlags.Admin)]
public sealed class HomelanderShopCommand : IConsoleCommand
{
    public string Command => "homelander_shop";
    public string Description => "Открывает магазин способностей Хоумлендера";
    public string Help => "homelander_shop";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is not { AttachedEntity: var player } || player == null)
        {
            shell.WriteError("Только игрок может использовать эту команду.");
            return;
        }

        var entityManager = IoCManager.Resolve<IEntityManager>();
        var homelanderSystem = entityManager.System<HomelanderSystem>();

        // Открываем магазин через систему
        homelanderSystem.OpenShop(player.Value);
    }
}

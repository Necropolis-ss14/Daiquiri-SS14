using Content.Server.Administration;
using Content.Server.Hands.Systems;
using Content.Shared._Daiquiri.BanHammer;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Daiquiri.BanHammer;

[AdminCommand(AdminFlags.Host)]
public sealed partial class BanHammerCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IEntitySystemManager _systems = default!;

    public string Command => "banhummer";

    public string Description => "Выдаёт банхаммер заданного уровня.";

    public string Help => "Использование: banhummer <1|2|3>";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], out var level))
        {
            shell.WriteError(Help);
            return;
        }

        var prototype = level switch
        {
            1 => "BanHammer30Seconds",
            2 => "BanHammer30Minutes",
            3 => "BanHammerPermanent",
            _ => null,
        };

        if (prototype == null)
        {
            shell.WriteError(Help);
            return;
        }

        if (shell.Player?.AttachedEntity is not { } player)
        {
            shell.WriteError("Команда выполняется только из игры.");
            return;
        }

        var coordinates = _entities.GetComponent<TransformComponent>(player).Coordinates;
        var hammer = _systems.GetEntitySystem<BanHammerSystem>().SpawnBanHammer(prototype, coordinates);
        _systems.GetEntitySystem<HandsSystem>().TryPickupAnyHand(player, hammer);

        shell.WriteLine($"Выдан {prototype}");
    }
}
using System.Linq;
using Content.Server.Administration;
using Content.Server.Maps;
using Content.Shared.Administration;
using Content.Shared.Maps;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.Administration.Commands;

[AdminCommand(AdminFlags.Round)]
public sealed partial class SetMapCommand : LocalizedCommands
{
    [Dependency] private IGameMapManager _gameMapManager = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!;

    public override string Command => "setmap";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteLine(Loc.GetString("cmd-setmap-need-map"));
            return;
        }

        var name = args[0];

        _gameMapManager.SelectMap(name);

        shell.WriteLine(Loc.GetString("cmd-setmap-success", ("map", name)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            var options = _prototypeManager
                .EnumeratePrototypes<GameMapPrototype>()
                .Select(p => new CompletionOption(p.ID, p.MapName))
                .OrderBy(p => p.Value);

            return CompletionResult.FromHintOptions(options, Loc.GetString("cmd-setmap-hint"));
        }

        return CompletionResult.Empty;
    }
}

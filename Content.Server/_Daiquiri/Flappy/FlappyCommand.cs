using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Daiquiri.Flappy;

[AdminCommand(AdminFlags.Fun)]
public sealed partial class FlappyCommand : LocalizedEntityCommands
{
    [Dependency] private FlappyServerSystem _flappy = default!;

    public override string Command => "flappy";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], out var seconds))
        {
            shell.WriteError(Loc.GetString("flappy-error-usage"));
            return;
        }

        if (!_flappy.TryStartGame(shell.Player, seconds, out var error))
        {
            shell.WriteError(Loc.GetString(error));
            return;
        }

        shell.WriteLine(Loc.GetString("flappy-started", ("seconds", seconds)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
            return CompletionResult.FromHint(Loc.GetString("flappy-help-duration"));
        return CompletionResult.Empty;
    }
}

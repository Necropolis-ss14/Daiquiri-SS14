using Content.Shared._Daiquiri.Flappy;
using Robust.Client.UserInterface;

namespace Content.Client._Daiquiri.Flappy;

public sealed partial class FlappyClientSystem : EntitySystem
{
    [Dependency] private IUserInterfaceManager _ui = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<FlappyGameStartedEvent>(OnGameStarted);
        SubscribeNetworkEvent<FlappyGameEndedEvent>(OnGameEnded);
    }

    private void OnGameStarted(FlappyGameStartedEvent ev)
    {
        var controller = _ui.GetUIController<FlappyUIController>();
        controller.ShowGame(ev.GameId, ev.DurationSeconds, ev.StartDelaySeconds,
            (score, joined) => RaiseNetworkEvent(new FlappyScoreEvent
            {
                GameId = ev.GameId,
                Score = score,
                Joined = joined,
            }));
    }

    private void OnGameEnded(FlappyGameEndedEvent ev)
    {
        _ui.GetUIController<FlappyUIController>().CloseGame(ev.GameId);
    }
}

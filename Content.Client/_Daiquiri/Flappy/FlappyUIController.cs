using System;
using Content.Client.UserInterface.Screens;
using Content.Client.UserInterface.Systems.Gameplay;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Daiquiri.Flappy;

[UsedImplicitly]
public sealed partial class FlappyUIController : UIController
{
    private Control? _popupContainer;
    private FlappyPopup? _popup;

    public override void Initialize()
    {
        base.Initialize();
        var gameplayStateLoad = UIManager.GetUIController<GameplayStateLoadController>();
        gameplayStateLoad.OnScreenLoad += OnScreenLoad;
        gameplayStateLoad.OnScreenUnload += OnScreenUnload;
    }

    private void OnScreenLoad()
    {
        switch (UIManager.ActiveScreen)
        {
            case DefaultGameScreen game:
                _popupContainer = game.VoteMenu;
                break;
            case SeparatedChatGameScreen separated:
                _popupContainer = separated.VoteMenu;
                break;
        }

        if (_popup != null && _popup.Parent == null && _popupContainer != null)
            _popupContainer.AddChild(_popup);
    }

    private void OnScreenUnload()
    {
        _popup?.Orphan();
        _popupContainer = null;
    }

    public void ShowGame(int gameId, float durationSeconds, float startDelaySeconds, Action<int, bool> onScore)
    {
        CloseGame();
        var popup = new FlappyPopup(gameId, durationSeconds, startDelaySeconds, onScore, CloseGame);
        _popup = popup;

        var container = _popupContainer;
        if (container == null)
            container = UIManager.PopupRoot;
        container.AddChild(popup);
        popup.FocusBoard();
    }

    public void CloseGame(int gameId)
    {
        if (_popup != null && _popup.GameId == gameId)
            CloseGame();
    }

    public void CloseGame()
    {
        if (_popup == null)
            return;
        if (!_popup.Disposed)
            _popup.Orphan();
        _popup = null;
    }
}

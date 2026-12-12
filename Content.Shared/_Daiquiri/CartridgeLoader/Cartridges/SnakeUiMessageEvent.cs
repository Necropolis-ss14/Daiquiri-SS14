using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class SnakeUiMessageEvent : CartridgeMessageEvent
{
    public readonly SnakeUiAction Action;
    public readonly string CKey;
    public readonly int Score;
    public readonly string Name;

    public SnakeUiMessageEvent(SnakeUiAction action, string ckey = "", int score = 0, string name = "")
    {
        Action = action;
        CKey = ckey;
        Score = score;
        Name = name;
    }
}

[Serializable, NetSerializable]
public enum SnakeUiAction
{
    Request,
    Submit,
    Delete,
    SetName,
}
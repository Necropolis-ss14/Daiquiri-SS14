using System;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Flappy;

[Serializable, NetSerializable]
public sealed class FlappyGameStartedEvent : EntityEventArgs
{
    public int GameId;
    public float DurationSeconds;
    public float StartDelaySeconds;
}

[Serializable, NetSerializable]
public sealed class FlappyGameEndedEvent : EntityEventArgs
{
    public int GameId;
}

[Serializable, NetSerializable]
public sealed class FlappyScoreEvent : EntityEventArgs
{
    public int GameId;
    public int Score;
    public bool Joined;
}

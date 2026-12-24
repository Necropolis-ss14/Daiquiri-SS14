using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class SnakeUiState : BoundUserInterfaceState
{
    public readonly List<SnakeScoreEntry> Scores;

    public SnakeUiState(List<SnakeScoreEntry> scores)
    {
        Scores = scores;
    }
}

[Serializable, NetSerializable]
public sealed class SnakeScoreEntry
{
    public string CKey;
    public string Name;
    public int Score;

    public SnakeScoreEntry(string ckey, string name, int score)
    {
        CKey = ckey;
        Name = name;
        Score = score;
    }
}
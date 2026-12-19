using Content.Server.GameTicking;

// ReSharper disable CheckNamespace
namespace Content.Server.Audio;

public sealed partial class ContentAudioSystem
{
    private bool IsPostRound() => _gameTicker.RunLevel == GameRunLevel.PostRound;
}

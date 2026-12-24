using System;
using Content.Server.CartridgeLoader;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared.CartridgeLoader;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;

namespace Content.Server._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class GoogolplexSoundSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;

    private static readonly string[] AllowedPrefixes =
    {
        "/Audio/_Daiquiri/Casino/",
        "/Audio/Effects/Arcade/",
        "/Audio/Effects/Footsteps/",
    };

    private static readonly string[] AllowedExact =
    {
        "/Audio/Effects/chime.ogg",
        "/Audio/Effects/alert.ogg",
    };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GoogolplexSoundCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
    }

    private void OnUiMessage(EntityUid uid, GoogolplexSoundCartridgeComponent component, CartridgeMessageEvent args)
    {
        if (args is not GoogolplexSoundUiMessageEvent message)
            return;

        if (!TryGetEntity(args.LoaderUid, out var loaderUid) || loaderUid is not { } loader)
            return;

        var sound = message.Sound;
        if (string.IsNullOrEmpty(sound))
            return;

        var allowed = false;
        foreach (var prefix in AllowedPrefixes)
        {
            if (sound.StartsWith(prefix, StringComparison.Ordinal))
            {
                allowed = true;
                break;
            }
        }

        if (!allowed)
        {
            foreach (var exact in AllowedExact)
            {
                if (sound == exact)
                {
                    allowed = true;
                    break;
                }
            }
        }

        if (!allowed)
            return;

        var volume = Math.Clamp(message.Volume, -30f, 6f);
        _audio.PlayPvs(new SoundPathSpecifier(sound), loader, AudioParams.Default.WithVolume(volume));
    }
}

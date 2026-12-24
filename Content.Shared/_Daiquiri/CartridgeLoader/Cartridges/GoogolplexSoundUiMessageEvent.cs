using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class GoogolplexSoundUiMessageEvent : CartridgeMessageEvent
{
    public readonly string Sound;
    public readonly float Volume;

    public GoogolplexSoundUiMessageEvent(string sound, float volume = -5f)
    {
        Sound = sound;
        Volume = volume;
    }
}

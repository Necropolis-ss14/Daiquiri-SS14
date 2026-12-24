using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Genetics.Speech;

[RegisterComponent, NetworkedComponent, Access(typeof(SpeechFontOverrideSystem))]
public sealed partial class SpeechFontOverrideComponent : Component
{
    [DataField(required: true)]
    public string Font = string.Empty;

    [DataField]
    public bool SourceOnly = true;
}

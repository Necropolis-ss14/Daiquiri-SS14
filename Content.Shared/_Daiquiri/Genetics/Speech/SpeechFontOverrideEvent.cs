namespace Content.Shared._Daiquiri.Genetics.Speech;

[ByRefEvent]
public record struct SpeechFontOverrideEvent(EntityUid Source, string Font);

using Content.Shared.Chat;
using Content.Shared.Dataset;
using Content.Shared.EntityEffects;
using Content.Shared.Random.Helpers;
using Content.Shared.Speech;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Shared._Daiquiri.Genetics.EntityEffects;

public sealed partial class Speak : EntityEffectBase<Speak>
{
    [DataField(required: true)]
    public ProtoId<LocalizedDatasetPrototype> Id;

    [DataField]
    public LocId? Prefix;

    [DataField]
    public bool HideChat;

    [DataField]
    public LocId GuidebookText = "entity-effect-guidebook-speak";

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys, ILocalizationManager loc)
        => loc.GetString(GuidebookText, ("chance", Probability));
}

public sealed partial class SpeakEffectSystem : EntityEffectSystem<SpeechComponent, Speak>
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedChatSystem _chat = default!;

    protected override void Effect(Entity<SpeechComponent> ent, ref EntityEffectEvent<Speak> args)
    {
        var proto = _proto.Index(args.Effect.Id);
        var picked = _random.Pick(proto);

        if (args.Effect.Prefix is { } prefix)
            picked = Loc.GetString(prefix) + picked;

        _chat.TrySendInGameICMessage(ent, picked, InGameICChatType.Speak, hideChat: args.Effect.HideChat);
    }
}

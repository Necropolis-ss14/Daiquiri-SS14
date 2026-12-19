using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Genetics.EntityEffects;

public sealed partial class RemoveComponents : EntityEffectBase<RemoveComponents>
{
    [DataField(required: true)]
    public ComponentRegistry Components;

    [DataField]
    public LocId? GuidebookText;

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys, ILocalizationManager loc)
        => GuidebookText is { } text ? loc.GetString(text, ("chance", Probability)) : null;
}

public sealed class RemoveComponentsEffectSystem : EntityEffectSystem<MetaDataComponent, RemoveComponents>
{
    protected override void Effect(Entity<MetaDataComponent> ent, ref EntityEffectEvent<RemoveComponents> args)
    {
        EntityManager.RemoveComponents(ent, args.Effect.Components);
    }
}

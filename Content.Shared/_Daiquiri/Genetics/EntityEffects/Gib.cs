using Content.Shared.EntityEffects;
using Content.Shared.Gibbing;
using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Genetics.EntityEffects;

public sealed partial class Gib : EntityEffectBase<Gib>
{
    [DataField]
    public bool DropGiblets = true;

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys, ILocalizationManager loc)
        => loc.GetString("entity-effect-guidebook-gib", ("chance", Probability));
}

public sealed partial class GibEffectSystem : EntityEffectSystem<TransformComponent, Gib>
{
    [Dependency] private GibbingSystem _gibbing = default!;

    protected override void Effect(Entity<TransformComponent> ent, ref EntityEffectEvent<Gib> args)
    {
        _gibbing.Gib(ent, args.Effect.DropGiblets);
    }
}

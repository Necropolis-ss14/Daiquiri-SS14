using Content.Shared.Interaction;

namespace Content.Shared._Daiquiri.Genetics.Interaction;

public sealed partial class ExtraReachSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ExtraReachComponent, InRangeOverrideEvent>(OnRangeOverride, before: new[] { typeof(TelekinesisSystem) });
    }

    private void OnRangeOverride(Entity<ExtraReachComponent> ent, ref InRangeOverrideEvent args)
    {
        args.Range += ent.Comp.Bonus;
    }
}

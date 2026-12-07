using Content.Shared._Daiquiri.Periscope;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.Client._Daiquiri.Periscope;

public sealed partial class DirectionalSpriteSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DirectionalSpriteComponent, MapInitEvent>(OnDirectionalMapInit);
    }

    private void OnDirectionalMapInit(Entity<DirectionalSpriteComponent> ent, ref MapInitEvent args)
    {
        Apply(ent.Owner, ent.Comp);
    }

    private void Apply(EntityUid uid, DirectionalSpriteComponent comp)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite))
            return;

        var state = Transform(uid).LocalRotation.GetCardinalDir() switch
        {
            Direction.North => comp.North,
            Direction.South => comp.South,
            Direction.West => comp.West,
            _ => comp.East,
        };

        sprite.LayerSetState(0, state);
    }
}

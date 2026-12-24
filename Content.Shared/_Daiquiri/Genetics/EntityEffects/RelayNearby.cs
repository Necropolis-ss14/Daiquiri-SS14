using Content.Shared.EntityEffects;
using Content.Shared.Whitelist;
using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Genetics.EntityEffects;

public sealed partial class RelayNearby : EntityEffectBase<RelayNearby>
{
    [DataField]
    public EntityEffect Effect = default!;

    [DataField(required: true)]
    public string CompName = string.Empty;

    internal Type? Comp;

    [DataField]
    public float Range = 5f;

    [DataField]
    public LookupFlags Flags = LookupFlags.All;

    [DataField]
    public EntityWhitelist? Whitelist;

    [DataField]
    public EntityWhitelist? Blacklist;

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys, ILocalizationManager loc)
        => Effect.EntityEffectGuidebookText(prototype, entSys, loc);
}

public sealed partial class RelayNearbyEffectSystem : EntityEffectSystem<TransformComponent, RelayNearby>
{
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private HashSet<Entity<IComponent>> _found = new();

    protected override void Effect(Entity<TransformComponent> ent, ref EntityEffectEvent<RelayNearby> args)
    {
        var effect = args.Effect;
        if (effect.Comp == null)
        {
            var reg = _factory.GetRegistration(effect.CompName);
            effect.Comp = reg.Type;
        }
        var type = effect.Comp;

        var relayed = effect.Effect;
        var range = effect.Range;
        var flags = effect.Flags;
        var whitelist = effect.Whitelist;
        var blacklist = effect.Blacklist;

        var coords = _transform.GetMapCoordinates(ent, ent.Comp);
        _found.Clear();
        _lookup.GetEntitiesInRange(type, coords, range, _found, flags);
        foreach (var found in _found)
        {
            var uid = found.Owner;
            if (uid == ent.Owner)
                continue;

            if (!_whitelist.CheckBoth(uid, blacklist: blacklist, whitelist: whitelist))
                continue;

            _effects.TryApplyEffect(uid, relayed, args.Scale, args.User);
        }
    }
}

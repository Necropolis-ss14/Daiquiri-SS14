using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage.Systems;
using Content.Shared.Throwing;

namespace Content.Server._Daiquiri.Boss;

// наносит урон, когда предмет с BossThrownDamageComponent во что-то попадает броском.
// заменяет стандартный DamageOtherOnHit для хлама босса (его компонент закрыт для записи извне)
public sealed partial class BossThrownDamageSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossThrownDamageComponent, ThrowDoHitEvent>(OnHit);
    }

    private void OnHit(Entity<BossThrownDamageComponent> ent, ref ThrowDoHitEvent args)
    {
        if (ent.Comp.Damage.Empty)
            return;

        _damageable.TryChangeDamage(args.Target, ent.Comp.Damage, origin: args.Component.Thrower);
    }
}

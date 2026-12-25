using System.Numerics;
using Content.Server.Stunnable;
using Content.Shared._Daiquiri.TideGolem;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Throwing;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.TideGolem;

/// <summary>
/// Скилл «Мусорной новы»: голем вырывает наружу сноп мусора — расширяющееся кольцо обломков
/// бьёт, сбивает с ног и расшвыривает всё живое вокруг. Само кольцо рисует клиент по
/// <see cref="TideScrapNovaComponent"/>, а этот серверный компонент живёт лишь на время проигрывания.
/// </summary>
public sealed partial class TideScrapNovaSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private StunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TideScrapGolemComponent, TideScrapNovaActionEvent>(OnNova);
    }

    private void OnNova(Entity<TideScrapGolemComponent> ent, ref TideScrapNovaActionEvent args)
    {
        if (args.Handled)
            return;

        var golem = ent.Owner;
        var comp = ent.Comp;

        if (comp.AbsorbedEntities.Count < comp.NovaScrapCost)
            return;

        var curTime = _timing.CurTime;
        if (curTime < comp.NextNova)
            return;

        comp.NextNova = curTime + comp.NovaCooldown;

        var origin = _transform.GetMapCoordinates(golem);

        // бьём и разбрасываем всё живое вокруг
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(origin, comp.NovaRadius, mobs, LookupFlags.Uncontained);

        foreach (var (mob, _) in mobs)
        {
            if (mob == golem || !_mobState.IsAlive(mob) || HasComp<TideScrapGolemComponent>(mob))
                continue;

            if (TryComp<PhysicsComponent>(mob, out _))
            {
                var mobMap = _transform.GetMapCoordinates(mob);
                var dir = mobMap.MapId == origin.MapId && (mobMap.Position - origin.Position).LengthSquared() > 0.001f
                    ? Vector2.Normalize(mobMap.Position - origin.Position)
                    : _random.NextVector2(1f);

                _throwing.TryThrow(mob, dir, comp.NovaThrowSpeed, golem);
            }

            var dmg = new DamageSpecifier();
            dmg.DamageDict["Blunt"] = FixedPoint2.New(comp.NovaDamage);
            _damageable.TryChangeDamage(mob, dmg, ignoreResistances: false, interruptsDoAfters: false);

            _stun.TryKnockdown((mob, null), comp.NovaStun, force: true);
        }

        // визуал: снимок мусора, из которого клиент строит кольцо
        var nova = EnsureComp<TideScrapNovaComponent>(golem);
        nova.Scrap.Clear();

        var take = Math.Min(comp.NovaScrapVisualCount, comp.AbsorbedEntities.Count);
        for (var i = 0; i < take; i++)
            nova.Scrap.Add(comp.AbsorbedEntities[i]);

        nova.Radius = comp.NovaRadius;
        nova.DurationSeconds = comp.NovaVisualDuration;
        nova.Until = curTime + TimeSpan.FromSeconds(comp.NovaVisualDuration);
        Dirty(golem, nova);

        args.Handled = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<TideScrapNovaComponent>();
        while (query.MoveNext(out var uid, out var nova))
        {
            if (curTime >= nova.Until)
                RemCompDeferred<TideScrapNovaComponent>(uid);
        }
    }
}

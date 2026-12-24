using System.Numerics;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage;
using Content.Shared.Item;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Projectiles;
using Content.Shared.Throwing;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

// скилл «магнит-вихрь»: стягивает свободный хлам в радиус, крутит кольцом и одним
// залпом кидает всё в живых. этот же вихрь юзает фаза «ура, мусор!»
public sealed partial class BossMagnetVortexSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    // максималка скорости, которую вихрь даёт предмету (защита от «выстреливания»)
    private const float MaxItemSpeed = 22f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossMagnetVortexActionEvent>(OnVortex);
    }

    private void OnVortex(Entity<BossMaskOwnerComponent> ent, ref BossMagnetVortexActionEvent args)
    {
        if (args.Handled)
            return;

        if (HasComp<BossVortexItemComponent>(ent.Owner))
            return;

        var vortex = EnsureComp<BossMagnetVortexComponent>(ent.Owner);
        if (vortex.Active)
            return;

        StartVortex(ent.Owner, vortex);
        args.Handled = true;
    }

    // это чтоб скиллы работали: запускаем вихрь — хватаем свободный хлам в радиусе и готовим к залпу
    public void StartVortex(EntityUid boss, BossMagnetVortexComponent vortex)
    {
        vortex.Active = true;
        vortex.EndTime = _timing.CurTime + TimeSpan.FromSeconds(vortex.Duration);
        vortex.HeldItems.Clear();

        var bossMap = _transform.GetMapCoordinates(boss);
        var items = new HashSet<Entity<ItemComponent>>();
        _lookup.GetEntitiesInRange(bossMap, vortex.Radius, items, LookupFlags.Uncontained);

        foreach (var (uid, _) in items)
        {
            // не хапаем босса, его шмот и чужие вихревые предметы
            if (uid == boss || HasComp<BossVortexItemComponent>(uid) || HasComp<BossMaskOwnerComponent>(uid))
                continue;

            // мобов не хватаем: у них InputMover, а вихрь BodyType меняет — валит TileFrictionController
            if (HasComp<MobStateComponent>(uid) || HasComp<InputMoverComponent>(uid))
                continue;

            // всему подхваченному даём метательный урон, чтоб удар был ощутим
            var dmg = EnsureComp<BossThrownDamageComponent>(uid);
            dmg.Damage = MakeDamage(vortex);

            // чтоб бросок долетал и втыкался (иначе «бросковый» коллайдер живёт миг)
            EnsureComp<EmbeddableProjectileComponent>(uid);
            EnsureComp<ThrowingAngleComponent>(uid);

            var state = EnsureComp<BossVortexItemComponent>(uid);
            state.Boss = boss;

            if (TryComp<PhysicsComponent>(uid, out var physics))
            {
                // BodyType не трогаем: предметы и так Dynamic, а мобам вихрь не даём
                _physics.SetBodyStatus(uid, physics, BodyStatus.InAir); // игнорим трение пола
                _physics.SetCanCollide(uid, false); // пока крутится — не втыкается в стены и мобов
                _physics.SetAwake((uid, physics), true);
            }

            vortex.HeldItems.Add(uid);
        }
    }

    private static DamageSpecifier MakeDamage(BossMagnetVortexComponent vortex)
    {
        return new DamageSpecifier
        {
            DamageDict =
            {
                ["Blunt"] = 12,
                ["Piercing"] = 10,
            },
        };
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BossMagnetVortexComponent>();
        while (query.MoveNext(out var boss, out var vortex))
        {
            if (!vortex.Active)
                continue;

            if (vortex.EndTime is not { } end || curTime >= end)
            {
                FinishVortex(boss, vortex);
                continue;
            }

            SteerHeldItems(boss, vortex, frameTime);
        }
    }

    private void SteerHeldItems(EntityUid boss, BossMagnetVortexComponent vortex, float frameTime)
    {
        var bossMap = _transform.GetMapCoordinates(boss);

        for (var i = vortex.HeldItems.Count - 1; i >= 0; i--)
        {
            var item = vortex.HeldItems[i];
            if (!Exists(item) || TerminatingOrDeleted(item) || !TryComp<PhysicsComponent>(item, out var physics))
            {
                vortex.HeldItems.RemoveAt(i);
                continue;
            }

            var itemMap = _transform.GetMapCoordinates(item);
            if (itemMap.MapId != bossMap.MapId)
            {
                vortex.HeldItems.RemoveAt(i);
                continue;
            }

            var toItem = itemMap.Position - bossMap.Position;
            var dist = toItem.Length();

            Vector2 radialDir;
            if (dist < 0.01f)
                radialDir = new Vector2(1f, 0f);
            else
                radialDir = toItem / dist;

            var tangential = new Vector2(-radialDir.Y, radialDir.X);
            var radialError = dist - vortex.TargetRadius;

            // крутим по касательной и подтягиваем/толкаем на нужный радиус кольца
            var desired = tangential * vortex.SpinSpeed - radialDir * (radialError * vortex.PullStrength);

            if (desired.LengthSquared() > MaxItemSpeed * MaxItemSpeed)
                desired = Vector2.Normalize(desired) * MaxItemSpeed;

            _physics.SetBodyStatus(item, physics, BodyStatus.InAir);
            _physics.SetLinearVelocity(item, desired, body: physics);
            _physics.SetAngularVelocity(item, 8f, body: physics);
        }
    }

    private void FinishVortex(EntityUid boss, BossMagnetVortexComponent vortex)
    {
        vortex.Active = false;
        vortex.EndTime = null;

        // ищем живых врагов для залпа
        var bossMap = _transform.GetMapCoordinates(boss);
        var targets = new List<EntityUid>();
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(bossMap, vortex.Radius * 2f, mobs, LookupFlags.Uncontained);
        foreach (var (uid, _) in mobs)
        {
            if (uid == boss || HasComp<BossMaskOwnerComponent>(uid))
                continue;

            if (!_mobState.IsAlive(uid))
                continue;

            targets.Add(uid);
        }

        foreach (var item in vortex.HeldItems)
        {
            if (!Exists(item) || TerminatingOrDeleted(item))
                continue;

            RemComp<BossVortexItemComponent>(item);

            if (TryComp<PhysicsComponent>(item, out var physics))
                _physics.SetBodyStatus(item, physics, BodyStatus.OnGround);

            Vector2 throwDir;
            if (targets.Count > 0)
            {
                // кидаем в ближайшего живого врага
                var itemMap = _transform.GetMapCoordinates(item);
                var nearest = targets[0];
                var nearestDist = float.MaxValue;
                foreach (var t in targets)
                {
                    var d = (_transform.GetMapCoordinates(t).Position - itemMap.Position).LengthSquared();
                    if (d < nearestDist)
                    {
                        nearestDist = d;
                        nearest = t;
                    }
                }

                var targetMap = _transform.GetMapCoordinates(nearest);
                var diff = targetMap.Position - itemMap.Position;
                throwDir = diff.LengthSquared() > 0.0001f ? diff : _random.NextVector2(1f);
            }
            else
            {
                // нет цели — хлам просто разлетается во все стороны
                throwDir = _random.NextVector2(1f);
            }

            var throwDistance = throwDir.Length();
            if (throwDistance < 0.5f)
                throwDistance = 0.5f;

            // возвращаем коллайдер, чтоб хлам долетел и воткнулся в цель
            if (TryComp<PhysicsComponent>(item, out var throwPhysics))
                _physics.SetCanCollide(item, true);

            _throwing.TryThrow(item, throwDir, vortex.ThrowSpeed, boss);
        }

        vortex.HeldItems.Clear();
    }
}

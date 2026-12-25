using System.Numerics;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class BossFlyingSpearSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly SoundSpecifier WhistleSound = new SoundPathSpecifier("/Audio/_Daiquiri/Events/spear_whistle.ogg");
    private static readonly SoundSpecifier HitSound = new SoundPathSpecifier("/Audio/Weapons/bladeslice.ogg");

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BossMaskOwnerComponent, BossFlyingSpearActionEvent>(OnActivate);
    }

    private void OnActivate(Entity<BossMaskOwnerComponent> ent, ref BossFlyingSpearActionEvent args)
    {
        if (args.Handled)
            return;

        var boss = ent.Owner;
        var bossCoords = _transform.GetMapCoordinates(boss);

        var existingQuery = EntityQueryEnumerator<BossFlyingSpearComponent>();
        while (existingQuery.MoveNext(out _, out var existing))
        {
            if (existing.Boss == boss)
                return;
        }

        var firstTarget = FindNextTarget(boss, bossCoords, new HashSet<EntityUid>(), 10f);
        if (firstTarget == null)
            return;

        EntityUid? heldSpear = null;
        if (TryComp<HandsComponent>(boss, out var hands))
        {
            foreach (var held in _hands.EnumerateHeld((boss, hands)))
            {
                if (HasComp<MeleeWeaponComponent>(held))
                {
                    heldSpear = held;
                    break;
                }
            }
        }

        var spearUid = Spawn("SpearBossTazinide", bossCoords);
        _physics.SetCanCollide(spearUid, false);

        var light = _light.EnsureLight(spearUid);
        _light.SetRadius(spearUid, 3.0f, light);
        _light.SetEnergy(spearUid, 2.5f, light);
        _light.SetColor(spearUid, Color.FromHex("#38BDF8"), light);

        if (heldSpear != null && Exists(heldSpear.Value))
        {
            _hands.TryDrop(boss, heldSpear.Value, checkActionBlocker: false);
            _transform.DetachEntity(heldSpear.Value, Transform(heldSpear.Value));
        }

        var firstPos = _transform.GetMapCoordinates(firstTarget.Value);
        var initDir = firstPos.Position - bossCoords.Position;
        initDir = initDir.LengthSquared() > 0.001f ? Vector2.Normalize(initDir) : Vector2.UnitY;

        var comp = EnsureComp<BossFlyingSpearComponent>(spearUid);
        comp.Boss = boss;
        comp.OriginalWeapon = heldSpear;
        comp.CurrentTarget = firstTarget;
        comp.CurrentDir = initDir;
        comp.CurrentSpeed = 5f;
        comp.ExpireTime = _timing.CurTime + TimeSpan.FromSeconds(10.0);

        _transform.SetWorldRotation(spearUid, initDir.ToAngle() - MathF.PI / 4f);
        _audio.PlayPvs(WhistleSound, boss, AudioParams.Default.WithPitchScale(1.0f));
        args.Handled = true;
    }
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var toDelete = new List<(EntityUid Spear, BossFlyingSpearComponent Comp)>();

        var query = EntityQueryEnumerator<BossFlyingSpearComponent, TransformComponent>();
        while (query.MoveNext(out var spearUid, out var comp, out var spearXform))
        {
            if (!Exists(comp.Boss) || TerminatingOrDeleted(comp.Boss) || _mobState.IsDead(comp.Boss))
            {
                toDelete.Add((spearUid, comp));
                continue;
            }

            if (curTime >= comp.ExpireTime || comp.HitTargets.Count >= comp.MaxHits)
                comp.Returning = true;

            var spearPos = _transform.GetMapCoordinates(spearUid, spearXform);
            var bossPos = _transform.GetMapCoordinates(comp.Boss);

            if (comp.ImpaledTarget is { } impaled && Exists(impaled) && !TerminatingOrDeleted(impaled))
            {
                if (curTime >= comp.NextBloodTrailTime)
                {
                    comp.NextBloodTrailTime = curTime + TimeSpan.FromSeconds(0.18);
                    Spawn("PuddleBloodSmall", spearPos);
                }
            }

            if (comp.Returning)
            {
                var toBoss = bossPos.Position - spearPos.Position;
                var distToBoss = toBoss.Length();
                if (distToBoss <= 0.8f || spearPos.MapId != bossPos.MapId)
                {
                    toDelete.Add((spearUid, comp));
                    continue;
                }

                var desiredDir = toBoss / distToBoss;
                comp.CurrentDir = SteerDirection(comp.CurrentDir, desiredDir, comp.TurnSpeed * 1.4f * frameTime);
                comp.CurrentSpeed = MathHelper.Lerp(comp.CurrentSpeed, comp.Speed * 1.3f, Math.Clamp(frameTime * 6f, 0f, 1f));

                _transform.SetWorldPosition(spearUid, spearPos.Position + comp.CurrentDir * (comp.CurrentSpeed * frameTime));
                _transform.SetWorldRotation(spearUid, comp.CurrentDir.ToAngle() - MathF.PI / 4f);
                continue;
            }

            if (comp.CurrentTarget == null || !Exists(comp.CurrentTarget.Value) ||
                TerminatingOrDeleted(comp.CurrentTarget.Value) || !_mobState.IsAlive(comp.CurrentTarget.Value))
            {
                comp.CurrentTarget = FindNextTarget(comp.Boss, bossPos, comp.HitTargets, comp.SearchRadius);
                if (comp.CurrentTarget == null)
                {
                    comp.Returning = true;
                    continue;
                }
            }

            var targetUid = comp.CurrentTarget.Value;
            var targetPos = _transform.GetMapCoordinates(targetUid);
            if (targetPos.MapId != spearPos.MapId)
            {
                comp.Returning = true;
                continue;
            }

            var toTarget = targetPos.Position - spearPos.Position;
            var dist = toTarget.Length();

            if (dist <= 0.7f)
            {
                var damage = new DamageSpecifier();
                damage.DamageDict["Piercing"] = FixedPoint2.New(18);
                damage.DamageDict["Slash"] = FixedPoint2.New(8);
                _damageable.TryChangeDamage(targetUid, damage, origin: comp.Boss);

                _audio.PlayPvs(HitSound, targetUid);
                Spawn("EffectSparks", targetPos);
                comp.HitTargets.Add(targetUid);

                var next = comp.HitTargets.Count >= comp.MaxHits
                    ? null
                    : FindNextTarget(comp.Boss, bossPos, comp.HitTargets, comp.SearchRadius);

                if (next == null)
                {
                    ImpaleTarget(spearUid, comp, targetUid);
                    comp.Returning = true;
                }
                else
                {
                    comp.CurrentTarget = next;
                    comp.CurrentSpeed *= 0.75f;
                }

                continue;
            }

            var targetDir = toTarget / dist;
            comp.CurrentDir = SteerDirection(comp.CurrentDir, targetDir, comp.TurnSpeed * frameTime);
            comp.CurrentSpeed = MathHelper.Lerp(comp.CurrentSpeed, comp.Speed, Math.Clamp(frameTime * 5f, 0f, 1f));

            _transform.SetWorldPosition(spearUid, spearPos.Position + comp.CurrentDir * (comp.CurrentSpeed * frameTime));
            _transform.SetWorldRotation(spearUid, comp.CurrentDir.ToAngle() - MathF.PI / 4f);
        }

        foreach (var (spearUid, comp) in toDelete)
        {
            ReleaseImpaled(comp);

            if (Exists(comp.Boss) && comp.OriginalWeapon != null && Exists(comp.OriginalWeapon.Value))
            {
                _transform.SetCoordinates(comp.OriginalWeapon.Value, Transform(comp.Boss).Coordinates);
                _hands.TryPickupAnyHand(comp.Boss, comp.OriginalWeapon.Value);
            }

            if (Exists(spearUid))
                QueueDel(spearUid);
        }
    }

    private void ImpaleTarget(EntityUid spearUid, BossFlyingSpearComponent comp, EntityUid targetUid)
    {
        if (HasComp<BossFleshColossusPartComponent>(targetUid))
            return;

        comp.ImpaledTarget = targetUid;
        _physics.SetCanCollide(targetUid, false);
        _stun.TryKnockdown(targetUid, TimeSpan.FromSeconds(2.5), drop: false);
        _transform.SetParent(targetUid, spearUid);
        _transform.SetLocalPositionRotation(targetUid, new Vector2(0.18f, 0.18f), Angle.Zero);
        Spawn("PuddleBlood", _transform.GetMapCoordinates(targetUid));
    }

    private void ReleaseImpaled(BossFlyingSpearComponent comp)
    {
        if (comp.ImpaledTarget is not { } impaled || !Exists(impaled) || TerminatingOrDeleted(impaled))
            return;

        _transform.AttachToGridOrMap(impaled);
        _physics.SetCanCollide(impaled, true);

        if (Exists(comp.Boss))
        {
            var bossPos = _transform.GetMapCoordinates(comp.Boss).Position;
            var dropPos = _transform.GetMapCoordinates(impaled).Position;
            var push = dropPos - bossPos;
            if (push.LengthSquared() < 0.001f)
                push = Vector2.UnitY;
            _throwing.TryThrow(impaled, push, 4f, comp.Boss);
        }
    }

    private static Vector2 SteerDirection(Vector2 current, Vector2 desired, float maxRadians)
    {
        var curAngle = current.ToAngle();
        var desAngle = desired.ToAngle();
        var diff = Angle.ShortestDistance(curAngle, desAngle);
        var step = Math.Clamp((float)diff.Theta, -maxRadians, maxRadians);
        return (curAngle + step).ToVec();
    }

    private EntityUid? FindNextTarget(EntityUid boss, MapCoordinates bossPos, HashSet<EntityUid> excluded, float radius)
    {
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(bossPos, radius, mobs, LookupFlags.Uncontained);

        EntityUid? best = null;
        var bestDistSq = float.MaxValue;

        foreach (var (candidate, _) in mobs)
        {
            if (candidate == boss || excluded.Contains(candidate))
                continue;

            if (!_mobState.IsAlive(candidate))
                continue;

            if (!HasComp<HumanoidAppearanceComponent>(candidate))
                continue;

            if (HasComp<BossMaskOwnerComponent>(candidate))
                continue;

            if (_faction.IsEntityFriendly(boss, candidate))
                continue;

            var pos = _transform.GetMapCoordinates(candidate);
            if (pos.MapId != bossPos.MapId)
                continue;

            var dSq = (pos.Position - bossPos.Position).LengthSquared();
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = candidate;
            }
        }

        return best;
    }
}
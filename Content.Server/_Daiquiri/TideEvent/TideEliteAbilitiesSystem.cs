using System.Numerics;
using Content.Server._Daiquiri.Masks;
using Content.Server.Atmos.EntitySystems;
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
using Content.Shared.Popups;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class TideEliteAbilitiesSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private FlammableSystem _flammable = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    private static readonly SoundSpecifier SaberThrowSound = new SoundPathSpecifier("/Audio/Weapons/bladeslice.ogg");
    private static readonly SoundSpecifier SpinSound = new SoundPathSpecifier("/Audio/Weapons/chainsaw.ogg");

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var curTime = _timing.CurTime;
        UpdateJediAI(curTime);
        UpdateThrownSabers(frameTime, curTime);
        UpdateBerserkerAI(frameTime, curTime);
        UpdateExtraAbilities(curTime);
    }

    private void UpdateJediAI(TimeSpan curTime)
    {
        var query = EntityQueryEnumerator<TideJediThrowBladeComponent, TransformComponent>();
        while (query.MoveNext(out var jedi, out var comp, out var xform))
        {
            if (curTime < comp.NextUseTime || !_mobState.IsAlive(jedi))
                continue;

            var jediPos = _transform.GetMapCoordinates(jedi, xform);
            var target = FindNearestEnemy(jedi, jediPos, 2.5f, 7.5f);
            if (target == null)
                continue;

            EntityUid? heldWeapon = null;
            if (TryComp<HandsComponent>(jedi, out var hands))
            {
                foreach (var held in _hands.EnumerateHeld((jedi, hands)))
                {
                    if (HasComp<MeleeWeaponComponent>(held))
                    {
                        heldWeapon = held;
                        break;
                    }
                }
            }
            if (heldWeapon == null)
                continue;

            comp.NextUseTime = curTime + comp.Cooldown;
            _popup.PopupEntity("Бросок клинка!", jedi, PopupType.SmallCaution);

            var targetPos = _transform.GetMapCoordinates(target.Value);
            var dir = targetPos.Position - jediPos.Position;
            dir = dir.LengthSquared() > 0.001f ? Vector2.Normalize(dir) : Vector2.UnitY;
            var perp = new Vector2(-dir.Y, dir.X) * (_random.Prob(0.5f) ? 1f : -1f);

            var saberProj = Spawn("FuelSwordDoubleActivated", jediPos);
            _physics.SetCanCollide(saberProj, false);

            _hands.TryDrop(jedi, heldWeapon.Value, checkActionBlocker: false);
            _transform.DetachEntity(heldWeapon.Value, Transform(heldWeapon.Value));

            var thrown = EnsureComp<TideThrownSaberComponent>(saberProj);
            thrown.Thrower = jedi;
            thrown.OriginalWeapon = heldWeapon;
            thrown.Velocity = dir * 9.5f + perp * 3.0f;
            thrown.TurnAccel = -perp * 7.5f;
            thrown.ReturnTime = curTime + TimeSpan.FromSeconds(0.75);
            thrown.ExpireTime = curTime + TimeSpan.FromSeconds(4.0);

            _audio.PlayPvs(SaberThrowSound, jedi, AudioParams.Default.WithPitchScale(0.85f));
        }
    }
    private void UpdateThrownSabers(float frameTime, TimeSpan curTime)
    {
        var toDelete = new List<(EntityUid Saber, TideThrownSaberComponent Comp)>();
        var query = EntityQueryEnumerator<TideThrownSaberComponent, TransformComponent>();

        while (query.MoveNext(out var saber, out var comp, out var xform))
        {
            if (!Exists(comp.Thrower) || TerminatingOrDeleted(comp.Thrower) || _mobState.IsDead(comp.Thrower) || curTime >= comp.ExpireTime)
            {
                toDelete.Add((saber, comp));
                continue;
            }

            var saberPos = _transform.GetMapCoordinates(saber, xform);
            var throwerPos = _transform.GetMapCoordinates(comp.Thrower);
            if (saberPos.MapId != throwerPos.MapId)
            {
                toDelete.Add((saber, comp));
                continue;
            }

            if (curTime >= comp.ReturnTime)
            {
                var toOwner = throwerPos.Position - saberPos.Position;
                var dist = toOwner.Length();
                if (dist <= 0.75f)
                {
                    toDelete.Add((saber, comp));
                    continue;
                }
                var desired = (toOwner / dist) * 11.5f;
                comp.Velocity = Vector2.Lerp(comp.Velocity, desired, Math.Clamp(frameTime * 8f, 0f, 1f));
            }
            else
            {
                comp.Velocity += comp.TurnAccel * frameTime;
            }

            _transform.SetWorldPosition(saber, saberPos.Position + comp.Velocity * frameTime);
            _transform.SetWorldRotation(saber, _transform.GetWorldRotation(saber) + 22f * frameTime);

            var mobs = new HashSet<Entity<MobStateComponent>>();
            _lookup.GetEntitiesInRange(saberPos, 0.85f, mobs, LookupFlags.Uncontained);
            foreach (var (m, _) in mobs)
            {
                if (m == comp.Thrower || comp.HitTargets.Contains(m) || !_mobState.IsAlive(m))
                    continue;
                if (HasComp<BossMaskOwnerComponent>(m) || _faction.IsEntityFriendly(comp.Thrower, m))
                    continue;

                var dmg = new DamageSpecifier();
                dmg.DamageDict["Slash"] = FixedPoint2.New(14);
                dmg.DamageDict["Heat"] = FixedPoint2.New(10);
                _damageable.TryChangeDamage(m, dmg, origin: comp.Thrower);
                _flammable.AdjustFireStacks(m, 2.5f, ignite: true);
                _audio.PlayPvs(SaberThrowSound, m);
                Spawn("EffectSparks", _transform.GetMapCoordinates(m));
                comp.HitTargets.Add(m);
            }
        }

        foreach (var (saber, comp) in toDelete)
        {
            if (Exists(comp.Thrower) && comp.OriginalWeapon is { } orig && Exists(orig))
            {
                _transform.SetCoordinates(orig, Transform(comp.Thrower).Coordinates);
                _hands.TryPickupAnyHand(comp.Thrower, orig);
            }
            if (Exists(saber))
                QueueDel(saber);
        }
    }

    private void UpdateBerserkerAI(float frameTime, TimeSpan curTime)
    {
        var query = EntityQueryEnumerator<TideBerserkerSpinComponent, TransformComponent>();
        while (query.MoveNext(out var berserker, out var comp, out var xform))
        {
            if (!_mobState.IsAlive(berserker))
            {
                comp.IsSpinning = false;
                continue;
            }

            var pos = _transform.GetMapCoordinates(berserker, xform);

            if (!comp.IsSpinning)
            {
                if (curTime < comp.NextUseTime)
                    continue;

                var enemy = FindNearestEnemy(berserker, pos, 0f, 3.2f);
                if (enemy == null)
                    continue;

                comp.IsSpinning = true;
                comp.SpinEndTime = curTime + TimeSpan.FromSeconds(2.4);
                comp.NextTickTime = curTime;
                comp.NextUseTime = curTime + comp.Cooldown;

                _popup.PopupEntity("ВЖЖЖЖ! МЯСОРУБКА!", berserker, PopupType.LargeCaution);
                _audio.PlayPvs(SpinSound, berserker, AudioParams.Default.WithPitchScale(1.15f));
                continue;
            }

            if (curTime >= comp.SpinEndTime)
            {
                comp.IsSpinning = false;
                _transform.SetWorldRotation(berserker, Angle.Zero);
                continue;
            }

            _transform.SetWorldRotation(berserker, _transform.GetWorldRotation(berserker) + 24f * frameTime);

            var target = FindNearestEnemy(berserker, pos, 0f, 5.0f);
            if (target != null)
            {
                var tPos = _transform.GetMapCoordinates(target.Value);
                if (tPos.MapId == pos.MapId)
                {
                    var diff = tPos.Position - pos.Position;
                    if (diff.LengthSquared() > 0.25f)
                    {
                        var step = Vector2.Normalize(diff) * (4.2f * frameTime);
                        _transform.SetWorldPosition(berserker, pos.Position + step);
                    }
                }
            }

            if (curTime >= comp.NextTickTime)
            {
                comp.NextTickTime = curTime + TimeSpan.FromSeconds(0.35);
                Spawn("EffectSparks", pos);

                var mobs = new HashSet<Entity<MobStateComponent>>();
                _lookup.GetEntitiesInRange(pos, 1.45f, mobs, LookupFlags.Uncontained);
                foreach (var (m, _) in mobs)
                {
                    if (m == berserker || !_mobState.IsAlive(m))
                        continue;
                    if (HasComp<BossMaskOwnerComponent>(m) || _faction.IsEntityFriendly(berserker, m))
                        continue;

                    var dmg = new DamageSpecifier();
                    dmg.DamageDict["Slash"] = FixedPoint2.New(9);
                    dmg.DamageDict["Blunt"] = FixedPoint2.New(3);
                    _damageable.TryChangeDamage(m, dmg, origin: berserker);
                    Spawn("PuddleBloodSmall", _transform.GetMapCoordinates(m));

                    var push = _transform.GetMapCoordinates(m).Position - pos.Position;
                    if (push.LengthSquared() > 0.001f)
                        _throwing.TryThrow(m, push, 3.5f, berserker);
                }
            }
        }
    }

    private EntityUid? FindNearestEnemy(EntityUid user, MapCoordinates pos, float minDist, float maxDist)
    {
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(pos, maxDist, mobs, LookupFlags.Uncontained);

        EntityUid? best = null;
        var bestSq = float.MaxValue;
        var minSq = minDist * minDist;

        foreach (var (c, _) in mobs)
        {
            if (c == user || !_mobState.IsAlive(c) || !HasComp<HumanoidAppearanceComponent>(c))
                continue;
            if (HasComp<BossMaskOwnerComponent>(c) || _faction.IsEntityFriendly(user, c))
                continue;

            var cPos = _transform.GetMapCoordinates(c);
            if (cPos.MapId != pos.MapId)
                continue;

            var dSq = (cPos.Position - pos.Position).LengthSquared();
            if (dSq >= minSq && dSq < bestSq)
            {
                bestSq = dSq;
                best = c;
            }
        }
        return best;
    }
}
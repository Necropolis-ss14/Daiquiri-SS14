using System.Numerics;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Atmos.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class TideEliteAbilitiesSystem
{
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private MovementSpeedModifierSystem _moveSpeed = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly SoundSpecifier BashSound = new SoundPathSpecifier("/Audio/Weapons/smash.ogg");
    private static readonly SoundSpecifier StimSound = new SoundPathSpecifier("/Audio/Effects/glass_break2.ogg");

    private static readonly ProtoId<DamageTypePrototype> HealBlunt = "Blunt";
    private static readonly ProtoId<DamageTypePrototype> HealSlash = "Slash";
    private static readonly ProtoId<DamageTypePrototype> HealPiercing = "Piercing";
    private static readonly ProtoId<DamageTypePrototype> HealHeat = "Heat";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TidePyroFrenzyComponent, RefreshMovementSpeedModifiersEvent>(OnPyroSpeed);
        SubscribeLocalEvent<TideChemistStimBuffComponent, ComponentStartup>(OnStimRefresh);
        SubscribeLocalEvent<TideChemistStimBuffComponent, ComponentShutdown>(OnStimRefresh);
        SubscribeLocalEvent<TideChemistStimBuffComponent, RefreshMovementSpeedModifiersEvent>(OnStimSpeed);
    }

    private void OnPyroSpeed(Entity<TidePyroFrenzyComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.IsBurning)
            args.ModifySpeed(1.15f, 1.15f);
    }

    private void OnStimRefresh<T>(Entity<TideChemistStimBuffComponent> ent, ref T args)
    {
        _moveSpeed.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnStimSpeed(Entity<TideChemistStimBuffComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        args.ModifySpeed(1.2f, 1.2f);
    }

    private void UpdateExtraAbilities(TimeSpan curTime)
    {
        var knightQuery = EntityQueryEnumerator<TideKnightBashComponent, TransformComponent>();
        while (knightQuery.MoveNext(out var knight, out var comp, out var xform))
        {
            if (curTime < comp.NextUseTime || !_mobState.IsAlive(knight))
                continue;

            var pos = _transform.GetMapCoordinates(knight, xform);
            var target = FindNearestEnemy(knight, pos, 2.0f, 5.0f);
            if (target == null)
                continue;

            comp.NextUseTime = curTime + comp.Cooldown;
            var targetPos = _transform.GetMapCoordinates(target.Value);
            var dir = targetPos.Position - pos.Position;
            dir = dir.LengthSquared() > 0.001f ? Vector2.Normalize(dir) : Vector2.UnitY;

            _throwing.TryThrow(knight, dir * 3.5f, 12f, knight, pushbackRatio: 0f);
            _stun.TryKnockdown(target.Value, TimeSpan.FromSeconds(1.5), refresh: true);
            _flammable.AdjustFireStacks(target.Value, 2.0f, ignite: true);
            _audio.PlayPvs(BashSound, knight);
            _popup.PopupEntity("Удар раскалённым щитом!", knight, PopupType.SmallCaution);
        }

        var chemQuery = EntityQueryEnumerator<TideChemistGasComponent, TransformComponent>();
        while (chemQuery.MoveNext(out var chem, out var comp, out var xform))
        {
            if (curTime < comp.NextUseTime || !_mobState.IsAlive(chem))
                continue;

            var pos = _transform.GetMapCoordinates(chem, xform);
            if (FindNearestEnemy(chem, pos, 0f, 8.0f) == null)
                continue;

            comp.NextUseTime = curTime + comp.Cooldown;

            var heal = new DamageSpecifier();
            heal.DamageDict[HealBlunt] = -8;
            heal.DamageDict[HealSlash] = -8;
            heal.DamageDict[HealPiercing] = -8;
            heal.DamageDict[HealHeat] = -8;

            foreach (var ally in _lookup.GetEntitiesInRange<TideMinionComponent>(pos, 5.0f, LookupFlags.Dynamic))
            {
                if (!_mobState.IsAlive(ally.Owner))
                    continue;

                _damageable.TryChangeDamage(ally.Owner, heal, ignoreResistances: true);
                var buff = EnsureComp<TideChemistStimBuffComponent>(ally.Owner);
                buff.EndTime = curTime + TimeSpan.FromSeconds(4.0);
                _moveSpeed.RefreshMovementSpeedModifiers(ally.Owner);
            }

            _audio.PlayPvs(StimSound, chem);
            _popup.PopupEntity("Радужный стимулятор для братвы!", chem, PopupType.SmallCaution);
        }

        var stimQuery = EntityQueryEnumerator<TideChemistStimBuffComponent>();
        while (stimQuery.MoveNext(out var uid, out var buff))
        {
            if (curTime >= buff.EndTime)
                RemComp<TideChemistStimBuffComponent>(uid);
        }

        var pyroQuery = EntityQueryEnumerator<TidePyroFrenzyComponent, FlammableComponent>();
        while (pyroQuery.MoveNext(out var pyro, out var comp, out var flam))
        {
            var burning = flam.OnFire && _mobState.IsAlive(pyro);
            if (burning != comp.IsBurning)
            {
                comp.IsBurning = burning;
                _moveSpeed.RefreshMovementSpeedModifiers(pyro);
            }

            if (burning && curTime >= comp.NextCryTime)
            {
                comp.NextCryTime = curTime + TimeSpan.FromSeconds(8.0);
                _popup.PopupEntity("ГОРИ-ГОРИ ЯСНО!", pyro, PopupType.SmallCaution);
            }
        }
    }
}
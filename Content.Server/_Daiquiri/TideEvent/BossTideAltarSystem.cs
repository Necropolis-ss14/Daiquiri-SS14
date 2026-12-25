using System.Numerics;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared._Starlight.NameConfusion;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Humanoid;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class BossTideAltarSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NameConfusionSystem _nameConfusion = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly SoundSpecifier BreakSound = new SoundPathSpecifier("/Audio/Effects/glass_break1.ogg");
    private static readonly SoundSpecifier SparkSound = new SoundPathSpecifier("/Audio/Effects/sparks1.ogg");
    private static readonly SoundSpecifier StepPainSound = new SoundPathSpecifier("/Audio/Effects/tesla_consume.ogg");
    private static readonly ProtoId<DamageTypePrototype> BurnType = "Heat";

    private TimeSpan _nextPopupTime;
    private TimeSpan _nextAuraTick;
    private TimeSpan _nextDoorPulse;
    private readonly HashSet<EntityUid> _radioRange = new();
    private readonly HashSet<EntityUid> _wireRange = new();
    private readonly HashSet<EntityUid> _gazeRange = new();
    private readonly Dictionary<EntityUid, Vector2> _lastPos = new();
    private readonly Dictionary<EntityUid, float> _stepDist = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, DamageModifyEvent>(OnBossDamageModify);
        SubscribeLocalEvent<TideMinionComponent, DamageModifyEvent>(OnMinionDamageModify);
        SubscribeLocalEvent<MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<BossTideAltarComponent, ComponentShutdown>(OnAltarDestroyed);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextAuraTick)
            return;

        _nextAuraTick = _timing.CurTime + TimeSpan.FromSeconds(0.35);
        var pulseDoors = _timing.CurTime >= _nextDoorPulse;
        if (pulseDoors)
            _nextDoorPulse = _timing.CurTime + TimeSpan.FromSeconds(8.0);

        _radioRange.Clear();
        _wireRange.Clear();
        _gazeRange.Clear();

        var altarQuery = EntityQueryEnumerator<BossTideAltarComponent, TransformComponent>();
        while (altarQuery.MoveNext(out var altarUid, out var altar, out var altarXform))
        {
            if (Terminating(altarUid))
                continue;

            var maxRadius = Math.Max(altar.GazeRadius, Math.Max(altar.RadioIllusionRadius, altar.WireChaosRadius));
            if (maxRadius <= 0f)
                continue;

            var mapPos = _transform.GetMapCoordinates(altarUid, altarXform);

            foreach (var target in _lookup.GetEntitiesInRange<HumanoidAppearanceComponent>(mapPos, maxRadius, LookupFlags.Dynamic))
            {
                if (IsTideMember(target.Owner))
                    continue;

                var dist = (_transform.GetMapCoordinates(target.Owner).Position - mapPos.Position).Length();
                if (altar.RadioIllusionRadius > 0f && dist <= altar.RadioIllusionRadius)
                    _radioRange.Add(target.Owner);

                if (altar.WireChaosRadius > 0f && dist <= altar.WireChaosRadius)
                    _wireRange.Add(target.Owner);

                if (altar.GazeRadius > 0f && dist <= altar.GazeRadius)
                    _gazeRange.Add(target.Owner);
            }

            if (pulseDoors && altar.WireChaosRadius > 0f)
            {
                _audio.PlayPvs(SparkSound, altarUid);
                foreach (var doorEnt in _lookup.GetEntitiesInRange<DoorComponent>(mapPos, altar.WireChaosRadius, LookupFlags.Static))
                {
                    if (TryComp<DoorBoltComponent>(doorEnt.Owner, out var bolt) && bolt.BoltsDown)
                        _door.SetBoltsDown((doorEnt.Owner, bolt), false);

                    if (doorEnt.Comp.State == DoorState.Closed)
                        _door.TryOpen(doorEnt.Owner, doorEnt.Comp);
                    else if (doorEnt.Comp.State == DoorState.Open && _random.Prob(0.5f))
                        _door.TryClose(doorEnt.Owner, doorEnt.Comp);
                }
            }
        }

        UpdateStepDamage();
        SyncAuras();
    }
    private void SyncAuras()
    {
        foreach (var uid in _radioRange)
        {
            if (!HasComp<TideRadioIllusionComponent>(uid))
            {
                AddComp<TideRadioIllusionComponent>(uid);
                var confusion = EnsureComp<NameConfusionComponent>(uid);
                _nameConfusion.AddConfusedName(uid, "грейтайдер", confusion);
                _nameConfusion.ConfuseName(uid, confusion, forced: true);
            }
        }

        var activeRadio = EntityQueryEnumerator<TideRadioIllusionComponent>();
        while (activeRadio.MoveNext(out var uid, out _))
        {
            if (_radioRange.Contains(uid))
                continue;

            RemComp<TideRadioIllusionComponent>(uid);
            if (TryComp<NameConfusionComponent>(uid, out var confusion))
            {
                _nameConfusion.RestoreName(uid, confusion);
                RemComp<NameConfusionComponent>(uid);
            }
        }

        foreach (var uid in _wireRange)
        {
            if (!HasComp<TideWireInvertComponent>(uid))
            {
                AddComp<TideWireInvertComponent>(uid);
                _popup.PopupEntity("Проводка коротит — управление инвертировано!", uid, uid, PopupType.SmallCaution);
            }
        }

        var activeWire = EntityQueryEnumerator<TideWireInvertComponent>();
        while (activeWire.MoveNext(out var uid, out _))
        {
            if (!_wireRange.Contains(uid))
                RemComp<TideWireInvertComponent>(uid);
        }
    }

    private void UpdateStepDamage()
    {
        DamageSpecifier? stepDmg = null;

        foreach (var uid in _gazeRange)
        {
            var curPos = _transform.GetMapCoordinates(uid).Position;
            if (!_lastPos.TryGetValue(uid, out var prevPos))
            {
                _lastPos[uid] = curPos;
                _stepDist[uid] = 0f;
                continue;
            }

            var moved = (curPos - prevPos).Length();
            _lastPos[uid] = curPos;

            if (moved > 5f)
                continue;

            var acc = _stepDist.GetValueOrDefault(uid) + moved;
            if (acc >= 2.0f)
            {
                acc -= 2.0f;
                stepDmg ??= new DamageSpecifier(_proto.Index(BurnType), 6);
                _damageable.TryChangeDamage(uid, stepDmg);
                _audio.PlayPvs(StepPainSound, uid);
                _popup.PopupEntity("Кровавое око жжёт за каждый шаг!", uid, uid, PopupType.SmallCaution);
            }

            _stepDist[uid] = acc;
        }

        var toRemove = new List<EntityUid>();
        foreach (var uid in _lastPos.Keys)
        {
            if (!_gazeRange.Contains(uid))
                toRemove.Add(uid);
        }

        foreach (var uid in toRemove)
        {
            _lastPos.Remove(uid);
            _stepDist.Remove(uid);
        }
    }

    private bool IsInMinionBuffAura(EntityUid uid)
    {
        var pos = _transform.GetMapCoordinates(uid);
        var query = EntityQueryEnumerator<BossTideAltarComponent, TransformComponent>();
        while (query.MoveNext(out var altarUid, out var altar, out var xform))
        {
            if (altar.MinionBuffRadius <= 0f || Terminating(altarUid))
                continue;

            var altarPos = _transform.GetMapCoordinates(altarUid, xform);
            if (altarPos.MapId == pos.MapId && (altarPos.Position - pos.Position).Length() <= altar.MinionBuffRadius)
                return true;
        }

        return false;
    }

    private void OnMinionDamageModify(Entity<TideMinionComponent> ent, ref DamageModifyEvent args)
    {
        if (args.Damage.AnyPositive() && IsInMinionBuffAura(ent.Owner))
            args.Damage *= 0.7f;
    }

    private void OnMeleeHit(MeleeHitEvent args)
    {
        if (args.IsHit && HasComp<TideMinionComponent>(args.User) && IsInMinionBuffAura(args.User))
            args.BonusDamage += args.BaseDamage * 0.25f;
    }

    private bool IsTideMember(EntityUid uid)
    {
        if (HasComp<BossMaskOwnerComponent>(uid) || HasComp<TideMinionComponent>(uid))
            return true;

        var protoId = MetaData(uid).EntityPrototype?.ID;
        return protoId != null && protoId.StartsWith("MobGreytider");
    }

    private void OnBossDamageModify(Entity<BossMaskOwnerComponent> ent, ref DamageModifyEvent args)
    {
        if (!args.Damage.AnyPositive())
            return;

        var count = 0;
        var mult = 1f;
        EntityUid? redirectAltar = null;
        var redirectRatio = 0f;

        var query = EntityQueryEnumerator<BossTideAltarComponent>();
        while (query.MoveNext(out var altarUid, out var altar))
        {
            if (Terminating(altarUid))
                continue;

            count++;
            mult *= altar.DamageMultiplier;

            if (altar.BossDamageRedirectRatio > redirectRatio)
            {
                redirectRatio = altar.BossDamageRedirectRatio;
                redirectAltar = altarUid;
            }
        }

        if (count == 0)
            return;

        args.Damage *= Math.Max(0.1f, mult);

        if (redirectAltar != null && redirectRatio > 0f)
        {
            var redirected = args.Damage * redirectRatio;
            args.Damage *= (1f - redirectRatio);
            _damageable.TryChangeDamage(redirectAltar.Value, redirected, ignoreResistances: true);
        }

        if (_timing.CurTime >= _nextPopupTime)
        {
            _nextPopupTime = _timing.CurTime + TimeSpan.FromSeconds(2.0);
            _popup.PopupEntity($"Щит алтарей ({count} шт.): урон снижен!", ent.Owner, PopupType.SmallCaution);
        }
    }

    private void OnAltarDestroyed(Entity<BossTideAltarComponent> ent, ref ComponentShutdown args)
    {
        if (Terminating(ent.Owner))
            return;

        _audio.PlayPvs(BreakSound, ent.Owner);

        var remaining = 0;
        var query = EntityQueryEnumerator<BossTideAltarComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (uid != ent.Owner && !Terminating(uid))
                remaining++;
        }

        var bossQuery = EntityQueryEnumerator<BossMaskOwnerComponent>();
        while (bossQuery.MoveNext(out var boss, out _))
        {
            var msg = remaining > 0
                ? $"Алтарь разрушен! Осталось алтарей: {remaining}!"
                : "Последний алтарь пал! Щит полностью снят!";

            _popup.PopupEntity(msg, boss, PopupType.LargeCaution);
            _stun.TryKnockdown(boss, TimeSpan.FromSeconds(1.8), refresh: true);
        }
    }
}
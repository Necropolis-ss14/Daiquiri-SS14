using System.Numerics;
using Content.Server.Sprite;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Camera;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Mindshield.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Rotation;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class BossFleshColossusSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private ScaleVisualsSystem _scale = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private StandingStateSystem _standing = default!;

    private const float CameraKickRadius = 6f;
    private const float CameraKickStrength = 0.5f;
    private const float PunchPitch = 0.6f;

    private bool _leftPunch;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossFleshColossusActionEvent>(OnActivate);
        SubscribeLocalEvent<BossFleshColossusComponent, GetMeleeDamageEvent>(OnGetMeleeDamage);
        SubscribeLocalEvent<BossFleshColossusComponent, MeleeAttackEvent>(OnMeleeAttack);
        SubscribeLocalEvent<BossFleshColossusComponent, MobStateChangedEvent>(OnBossStateChanged);
        SubscribeLocalEvent<MeleeWeaponComponent, MeleeHitEvent>(OnWeaponHit);
    }

    private void OnActivate(Entity<BossMaskOwnerComponent> ent, ref BossFleshColossusActionEvent args)
    {
        if (args.Handled)
            return;

        var boss = ent.Owner;
        var comp = EnsureComp<BossFleshColossusComponent>(boss);

        if (comp.Active)
            return;

        var bossMap = _transform.GetMapCoordinates(boss);

        var corpses = new List<EntityUid>();
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(bossMap, comp.Radius, mobs, LookupFlags.Uncontained);

        foreach (var (corpse, _) in mobs)
        {
            if (corpses.Count >= comp.MaxParts)
                break;

            if (corpse == boss)
                continue;

            if (!_mobState.IsDead(corpse))
                continue;

            if (!HasComp<HumanoidAppearanceComponent>(corpse))
                continue;

            if (HasComp<MindShieldComponent>(corpse) || HasComp<BossMaskOwnerComponent>(corpse))
                continue;

            if (HasComp<BossFleshColossusPartComponent>(corpse) || HasComp<BossCorpsePuppetComponent>(corpse))
                continue;

            corpses.Add(corpse);
        }

        if (corpses.Count == 0)
            return;

        comp.Active = true;
        comp.Pulling = true;
        comp.ExpireTime = _timing.CurTime + TimeSpan.FromSeconds(comp.Duration);
        comp.Parts.Clear();

        for (var i = 0; i < corpses.Count; i++)
            AttachCorpse(boss, comp, corpses[i], i);

        comp.OriginalScale = _scale.GetSpriteScale(boss);
        _scale.SetSpriteScale(boss, new Vector2(comp.BossScale, comp.BossScale));

        Dirty(boss, comp);
        args.Handled = true;
    }

    private void AttachCorpse(EntityUid boss, BossFleshColossusComponent comp, EntityUid corpse, int slot)
    {
        var slotIndex = slot % BossColossusLayout.SlotCount;

        var part = EnsureComp<BossFleshColossusPartComponent>(corpse);
        part.Boss = GetNetEntity(boss);
        part.Slot = slotIndex;
        part.Attached = false;
        part.HasLastLocal = false;

        if (TryComp<PullableComponent>(corpse, out var pullable))
            _pulling.TryStopPull(corpse, pullable);

        if (TryComp<PhysicsComponent>(corpse, out var physics))
        {
            part.TouchedPhysics = true;
            part.OriginalBodyType = physics.BodyType;
            part.OriginalCanCollide = physics.CanCollide;

            _physics.SetCanCollide(corpse, false);
            _physics.SetBodyType(corpse, BodyType.Dynamic, body: physics);
        }

        part.WasKnockedDown = RemComp<KnockedDownComponent>(corpse);
        _standing.Stand(corpse, force: true);

        if (TryComp<AppearanceComponent>(corpse, out var appearance))
        {
            part.RestoreHorizontal = !_appearance.TryGetData(corpse, RotationVisuals.RotationState, out RotationState state, appearance)
                                     || state == RotationState.Horizontal;
            _appearance.SetData(corpse, RotationVisuals.RotationState, RotationState.Vertical, appearance);
        }
        else
        {
            part.RestoreHorizontal = false;
        }

        _transform.SetParent(corpse, boss);

        var corpseXform = Transform(corpse);
        part.PullStart = corpseXform.LocalPosition;
        part.PullStartRotation = corpseXform.LocalRotation;
        part.PullStartTime = _timing.CurTime;

        comp.Parts.Add(corpse);
        Dirty(corpse, part);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BossFleshColossusComponent>();
        while (query.MoveNext(out var boss, out var comp))
        {
            if (!comp.Active)
                continue;

            if (_mobState.IsDead(boss) || curTime >= comp.ExpireTime)
            {
                EndForm(boss, comp);
                continue;
            }

            Dirty(boss, comp);
            if (comp.Pulling)
                UpdatePulling(boss, comp, curTime);
        }
    }

    private void UpdatePulling(EntityUid boss, BossFleshColossusComponent comp, TimeSpan curTime)
    {
        var allAttached = true;

        for (var i = comp.Parts.Count - 1; i >= 0; i--)
        {
            var corpse = comp.Parts[i];
            if (!Exists(corpse) || TerminatingOrDeleted(corpse) ||
                !TryComp<BossFleshColossusPartComponent>(corpse, out var part))
            {
                comp.Parts.RemoveAt(i);
                continue;
            }

            if (part.Attached)
                continue;

            allAttached = false;
            var corpseXform = Transform(corpse);

            var t = comp.PullDuration <= 0f
                ? 1f
                : (float)((curTime - part.PullStartTime).TotalSeconds / comp.PullDuration);
            t = Math.Clamp(t, 0f, 1f);

            var currentLocal = Vector2.Lerp(part.PullStart, Vector2.Zero, t);
            _transform.SetLocalPositionRotation(corpse, currentLocal, Angle.Zero, corpseXform);

            if (t >= 1f)
            {
                _transform.SetLocalPositionRotation(corpse, Vector2.Zero, Angle.Zero, corpseXform);
                part.Attached = true;
                Dirty(corpse, part);
            }
        }

        if (allAttached)
            comp.Pulling = false;
    }

    private void EndForm(EntityUid boss, BossFleshColossusComponent comp)
    {
        comp.Active = false;
        comp.Pulling = false;

        foreach (var corpse in comp.Parts)
        {
            if (!Exists(corpse) || TerminatingOrDeleted(corpse))
                continue;

            TryComp<BossFleshColossusPartComponent>(corpse, out var part);

            if (part != null && part.TouchedPhysics && TryComp<PhysicsComponent>(corpse, out var physics))
            {
                var bodyType = part.OriginalBodyType;
                if (bodyType != BodyType.KinematicController && HasComp<InputMoverComponent>(corpse))
                    bodyType = BodyType.KinematicController;

                _physics.SetBodyType(corpse, bodyType, body: physics);
                _physics.SetCanCollide(corpse, part.OriginalCanCollide);
            }

            if (part != null && TryComp<AppearanceComponent>(corpse, out var appearance))
            {
                var state = part.RestoreHorizontal ? RotationState.Horizontal : RotationState.Vertical;
                _appearance.SetData(corpse, RotationVisuals.RotationState, state, appearance);
            }

            _standing.Down(corpse, playSound: false, force: true);
            EnsureComp<KnockedDownComponent>(corpse);

            RemComp<BossFleshColossusPartComponent>(corpse);

            _transform.AttachToGridOrMap(corpse);

            var dir = _random.NextVector2(1f) * 2f;
            _throwing.TryThrow(corpse, dir, comp.ScatterSpeed, boss);
        }

        comp.Parts.Clear();

        if (Exists(boss))
        {
            _scale.SetSpriteScale(boss, comp.OriginalScale);
            Dirty(boss, comp);
        }
    }

    private void OnGetMeleeDamage(Entity<BossFleshColossusComponent> ent, ref GetMeleeDamageEvent args)
    {
        if (!ent.Comp.Active)
            return;

        AddDamage(args.Damage, "Blunt", ent.Comp.BonusBlunt);
        AddDamage(args.Damage, "Structural", ent.Comp.BonusStructural);
    }

    private static void AddDamage(DamageSpecifier damage, ProtoId<DamageTypePrototype> type, float amount)
    {
        damage.DamageDict.TryGetValue(type, out var existing);
        damage.DamageDict[type] = existing + FixedPoint2.New(amount);
    }

    private void OnMeleeAttack(Entity<BossFleshColossusComponent> ent, ref MeleeAttackEvent args)
    {
        if (!ent.Comp.Active)
            return;

        var boss = ent.Owner;

        _leftPunch = !_leftPunch;
        var arm = _leftPunch ? 0 : 1;

        RaiseNetworkEvent(new BossColossusPunchEvent(GetNetEntity(boss), arm));

        _audio.PlayPvs(new SoundPathSpecifier("/Audio/Weapons/punch1.ogg"), boss,
            AudioParams.Default.WithPitchScale(PunchPitch));

        KickCameraNearby(boss);
    }

    private void KickCameraNearby(EntityUid boss)
    {
        var bossMap = _transform.GetMapCoordinates(boss);
        var players = new HashSet<Entity<ActorComponent>>();
        _lookup.GetEntitiesInRange(bossMap, CameraKickRadius, players, LookupFlags.Uncontained);

        foreach (var (player, _) in players)
            _recoil.KickCamera(player, new Vector2(0f, CameraKickStrength));
    }

    private void OnWeaponHit(Entity<MeleeWeaponComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.HitEntities.Count == 0)
            return;

        if (!TryComp<BossFleshColossusComponent>(args.User, out var comp) || !comp.Active)
            return;

        var boss = args.User;
        var bossMap = _transform.GetMapCoordinates(boss);

        foreach (var hit in args.HitEntities)
        {
            if (hit == boss || !Exists(hit))
                continue;

            var hitMap = _transform.GetMapCoordinates(hit);
            var dir = hitMap.Position - bossMap.Position;
            if (dir.LengthSquared() < 0.0001f)
                dir = _random.NextVector2(1f);

            _throwing.TryThrow(hit, dir, comp.HitPushbackSpeed, boss);
        }
    }

    private void OnBossStateChanged(EntityUid uid, BossFleshColossusComponent comp, MobStateChangedEvent args)
    {
        if (!comp.Active)
            return;

        if (args.NewMobState == MobState.Dead)
            EndForm(uid, comp);
    }
}



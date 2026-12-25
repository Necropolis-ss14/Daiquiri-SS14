using System.Numerics;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Camera;
using Content.Shared.Chat;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class BossCommandSuicideSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedSuicideSystem _sharedSuicide = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    private static readonly TimeSpan CommandDelay = TimeSpan.FromSeconds(2.5);
    private static readonly ProtoId<DamageTypePrototype>[] BareHandedDamageTypes = { "Blunt", "Bloodloss" };

    private sealed class ActiveCommandVisual
    {
        public TimeSpan EndTime;
        public TimeSpan NextDripTime;
        public bool CreatedLight;
        public EntityUid? MarkEffect;
    }

    private readonly Dictionary<EntityUid, ActiveCommandVisual> _activeVisuals = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossCommandSuicideActionEvent>(OnCommand);
        SubscribeLocalEvent<BossCommandSuicideDoAfterEvent>(OnCommandDoAfter);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_activeVisuals.Count == 0)
            return;

        var curTime = _timing.CurTime;
        var finished = new List<EntityUid>();

        foreach (var (victim, vis) in _activeVisuals)
        {
            if (!Exists(victim) || TerminatingOrDeleted(victim) || _mobState.IsDead(victim) || curTime >= vis.EndTime)
            {
                finished.Add(victim);
                continue;
            }

            if (curTime >= vis.NextDripTime)
            {
                vis.NextDripTime = curTime + TimeSpan.FromSeconds(0.55);
                var coords = _transform.GetMapCoordinates(victim);
                Spawn("PuddleBloodSmall", coords);
                _recoil.KickCamera(victim, _random.NextVector2(0.35f));
            }
        }

        foreach (var v in finished)
        {
            if (_activeVisuals.TryGetValue(v, out var vis))
            {
                if (vis.CreatedLight && Exists(v))
                    RemComp<PointLightComponent>(v);
                if (vis.MarkEffect is { } mk && Exists(mk))
                    QueueDel(mk);
            }
            _activeVisuals.Remove(v);
        }
    }
    private void OnCommand(Entity<BossMaskOwnerComponent> ent, ref BossCommandSuicideActionEvent args)
    {
        if (args.Handled)
            return;

        var boss = ent.Owner;
        var victim = args.Target;

        if (victim == boss
            || !TryComp<MobStateComponent>(victim, out var mobState)
            || _mobState.IsDead(victim, mobState))
        {
            return;
        }

        if (HasComp<BossMaskOwnerComponent>(victim)
            || _faction.IsEntityFriendly((boss, null), (victim, null)))
        {
            _popup.PopupEntity("Босс не станет приказывать своим.", boss, boss, PopupType.SmallCaution);
            return;
        }

        var weapon = FindWeapon(victim);
        var hasWeapon = weapon != null;

        _popup.PopupEntity("Приказ! Ты умрёшь за меня.", victim, victim, PopupType.LargeCaution);
        _popup.PopupEntity($"Босс приказывает {Name(victim)} покончить с собой!", boss, PopupType.Medium);

        _stun.TryKnockdown(victim, CommandDelay + TimeSpan.FromSeconds(0.5), drop: false);

        var hadLight = HasComp<PointLightComponent>(victim);
        var light = _light.EnsureLight(victim);
        _light.SetRadius(victim, 2.6f, light);
        _light.SetEnergy(victim, 2.2f, light);
        _light.SetColor(victim, Color.FromHex("#DC2626"), light);

        var markUid = Spawn("EffectBossCommandMark", Transform(victim).Coordinates);
        _transform.SetParent(markUid, victim);

        _activeVisuals[victim] = new ActiveCommandVisual
        {
            EndTime = _timing.CurTime + CommandDelay,
            NextDripTime = _timing.CurTime + TimeSpan.FromSeconds(0.45),
            CreatedLight = !hadLight,
            MarkEffect = markUid
        };

        EnsureComp<DoAfterComponent>(victim);

        var doAfter = new DoAfterArgs(EntityManager, victim, CommandDelay, new BossCommandSuicideDoAfterEvent(),
            eventTarget: victim, target: victim, used: weapon)
        {
            Broadcast = true,
            Hidden = true,
            BreakOnMove = false,
            BreakOnDamage = true,
            NeedHand = hasWeapon,
            BreakOnHandChange = false,
            BreakOnDropItem = false,
            RequireCanInteract = false,
        };

        args.Handled = true;
        _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnCommandDoAfter(BossCommandSuicideDoAfterEvent args)
    {
        var victim = args.User;

        if (_activeVisuals.TryGetValue(victim, out var vis))
        {
            if (vis.CreatedLight && Exists(victim))
                RemComp<PointLightComponent>(victim);
            if (vis.MarkEffect is { } mk && Exists(mk))
                QueueDel(mk);
            _activeVisuals.Remove(victim);
        }

        if (args.Handled || args.Cancelled)
            return;

        if (!TryComp<MobStateComponent>(victim, out var mobState) || _mobState.IsDead(victim, mobState))
            return;

        if (!TryComp<DamageableComponent>(victim, out var damageable))
            return;

        args.Handled = true;
        PlayExecutionVisuals(victim, args.Used is { } w && HasComp<GunComponent>(w));

        if (args.Used is { } weapon)
        {
            if (TryComp<GunComponent>(weapon, out var gun))
            {
                if (gun.SoundGunshot != null)
                    _audio.PlayPvs(gun.SoundGunshot, victim);

                _sharedSuicide.ApplyLethalDamage((victim, damageable), new ProtoId<DamageTypePrototype>("Piercing"));
                return;
            }

            if (TryComp<MeleeWeaponComponent>(weapon, out var melee))
            {
                _sharedSuicide.ApplyLethalDamage((victim, damageable), melee.Damage);
                return;
            }
        }

        var fallback = _random.Pick(BareHandedDamageTypes);
        _sharedSuicide.ApplyLethalDamage((victim, damageable), fallback);
    }

    private void PlayExecutionVisuals(EntityUid victim, bool isGunshot)
    {
        var pos = _transform.GetMapCoordinates(victim);
        Spawn("PuddleBlood", pos);

        for (var i = 0; i < 4; i++)
        {
            var offset = _random.NextVector2(0.85f);
            Spawn("PuddleBloodSmall", pos.Offset(offset));
        }

        if (isGunshot)
            Spawn("EffectSparks", pos);

        var players = new HashSet<Entity<ActorComponent>>();
        _lookup.GetEntitiesInRange(pos, 5f, players, LookupFlags.Uncontained);
        foreach (var (player, _) in players)
            _recoil.KickCamera(player, new Vector2(0f, isGunshot ? 0.65f : 0.4f));
    }

    private EntityUid? FindWeapon(EntityUid victim)
    {
        if (_hands.TryGetActiveItem(victim, out var active) && IsWeapon(active.Value))
            return active;

        foreach (var held in _hands.EnumerateHeld(victim))
        {
            if (IsWeapon(held))
                return held;
        }

        return null;
    }

    private bool IsWeapon(EntityUid uid)
    {
        return HasComp<GunComponent>(uid) || HasComp<MeleeWeaponComponent>(uid);
    }
}
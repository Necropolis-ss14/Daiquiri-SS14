using System.Numerics;
using Content.Server.Body.Components;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared._Daiquiri.TideGolem;
using Content.Shared.Armor;
using Content.Shared.Clothing.Components;
using Content.Shared.Construction.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Item;
using Content.Shared.Materials;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Storage.Components;
using Content.Shared.Tag;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared._Starlight.Temperature.Components;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Server.GameObjects;
using Robust.Shared.Maths;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.TideGolem;

/// <summary>
/// Логика «Мусорного Голема Тайда»: притягивание свободного хлама (с анимацией), всасывание,
/// сборка тела из приваренного (торс, голова, руки, ноги), перенимание свойств материалов,
/// залп из приваренного огнестрела, осыпание кусков под уроном и разброс мусора при смерти.
/// </summary>
public sealed partial class TideScrapGolemSystem : EntitySystem
{
    public const string ScrapContainerId = "scrap_container";

    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MobThresholdSystem _thresholds = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private GunSystem _gun = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private ItemSlotsSystem _itemSlots = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    // порядок предпочтения частей (для тай-брейка) и их вместимость
    private static readonly GolemBodyPart[] PartFillOrder =
    {
        GolemBodyPart.Torso,
        GolemBodyPart.Shoulders,
        GolemBodyPart.Head,
        GolemBodyPart.LeftArm,
        GolemBodyPart.RightArm,
        GolemBodyPart.LeftLeg,
        GolemBodyPart.RightLeg,
    };

    private static readonly Dictionary<GolemBodyPart, int> PartCapacity = new()
    {
        [GolemBodyPart.Torso] = 75,
        [GolemBodyPart.Shoulders] = 24,
        [GolemBodyPart.Head] = 18,
        [GolemBodyPart.LeftArm] = 18,
        [GolemBodyPart.RightArm] = 18,
        [GolemBodyPart.LeftLeg] = 18,
        [GolemBodyPart.RightLeg] = 18,
    };

    private static readonly ProtoId<DamageTypePrototype> HeatDamage = new("Heat");
    private static readonly ProtoId<DamageTypePrototype> ColdDamage = new("Cold");

    private static readonly ProtoId<TagPrototype> WallTag = new("Wall");
    private static readonly ProtoId<TagPrototype> TableTag = new("Table");

    // какие сопротивления даёт материал (коэффициент урона, < 1 = пропускает меньше)
    private static readonly Dictionary<string, Dictionary<string, float>> MaterialResistance = new()
    {
        ["Steel"] = new() { ["Blunt"] = 0.97f, ["Slash"] = 0.99f, ["Piercing"] = 0.97f },
        ["Plasteel"] = new() { ["Blunt"] = 0.96f, ["Slash"] = 0.96f, ["Piercing"] = 0.95f, ["Heat"] = 0.98f },
        ["Brass"] = new() { ["Blunt"] = 0.98f, ["Piercing"] = 0.98f },
        ["Gold"] = new() { ["Radiation"] = 0.95f, ["Heat"] = 0.98f },
        ["Silver"] = new() { ["Heat"] = 0.98f, ["Radiation"] = 0.97f },
        ["Uranium"] = new() { ["Radiation"] = 0.90f, ["Caustic"] = 0.98f },
        ["Glass"] = new() { ["Slash"] = 0.98f },
        ["ReinforcedGlass"] = new() { ["Slash"] = 0.98f, ["Blunt"] = 0.99f },
        ["PlasmaGlass"] = new() { ["Slash"] = 0.97f, ["Heat"] = 0.98f },
        ["BrassGlass"] = new() { ["Slash"] = 0.98f },
        ["UraniumGlass"] = new() { ["Radiation"] = 0.95f, ["Slash"] = 0.98f },
        ["Diamond"] = new() { ["Blunt"] = 0.95f, ["Slash"] = 0.95f, ["Piercing"] = 0.95f },
        ["Wood"] = new() { ["Heat"] = 0.97f, ["Cold"] = 0.98f },
        ["Cloth"] = new() { ["Slash"] = 0.98f },
        ["Durathread"] = new() { ["Slash"] = 0.96f },
        ["Cotton"] = new() { ["Slash"] = 0.98f },
        ["WebSilk"] = new() { ["Slash"] = 0.98f },
        ["Cardboard"] = new() { ["Slash"] = 0.99f },
        ["Paper"] = new() { ["Slash"] = 0.99f },
        ["Plastic"] = new() { ["Caustic"] = 0.98f },
        ["Plasma"] = new() { ["Heat"] = 0.97f, ["Radiation"] = 0.98f },
        ["Coal"] = new() { ["Heat"] = 0.98f },
        ["Bones"] = new() { ["Blunt"] = 0.98f },
        ["Biomass"] = new() { ["Caustic"] = 0.98f },
    };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TideScrapGolemComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<TideScrapGolemComponent, GetMeleeDamageEvent>(OnMeleeDamage);
        SubscribeLocalEvent<TideScrapGolemComponent, DamageModifyEvent>(OnDamageModify);
        SubscribeLocalEvent<TideScrapGolemComponent, DamageChangedEvent>(OnDamageChanged);
        SubscribeLocalEvent<TideScrapGolemComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<TideScrapGolemComponent, TideScrapGolemSelectWeaponsActionEvent>(OnSelectWeaponsAction);

        Subs.BuiEvents<TideScrapGolemComponent>(TideScrapGolemWeaponSelectUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnWeaponUiOpened);
            subs.Event<TideScrapGolemSelectWeaponsMessage>(OnWeaponsSelected);
        });
    }

    private void OnSelectWeaponsAction(Entity<TideScrapGolemComponent> ent, ref TideScrapGolemSelectWeaponsActionEvent args)
    {
        if (args.Handled)
            return;

        if (_ui.TryOpenUi(ent.Owner, TideScrapGolemWeaponSelectUiKey.Key, args.Performer))
            args.Handled = true;
    }

    private void OnWeaponUiOpened(EntityUid uid, TideScrapGolemComponent comp, BoundUIOpenedEvent args)
    {
        UpdateWeaponUi(uid, comp);
    }

    private void OnWeaponsSelected(EntityUid uid, TideScrapGolemComponent comp, TideScrapGolemSelectWeaponsMessage args)
    {
        var guns = GetAbsorbedGuns(uid);
        var available = new HashSet<NetEntity>();
        foreach (var gun in guns)
            available.Add(GetNetEntity(gun));

        var limit = comp.GetMaxSimultaneousGuns();
        comp.SelectedGuns.Clear();
        foreach (var gun in args.Selected)
        {
            if (comp.SelectedGuns.Count >= limit)
                break;

            if (available.Contains(gun))
                comp.SelectedGuns.Add(gun);
        }

        Dirty(uid, comp);
        UpdateWeaponUi(uid, comp);
    }

    private void UpdateWeaponUi(EntityUid uid, TideScrapGolemComponent comp)
    {
        if (!_ui.IsUiOpen(uid, TideScrapGolemWeaponSelectUiKey.Key))
            return;

        var state = new TideScrapGolemWeaponSelectState
        {
            MaxGuns = comp.GetMaxSimultaneousGuns(),
        };

        foreach (var gun in GetAbsorbedGuns(uid))
        {
            var net = GetNetEntity(gun);
            state.Guns.Add(new TideScrapGolemWeaponData
            {
                Gun = net,
                Name = MetaData(gun).EntityName,
                Selected = comp.SelectedGuns.Contains(net),
            });
        }

        _ui.SetUiState(uid, TideScrapGolemWeaponSelectUiKey.Key, state);
    }

    private void OnInit(Entity<TideScrapGolemComponent> ent, ref ComponentInit args)
    {
        EnsureComp<ContainerManagerComponent>(ent.Owner);
        _container.EnsureContainer<Container>(ent.Owner, ScrapContainerId);

        // голем — гора мёртвого металлолома: дышать ему незачем, кислород не нужен.
        // Убираем наследованный от базовой моб-оболочки Respirator вместе с удушьем.
        RemCompDeferred<RespiratorComponent>(ent.Owner);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;

        // 0) снимаем истёкшие метки «не затягивать обратно»
        var coolQuery = EntityQueryEnumerator<TideScrapCooldownComponent>();
        while (coolQuery.MoveNext(out var coolUid, out var cool))
        {
            if (curTime >= cool.Until)
                RemCompDeferred<TideScrapCooldownComponent>(coolUid);
        }

        // 1) двигаем уже притягиваемый хлам (анимация полёта к голему)
        var pullQuery = EntityQueryEnumerator<TideScrapPullComponent, PhysicsComponent, TransformComponent>();
        while (pullQuery.MoveNext(out var item, out var pull, out var physics, out var xform))
        {
            if (!TryComp<TideScrapGolemComponent>(pull.Golem, out var golemComp) || _mobState.IsDead(pull.Golem))
            {
                EndPull(item, physics);
                continue;
            }

            var golemMap = _transform.GetMapCoordinates(pull.Golem);
            var itemMap = _transform.GetMapCoordinates(item, xform);
            if (itemMap.MapId != golemMap.MapId)
            {
                EndPull(item, physics);
                continue;
            }

            var toGolem = golemMap.Position - itemMap.Position;
            if (toGolem.LengthSquared() <= 0.25f * 0.25f)
            {
                AbsorbItem(pull.Golem, golemComp, item, physics);
                continue;
            }

            _physics.SetBodyStatus(item, physics, BodyStatus.InAir);
            _physics.SetLinearVelocity(item, Vector2.Normalize(toGolem) * golemComp.PullSpeed, body: physics);
            _physics.SetAngularVelocity(item, 14f, body: physics);
        }

        // 1b) затягиваем структуры/существ (их двигаем по трансформу с анимацией вращения)
        UpdateDevours(frameTime);

        // 2) начинаем втягивать новый мусор по интервалу
        var query = EntityQueryEnumerator<TideScrapGolemComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out _))
        {
            if (_mobState.IsDead(uid))
                continue;

            if (comp.MaxScrap > 0 && comp.AbsorbedEntities.Count >= comp.MaxScrap)
                continue;

            if (curTime < comp.NextAbsorb)
                continue;

            if (!_container.TryGetContainer(uid, ScrapContainerId, out _))
                continue;

            // сперва хлам (с анимацией притягивания)
            var item = FindNearestScrap(uid, comp);
            if (item != null)
            {
                StartPull(uid, item.Value);
                comp.NextAbsorb = curTime + comp.AbsorbInterval;
                continue;
            }

            // на большой массе голем начинает пожирать структуры и живых мобов
            if (comp.AbsorbedEntities.Count < comp.MassAbsorbThreshold)
                continue;

            if (comp.AbsorbStructures)
            {
                var structure = FindNearestStructure(uid, comp);
                if (structure != null)
                {
                    StartDevour(uid, structure.Value);
                    comp.NextAbsorb = curTime + comp.AbsorbInterval;
                    continue;
                }
            }

            var mob = FindNearestMob(uid, comp);
            if (mob != null)
            {
                StartDevour(uid, mob.Value);
                comp.NextAbsorb = curTime + comp.AbsorbInterval;
            }
        }

        // 4) груда давит поглощённых живых мобов, пока те не замолчат
        var crushQuery = EntityQueryEnumerator<TideScrapGolemComponent>();
        while (crushQuery.MoveNext(out var golem, out var crushComp))
        {
            if (curTime < crushComp.NextCrush)
                continue;

            crushComp.NextCrush = curTime + crushComp.CrushInterval;

            if (!_container.TryGetContainer(golem, ScrapContainerId, out var crushContainer))
                continue;

            // копируем список: урон может дёрнуть события, меняющие контейнер
            var contained = new List<EntityUid>(crushContainer.ContainedEntities);
            foreach (var victim in contained)
            {
                if (!HasComp<MobStateComponent>(victim) || _mobState.IsDead(victim))
                    continue;

                var crushDmg = new DamageSpecifier();
                crushDmg.DamageDict["Blunt"] = FixedPoint2.New(crushComp.CrushDamage);
                _damageable.TryChangeDamage(victim, crushDmg, ignoreResistances: true, interruptsDoAfters: false);
            }
        }

        // 5) ремонт: пока голем ранен, он заваривает раны, тратя на это приваренный хлам
        var repairQuery = EntityQueryEnumerator<TideScrapGolemComponent>();
        while (repairQuery.MoveNext(out var repairUid, out var repairComp))
        {
            if (_mobState.IsDead(repairUid) || repairComp.AbsorbedEntities.Count == 0)
                continue;

            if (curTime < repairComp.NextRepair)
                continue;

            // на полном здоровье хлам копится, а не тратится на ремонт
            if (_damageable.GetTotalDamage(repairUid) <= FixedPoint2.Zero)
                continue;

            repairComp.NextRepair = curTime + repairComp.RepairInterval;
            RepairFromScrap(repairUid, repairComp);
        }

        // 3) стреляем приваренным огнестрелом
        var fireQuery = EntityQueryEnumerator<TideScrapGolemComponent>();
        while (fireQuery.MoveNext(out var uid, out var comp))
        {
            if (comp.AbsorbedEntities.Count == 0 || curTime < comp.NextFire || _mobState.IsDead(uid))
                continue;

            FireVolley(uid, comp);
            comp.NextFire = curTime + comp.FireInterval;
        }
    }

    // ремонт: раненый голем заваривает раны, тратя на это один кусок хлама. Порог смерти растёт
    // вместе с массой, поэтому сперва лечим на величину не меньшую, чем просядет порог, — иначе
    // потеря куска могла бы добить голема.
    private void RepairFromScrap(EntityUid golem, TideScrapGolemComponent comp)
    {
        var count = comp.AbsorbedEntities.Count;
        if (count == 0)
            return;

        var bonusBefore = MathF.Min(count * comp.BonusMaxHealthPerItem, comp.MaxBonusHealth);
        var bonusAfter = MathF.Min((count - 1) * comp.BonusMaxHealthPerItem, comp.MaxBonusHealth);
        var thresholdDrop = MathF.Max(0f, bonusBefore - bonusAfter);

        // лечим не меньше, чем просядет порог смерти, иначе ремонт мог бы убить голема
        var heal = MathF.Max(comp.RepairHealPerScrap, thresholdDrop);
        if (heal > 0f)
            _damageable.HealEvenly(golem, FixedPoint2.New(-heal));

        // тратим кусок: предпочитаем не-оружие, чтобы не расходовать стволы
        var index = -1;
        for (var i = 0; i < comp.AbsorbedEntities.Count; i++)
        {
            if (TryGetEntity(comp.AbsorbedEntities[i], out var candidate) && !HasComp<GunComponent>(candidate.Value))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
            index = comp.AbsorbedEntities.Count - 1;

        var net = comp.AbsorbedEntities[index];
        comp.AbsorbedEntities.RemoveAt(index);
        if (index < comp.BodyParts.Count)
            comp.BodyParts.RemoveAt(index);

        if (TryGetEntity(net, out var itemUid) && Exists(itemUid.Value))
        {
            var item = itemUid.Value;
            if (_container.TryGetContainer(golem, ScrapContainerId, out var container) && container.Contains(item))
                _container.Remove(item, container, force: true);

            // вплавлено в ремонт — уходит безвозвратно
            QueueDel(item);
        }

        RecalculateBonuses(golem, comp);
    }

    private EntityUid? FindNearestScrap(EntityUid golem, TideScrapGolemComponent comp)
    {
        var origin = _transform.GetMapCoordinates(golem);
        var items = new HashSet<Entity<ItemComponent>>();
        _lookup.GetEntitiesInRange(origin, comp.AbsorbRange, items, LookupFlags.Uncontained);

        EntityUid? nearest = null;
        var nearestDist = float.MaxValue;

        foreach (var (item, _) in items)
        {
            if (item == golem)
                continue;

            if (_container.IsEntityInContainer(item))
                continue;

            if (HasComp<TideScrapPullComponent>(item) || HasComp<TideScrapCooldownComponent>(item) || HasComp<TideScrapDevourComponent>(item))
                continue;

            if (!TryComp<PhysicsComponent>(item, out var physics) || physics.BodyType != BodyType.Dynamic)
                continue;

            var pos = _transform.GetMapCoordinates(item);
            if (pos.MapId != origin.MapId)
                continue;

            var dist = (pos.Position - origin.Position).LengthSquared();
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = item;
            }
        }

        return nearest;
    }

    // структуры/мебель (столы, шкафы, консоли, машины) — можно есть только с большой массы
    private EntityUid? FindNearestStructure(EntityUid golem, TideScrapGolemComponent comp)
    {
        var origin = _transform.GetMapCoordinates(golem);
        var ents = new HashSet<EntityUid>();
        _lookup.GetEntitiesInRange(origin.MapId, origin.Position, comp.AbsorbRange, ents, LookupFlags.Uncontained);

        EntityUid? nearest = null;
        var nearestDist = float.MaxValue;

        foreach (var uid in ents)
        {
            if (uid == golem || !IsAbsorbableStructure(uid))
                continue;

            if (_container.IsEntityInContainer(uid))
                continue;

            if (HasComp<TideScrapPullComponent>(uid) || HasComp<TideScrapCooldownComponent>(uid) || HasComp<TideScrapDevourComponent>(uid))
                continue;

            var pos = _transform.GetMapCoordinates(uid);
            if (pos.MapId != origin.MapId)
                continue;

            var dist = (pos.Position - origin.Position).LengthSquared();
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = uid;
            }
        }

        return nearest;
    }

    // что голем готов сожрать как «структуру»: якорная мебель/машины, шкафы, столы; но не стены и не мобы
    private bool IsAbsorbableStructure(EntityUid uid)
    {
        if (HasComp<MobStateComponent>(uid) || HasComp<TideScrapGolemComponent>(uid))
            return false;

        if (HasComp<TideScrapEnvelopComponent>(uid))
            return false;

        // стены не едим: они держат дыры в корпусе
        if (_tag.HasTag(uid, WallTag))
            return false;

        return HasComp<AnchorableComponent>(uid)
            || HasComp<EntityStorageComponent>(uid)
            || _tag.HasTag(uid, TableTag);
    }

    // мобы — тоже еда, но только мёртвые или критованные, и только на большой массе
    private EntityUid? FindNearestMob(EntityUid golem, TideScrapGolemComponent comp)
    {
        var origin = _transform.GetMapCoordinates(golem);
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(origin, comp.AbsorbRange, mobs, LookupFlags.Uncontained);

        EntityUid? nearest = null;
        var nearestDist = float.MaxValue;

        foreach (var (mob, _) in mobs)
        {
            if (mob == golem)
                continue;

            // едим только мёртвых и критованных — здоровых голем не трогает
            if (!_mobState.IsDead(mob) && !_mobState.IsCritical(mob))
                continue;

            if (HasComp<TideScrapGolemComponent>(mob) || HasComp<TideScrapEnvelopComponent>(mob))
                continue;

            if (HasComp<TideScrapPullComponent>(mob) || HasComp<TideScrapCooldownComponent>(mob) || HasComp<TideScrapDevourComponent>(mob))
                continue;

            if (_container.IsEntityInContainer(mob))
                continue;

            var pos = _transform.GetMapCoordinates(mob);
            if (pos.MapId != origin.MapId)
                continue;

            var dist = (pos.Position - origin.Position).LengthSquared();
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = mob;
            }
        }

        return nearest;
    }

    private void StartPull(EntityUid golem, EntityUid item)
    {
        var pull = EnsureComp<TideScrapPullComponent>(item);
        pull.Golem = golem;

        if (TryComp<PhysicsComponent>(item, out var physics))
        {
            // притягиваемый предмет не должен втыкаться в стены/мобов по дороге
            _physics.SetCanCollide(item, false);
            _physics.SetBodyStatus(item, physics, BodyStatus.InAir);
            _physics.SetAwake(item, physics, true);
        }
    }

    private void EndPull(EntityUid item, PhysicsComponent physics)
    {
        RemCompDeferred<TideScrapPullComponent>(item);
        _physics.SetCanCollide(item, true);
        _physics.SetBodyStatus(item, physics, BodyStatus.OnGround);
    }

    private void AbsorbItem(EntityUid golem, TideScrapGolemComponent comp, EntityUid item, PhysicsComponent physics)
    {
        EndPull(item, physics);
        AbsorbEntity(golem, comp, item);
    }

    // вплавляем любой объект (хлам, структуру или моба) в груду голема
    private void AbsorbEntity(EntityUid golem, TideScrapGolemComponent comp, EntityUid ent)
    {
        if (!_container.TryGetContainer(golem, ScrapContainerId, out var container))
            return;

        if (!_container.Insert(ent, container, force: true))
            return;

        comp.AbsorbedEntities.Add(GetNetEntity(ent));
        comp.BodyParts.Add(NextBodyPart(comp));

        RecalculateBonuses(golem, comp);
    }

    // начинаем «пожирание» структуры/существа: снимаем якорь, гасим коллизию, готовим к затягиванию
    private void StartDevour(EntityUid golem, EntityUid ent)
    {
        var devour = EnsureComp<TideScrapDevourComponent>(ent);
        devour.Golem = golem;

        if (TryComp(ent, out TransformComponent? xform) && xform.Anchored)
            _transform.Unanchor(ent, xform);

        if (TryComp<PhysicsComponent>(ent, out var physics))
        {
            _physics.SetCanCollide(ent, false);
            _physics.SetBodyStatus(ent, physics, BodyStatus.InAir);
            _physics.SetAwake(ent, physics, true);
        }
    }

    // тянем пожираемые объекты к груде по трансформу (работает и для статичных структур),
    // с вращением; у самой груды они вплавляются в неё
    private void UpdateDevours(float frameTime)
    {
        var query = EntityQueryEnumerator<TideScrapDevourComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var devour, out var xform))
        {
            if (!TryComp<TideScrapGolemComponent>(devour.Golem, out var golemComp) || _mobState.IsDead(devour.Golem))
            {
                StopDevour(uid);
                continue;
            }

            var golemMap = _transform.GetMapCoordinates(devour.Golem);
            var entMap = _transform.GetMapCoordinates(uid, xform);
            if (entMap.MapId != golemMap.MapId)
            {
                StopDevour(uid);
                continue;
            }

            var toGolem = golemMap.Position - entMap.Position;
            var dist = toGolem.Length();
            if (dist <= 0.3f)
            {
                RemCompDeferred<TideScrapDevourComponent>(uid);
                AbsorbEntity(devour.Golem, golemComp, uid);
                continue;
            }

            var step = MathF.Max(0.25f, golemComp.PullSpeed) * frameTime;
            step = MathF.Min(step, dist);
            var newPos = entMap.Position + toGolem / dist * step;
            _transform.SetMapCoordinates(uid, new MapCoordinates(newPos, entMap.MapId));
            _transform.SetLocalRotationNoLerp(uid, xform.LocalRotation + Angle.FromDegrees(540f * frameTime), xform);
        }
    }

    private void StopDevour(EntityUid uid)
    {
        RemCompDeferred<TideScrapDevourComponent>(uid);

        if (TryComp<PhysicsComponent>(uid, out var physics))
        {
            _physics.SetCanCollide(uid, true);
            _physics.SetBodyStatus(uid, physics, BodyStatus.OnGround);
        }
    }

    // раскладываем хлам по частям пропорционально их вместимости: сначала по одному куску
    // на каждую часть, потом заполняем части вглубь — так фигура набирается равномерно
    public static GolemBodyPart NextBodyPart(TideScrapGolemComponent comp)
    {
        var used = new int[GolemBodyPartInfo.Count];
        foreach (var part in comp.BodyParts)
            used[(int) part]++;

        var best = GolemBodyPart.Torso;
        var bestRatio = float.MaxValue;

        foreach (var part in PartFillOrder)
        {
            var capacity = PartCapacity.GetValueOrDefault(part, int.MaxValue);
            var count = used[(int) part];
            if (count >= capacity)
                continue;

            var ratio = capacity <= 0 ? 1f : (float) count / capacity;
            if (ratio < bestRatio)
            {
                bestRatio = ratio;
                best = part;
            }
        }

        return bestRatio == float.MaxValue ? GolemBodyPart.Torso : best;
    }

    // пересчитываем порог смерти и сопротивления с нуля по текущему содержимому контейнера
    public void RecalculateBonuses(EntityUid golem, TideScrapGolemComponent comp)
    {
        EnsureBaseThreshold(golem, comp);

        if (comp.BaseThresholdCached)
        {
            var healthBonus = MathF.Min(comp.AbsorbedEntities.Count * comp.BonusMaxHealthPerItem, comp.MaxBonusHealth);
            _thresholds.SetMobStateThreshold(golem, comp.BaseDeadThreshold + healthBonus, MobState.Dead);
        }

        comp.Resistances.Clear();
        comp.FlatReductions.Clear();

        if (_container.TryGetContainer(golem, ScrapContainerId, out var container))
        {
            foreach (var item in container.ContainedEntities)
                AbsorbProperties(comp, item);
        }

        Dirty(golem, comp);
        UpdateWeaponUi(golem, comp);
    }

    private void EnsureBaseThreshold(EntityUid golem, TideScrapGolemComponent comp)
    {
        if (comp.BaseThresholdCached)
            return;

        if (_thresholds.TryGetThresholdForState(golem, MobState.Dead, out var dead))
        {
            comp.BaseDeadThreshold = dead.Value.Float();
            comp.BaseThresholdCached = true;
        }
    }

    private void AbsorbProperties(TideScrapGolemComponent comp, EntityUid item)
    {
        // 1) материалы предмета -> сопротивления
        if (TryComp<PhysicalCompositionComponent>(item, out var composition))
        {
            foreach (var material in composition.MaterialComposition.Keys)
            {
                if (!MaterialResistance.TryGetValue(material.Id, out var map))
                    continue;

                foreach (var (type, coeff) in map)
                    AddResistance(comp, new ProtoId<DamageTypePrototype>(type), coeff);
            }
        }

        // 2) броня предмета: коэффициенты и плоские снижения
        if (TryComp<ArmorComponent>(item, out var armor))
        {
            foreach (var (type, coeff) in armor.Modifiers.Coefficients)
            {
                if (coeff >= 1f)
                    continue;

                var absorbed = 1f - (1f - coeff) * comp.ArmorAbsorbFactor;
                AddResistance(comp, type, absorbed);
            }

            foreach (var (type, flat) in armor.Modifiers.FlatReductions)
            {
                if (flat <= 0f)
                    continue;

                comp.FlatReductions[type] = comp.FlatReductions.GetValueOrDefault(type) + flat * comp.ArmorAbsorbFactor;
            }
        }

        // 3) огнезащита -> сопротивление жару
        if (TryComp<FireProtectionComponent>(item, out var fire) && fire.Reduction > 0f)
            AddResistance(comp, HeatDamage, 1f - fire.Reduction * comp.ArmorAbsorbFactor);

        // 4) термозащита -> жар и холод
        if (TryComp<TemperatureProtectionComponent>(item, out var temp))
        {
            if (temp.HeatingCoefficient < 1f)
                AddResistance(comp, HeatDamage, 1f - (1f - temp.HeatingCoefficient) * comp.ArmorAbsorbFactor);

            if (temp.CoolingCoefficient < 1f)
                AddResistance(comp, ColdDamage, 1f - (1f - temp.CoolingCoefficient) * comp.ArmorAbsorbFactor);
        }
    }

    private void AddResistance(TideScrapGolemComponent comp, ProtoId<DamageTypePrototype> type, float coeff)
    {
        var current = comp.Resistances.GetValueOrDefault(type, 1f);
        comp.Resistances[type] = MathF.Max(current * coeff, comp.MinResistance);
    }

    // залп: голем бьёт по цели теми стволами, что игрок отметил в радиальном меню (до предела,
    // растущего с массой: 1/2/3). Если ничего не отмечено — берёт первые попавшиеся. Стрельба
    // настоящая: затвор закрывается, а при пустом стволе патрон синтезируется из груды.
    private void FireVolley(EntityUid golem, TideScrapGolemComponent comp)
    {
        var origin = _transform.GetMapCoordinates(golem);
        var target = FindTarget(golem, comp, origin);
        if (target == null)
            return;

        var guns = GetAbsorbedGuns(golem);
        if (guns.Count == 0)
            return; // стрелять не из чего — ничего не делаем

        var selected = GetSelectedGuns(comp, guns);
        if (selected.Count == 0)
            selected = PickDefaultGuns(comp, guns);

        var from = Transform(golem).Coordinates;
        var targetCoords = Transform(target.Value).Coordinates;

        foreach (var gunUid in selected)
        {
            // лёгкий разброс точки прицеливания, чтобы стволы не били в одну точку
            var spread = _random.NextVector2(MathF.Max(0f, comp.VolleySpread));
            var to = targetCoords.Offset(spread);

            FireGunWithSynthesizedAmmo(golem, comp, gunUid, from, to, target.Value);
        }
    }

    // стволы, приваренные в груду голема (по фактическому содержимому контейнера)
    private List<EntityUid> GetAbsorbedGuns(EntityUid golem)
    {
        var result = new List<EntityUid>();

        if (!_container.TryGetContainer(golem, ScrapContainerId, out var container))
            return result;

        foreach (var item in container.ContainedEntities)
        {
            if (HasComp<GunComponent>(item))
                result.Add(item);
        }

        return result;
    }

    // отмеченные игроком стволы, отфильтрованные по факту наличия и пределу одновременных
    private List<EntityUid> GetSelectedGuns(TideScrapGolemComponent comp, List<EntityUid> guns)
    {
        var max = comp.GetMaxSimultaneousGuns();
        var result = new List<EntityUid>();

        foreach (var gun in guns)
        {
            if (!comp.SelectedGuns.Contains(GetNetEntity(gun)))
                continue;

            result.Add(gun);
            if (result.Count >= max)
                break;
        }

        return result;
    }

    // ничего не отмечено — берём первые попавшиеся стволы (до предела одновременных)
    private List<EntityUid> PickDefaultGuns(TideScrapGolemComponent comp, List<EntityUid> guns)
    {
        _random.Shuffle(guns);
        var max = comp.GetMaxSimultaneousGuns();
        var count = Math.Min(guns.Count, max);
        return new List<EntityUid>(guns.GetRange(0, count));
    }

    // один настоящий выстрел: закрываем затвор, при пустом стволе синтезируем патрон из груды
    // и стреляем обычным путём — со звуком, вспышкой, снарядом и отдачей
    private bool FireGunWithSynthesizedAmmo(
        EntityUid golem,
        TideScrapGolemComponent comp,
        EntityUid gunUid,
        EntityCoordinates from,
        EntityCoordinates to,
        EntityUid target)
    {
        if (!TryComp<GunComponent>(gunUid, out var gunComp))
            return false;

        var gun = (gunUid, gunComp);

        // 1) затвор: закрываем, иначе штатный выстрел упрётся в «затвор не передёрнут»
        if (TryComp<ChamberMagazineAmmoProviderComponent>(gunUid, out var chamber) && chamber.BoltClosed == false)
            _gun.SetBoltClosed(gunUid, chamber, true, golem);

        // 2) в стволе есть патрон — стреляем штатным путём
        if (_gun.GetAmmoCount(gunUid) > 0 && _gun.AttemptShoot(golem, gun, to, target))
            return true;

        // 3) патрона нет — синтезируем его из груды и бьём полным выстрелом
        if (!comp.SynthesizeAmmo)
            return false;

        if (!TryGetSynthesizedAmmoProto(gunUid, comp, out var proto) || !_proto.HasIndex(proto))
            return false;

        var ammo = Spawn(proto.Id, from);
        if (!Exists(ammo))
            return false;

        _gun.Shoot(gun, ammo, from, to, out _, out var fired, golem);

        // патрон уже отстрелян — убираем гильзу, чтобы не засорять карту
        if (Exists(ammo))
            Del(ammo);

        return fired;
    }

    // какой патрон синтезировать: сперва собственный прототип ствола, затем — запасной из настроек
    private bool TryGetSynthesizedAmmoProto(EntityUid gun, TideScrapGolemComponent comp, out EntProtoId proto)
    {
        proto = default;

        if (TryComp<BallisticAmmoProviderComponent>(gun, out var ballistic) && ballistic.Proto is { } ballisticProto)
        {
            proto = ballisticProto;
            return true;
        }

        if (TryComp<RevolverAmmoProviderComponent>(gun, out var revolver) && revolver.FillPrototype is { } revolverProto)
        {
            proto = revolverProto;
            return true;
        }

        if (TryComp<BasicEntityAmmoProviderComponent>(gun, out var basic))
        {
            proto = basic.Proto;
            return true;
        }

        // магазинные стволы: берём патрон из вставленного магазина, иначе — запасной прототип
        if (TryComp<MagazineAmmoProviderComponent>(gun, out _))
        {
            if (TryGetMagazineAmmoProto(gun, out var magazineProto))
            {
                proto = magazineProto;
                return true;
            }

            proto = comp.SynthesizedAmmo;
            return true;
        }

        return false;
    }

    // прототип патрона из магазина, вставленного в ствол
    private bool TryGetMagazineAmmoProto(EntityUid gun, out EntProtoId proto)
    {
        proto = default;

        if (!_itemSlots.TryGetSlot(gun, Content.Shared.Weapons.Ranged.Systems.SharedGunSystem.MagazineSlot, out var slot) ||
            slot.Item is not { } magazine)
        {
            return false;
        }

        if (TryComp<BallisticAmmoProviderComponent>(magazine, out var ballistic) && ballistic.Proto is { } magazineProto)
        {
            proto = magazineProto;
            return true;
        }

        return false;
    }

    private EntityUid? FindTarget(EntityUid golem, TideScrapGolemComponent comp, MapCoordinates origin)
    {
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(origin, comp.FireRange, mobs, LookupFlags.Uncontained);

        var golemFactions = CompOrNull<NpcFactionMemberComponent>(golem);

        EntityUid? target = null;
        var nearest = float.MaxValue;

        foreach (var (mob, _) in mobs)
        {
            if (mob == golem || !_mobState.IsAlive(mob) || HasComp<TideScrapGolemComponent>(mob))
                continue;

            // не стреляем по своим: союзники по фракции — не цель
            if (_faction.IsEntityFriendly((golem, golemFactions), (mob, CompOrNull<NpcFactionMemberComponent>(mob))))
                continue;

            var pos = _transform.GetMapCoordinates(mob);
            if (pos.MapId != origin.MapId)
                continue;

            var dist = (pos.Position - origin.Position).LengthSquared();
            if (dist < nearest)
            {
                nearest = dist;
                target = mob;
            }
        }

        return target;
    }

    // урон: из груды выбивает куски, которые разлетаются и какое-то время не затягиваются обратно
    private void OnDamageChanged(Entity<TideScrapGolemComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta is null || _mobState.IsDead(ent.Owner))
            return;

        if (ent.Comp.AbsorbedEntities.Count == 0)
            return;

        var curTime = _timing.CurTime;
        if (curTime < ent.Comp.NextChunkLoss)
            return;

        var total = args.DamageDelta.GetTotal().Float();
        var chunks = (int) MathF.Max(1f, MathF.Floor(total / MathF.Max(1f, ent.Comp.ChunkLossPerDamage)));
        chunks = Math.Min(chunks, ent.Comp.AbsorbedEntities.Count);
        if (chunks <= 0)
            return;

        ent.Comp.NextChunkLoss = curTime + ent.Comp.ChunkLossCooldown;

        for (var i = 0; i < chunks; i++)
            DropChunk(ent.Owner, ent.Comp);

        RecalculateBonuses(ent.Owner, ent.Comp);
    }

    private void DropChunk(EntityUid golem, TideScrapGolemComponent comp)
    {
        if (comp.AbsorbedEntities.Count == 0)
            return;

        var index = _random.Next(comp.AbsorbedEntities.Count);
        var net = comp.AbsorbedEntities[index];
        comp.AbsorbedEntities.RemoveAt(index);
        if (index < comp.BodyParts.Count)
            comp.BodyParts.RemoveAt(index);

        if (!TryGetEntity(net, out var itemUid))
            return;

        var item = itemUid.Value;
        if (_container.TryGetContainer(golem, ScrapContainerId, out var container) && container.Contains(item))
            _container.Remove(item, container, force: true);

        if (!Exists(item))
            return;

        MarkScrapCooldown(item, comp);
        var dir = _random.NextVector2(1f);
        _throwing.TryThrow(item, dir, comp.ChunkThrowSpeed, golem);
    }

    private void MarkScrapCooldown(EntityUid item, TideScrapGolemComponent comp)
    {
        var cool = EnsureComp<TideScrapCooldownComponent>(item);
        cool.Until = _timing.CurTime + comp.ChunkReabsorbDelay;
    }

    private void OnMeleeDamage(Entity<TideScrapGolemComponent> ent, ref GetMeleeDamageEvent args)
    {
        if (ent.Comp.AbsorbedEntities.Count == 0)
            return;

        var bonusValue = MathF.Min(ent.Comp.AbsorbedEntities.Count * ent.Comp.BonusDamagePerItem, ent.Comp.MaxBonusDamage);
        if (bonusValue <= 0f)
            return;

        var bonus = FixedPoint2.New(bonusValue);
        args.Damage.DamageDict.TryGetValue("Blunt", out var existing);
        args.Damage.DamageDict["Blunt"] = existing + bonus;
    }

    private void OnDamageModify(Entity<TideScrapGolemComponent> ent, ref DamageModifyEvent args)
    {
        var comp = ent.Comp;
        var env = Math.Clamp(comp.EnvironmentalResistance, 0f, 1f);

        if (comp.Resistances.Count == 0 && comp.FlatReductions.Count == 0 && env >= 1f)
            return;

        foreach (var (type, coeff) in comp.Resistances)
        {
            if (args.Damage.DamageDict.TryGetValue(type, out var dmg))
                args.Damage.DamageDict[type] = dmg * coeff;
        }

        foreach (var (type, flat) in comp.FlatReductions)
        {
            if (!args.Damage.DamageDict.TryGetValue(type, out var dmg))
                continue;

            args.Damage.DamageDict[type] = FixedPoint2.New(MathF.Max(0f, dmg.Float() - flat));
        }

        // защита от среды: голем — гора мёртвого металлолома, жара и мороз ему безразличны
        if (env < 1f)
        {
            ScaleDamage(args.Damage, HeatDamage, env);
            ScaleDamage(args.Damage, ColdDamage, env);
        }
    }

    private static void ScaleDamage(DamageSpecifier damage, ProtoId<DamageTypePrototype> type, float factor)
    {
        if (damage.DamageDict.TryGetValue(type, out var dmg))
            damage.DamageDict[type] = dmg * factor;
    }

    private void OnMobStateChanged(Entity<TideScrapGolemComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;

        if (!_container.TryGetContainer(ent.Owner, ScrapContainerId, out var container))
            return;

        var dropped = _container.EmptyContainer(container, force: true);
        ent.Comp.AbsorbedEntities.Clear();
        ent.Comp.BodyParts.Clear();
        ent.Comp.Resistances.Clear();
        ent.Comp.FlatReductions.Clear();
        Dirty(ent.Owner, ent.Comp);

        foreach (var item in dropped)
        {
            if (!Exists(item))
                continue;

            var dir = _random.NextVector2(1f);
            _throwing.TryThrow(item, dir, 6.0f, ent.Owner);
        }
    }
}

/// <summary>Метка предмета, который сейчас притягивается к голему (анимация всасывания).</summary>
[RegisterComponent]
public sealed partial class TideScrapPullComponent : Component
{
    [ViewVariables]
    public EntityUid Golem;
}

/// <summary>Метка недавно выбитого/брошенного куска: его нельзя сразу затянуть обратно.</summary>
[RegisterComponent]
public sealed partial class TideScrapCooldownComponent : Component
{
    [ViewVariables]
    public TimeSpan Until;
}

/// <summary>Метка структуры/существа, которое голем сейчас «пожирает»: объект тянется к груде по трансформу.</summary>
[RegisterComponent]
public sealed partial class TideScrapDevourComponent : Component
{
    [ViewVariables]
    public EntityUid Golem;
}

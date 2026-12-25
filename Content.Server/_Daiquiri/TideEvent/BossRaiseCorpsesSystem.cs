using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Mindshield.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

// скилл босса "восстание в противогазах": вскидывает павших гуманоидов рядом как
// временных агрессивных марионеток в противогазах и с тулбоксами, а через 25 секунд
// они снова падают замертво. квестовые трупы (MindShield) не трогаем
public sealed partial class BossRaiseCorpsesSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MobThresholdSystem _thresholds = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private HTNSystem _htn = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private IGameTiming _timing = default!;

    // радиус, в котором находим трупы
    private const float Radius = 7f;

    // максимум марионеток за каст
    private const int MaxTargets = 6;

    // на скок секунд поднимаем
    private const float PuppetDuration = 25f;

    // на скок оставляем урон ниже порога смерти (чтоб существо ожило)
    private const float ReviveMargin = 200f;

    private static readonly EntProtoId GasMaskProto = "ClothingMaskGas";
    private static readonly EntProtoId ToolboxProto = "ToolboxEmergency";
    private static readonly ProtoId<HTNCompoundPrototype> HostileRootTask = "SimpleHumanoidHostileCompound";
    private static readonly ProtoId<NpcFactionPrototype> HostileFaction = "SimpleHostile";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossRaiseCorpsesActionEvent>(OnRaise);
    }

    private void OnRaise(Entity<BossMaskOwnerComponent> ent, ref BossRaiseCorpsesActionEvent args)
    {
        if (args.Handled)
            return;

        var boss = ent.Owner;
        var bossMap = _transform.GetMapCoordinates(boss);

        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(bossMap, Radius, mobs, LookupFlags.Uncontained);

        var raised = 0;
        foreach (var (corpse, _) in mobs)
        {
            if (raised >= MaxTargets)
                break;

            if (corpse == boss)
                continue;

            // только мёртвые гуманоиды
            if (!_mobState.IsDead(corpse))
                continue;

            if (!HasComp<HumanoidAppearanceComponent>(corpse))
                continue;

            // защита квестовых трупов и самого босса
            if (HasComp<MindShieldComponent>(corpse) || HasComp<BossMaskOwnerComponent>(corpse))
                continue;

            // уже поднят — не дублируем
            if (HasComp<BossCorpsePuppetComponent>(corpse))
                continue;

            RaiseCorpse(boss, corpse);
            raised++;
        }

        args.Handled = true;
    }

    private void RaiseCorpse(EntityUid boss, EntityUid corpse)
    {
        var puppet = EnsureComp<BossCorpsePuppetComponent>(corpse);
        puppet.ExpireTime = _timing.CurTime + TimeSpan.FromSeconds(PuppetDuration);

        Revive(corpse);

        // противогаз в слот маски (старую маску снимаем)
        if (_inventory.TryGetSlotEntity(corpse, "mask", out var oldMask) && oldMask != corpse)
            _inventory.TryUnequip(corpse, "mask", silent: true, force: true);

        var mask = Spawn(GasMaskProto, Transform(corpse).Coordinates);
        if (!_inventory.TryEquip(corpse, mask, "mask", silent: true, force: true))
            QueueDel(mask);

        // тулбокс в руку
        var toolbox = Spawn(ToolboxProto, Transform(corpse).Coordinates);
        if (!_hands.TryPickupAnyHand(corpse, toolbox))
            QueueDel(toolbox);

        // подменяем фракцию на враждебную (запоминаем исходные)
        var faction = EnsureComp<NpcFactionMemberComponent>(corpse);
        var factionEnt = new Entity<NpcFactionMemberComponent?>(corpse, faction);
        if (!puppet.ChangedFaction)
        {
            puppet.OldFactions.Clear();
            puppet.OldFactions.UnionWith(faction.Factions);
            puppet.ChangedFaction = true;
        }

        _faction.ClearFactions(factionEnt, false);
        _faction.AddFaction(factionEnt, HostileFaction);

        // примитивный враждебный ИИ (если у сущности его не было — снимем при возврате)
        puppet.HadHtn = HasComp<HTNComponent>(corpse);
        var htn = EnsureComp<HTNComponent>(corpse);
        htn.RootTask = new HTNCompoundTask { Task = HostileRootTask };
        htn.Blackboard.SetValue(NPCBlackboard.Owner, corpse);
        _npc.WakeNPC(corpse, htn);
        _htn.Replan(htn);
    }

    // лечим ровно столько, чтоб существо перешло из Dead в Alive
    private void Revive(EntityUid corpse)
    {
        // Полностью сбрасываем весь накопленный урон в 0, чтобы моб гарантированно ожил
        _damageable.SetAllDamage(corpse, FixedPoint2.Zero);

        if (!_mobState.IsAlive(corpse))
            _mobState.ChangeMobState(corpse, MobState.Alive);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;

        // сначала собираем кандидатов, а компонент снимаем ПОСЛЕ обхода запроса:
        // удаление компонента прямо в цикле ломает словарь
        var expired = new List<(EntityUid Corpse, BossCorpsePuppetComponent Puppet, bool Kill)>();

        var query = EntityQueryEnumerator<BossCorpsePuppetComponent>();
        while (query.MoveNext(out var corpse, out var puppet))
        {
            // снова умерла досрочно —- просто убираем метку
            if (_mobState.IsDead(corpse) && curTime < puppet.ExpireTime)
            {
                expired.Add((corpse, puppet, false));
                continue;
            }

            if (curTime >= puppet.ExpireTime)
                expired.Add((corpse, puppet, true));
        }

        foreach (var (corpse, puppet, kill) in expired)
        {
            if (!Exists(corpse) || TerminatingOrDeleted(corpse))
                continue;

            Cleanup(corpse, puppet, kill);
        }
    }

    private void Cleanup(EntityUid corpse, BossCorpsePuppetComponent puppet, bool kill)
    {
        // снимаем ИИ, если его не было изначально
        if (!puppet.HadHtn)
            RemComp<HTNComponent>(corpse);

        // возвращаем исходную фракцию
        if (puppet.ChangedFaction && TryComp<NpcFactionMemberComponent>(corpse, out var faction))
        {
            var factionEnt = new Entity<NpcFactionMemberComponent?>(corpse, faction);
            _faction.ClearFactions(factionEnt, false);
            _faction.AddFactions(factionEnt, puppet.OldFactions);
        }

        puppet.OldFactions.Clear();
        puppet.ChangedFaction = false;

        RemComp<BossCorpsePuppetComponent>(corpse);

        if (kill)
            Kill(corpse);
    }

    // урон, переводящий существо обратно в MobState.Dead
    private void Kill(EntityUid corpse)
    {
        if (!_thresholds.TryGetDeadThreshold(corpse, out var deadThreshold))
        {
            _mobState.ChangeMobState(corpse, MobState.Dead);
            return;
        }

        var current = _damageable.GetTotalDamage(corpse);
        var lethal = deadThreshold.Value + FixedPoint2.New(1) - current;
        if (lethal <= FixedPoint2.Zero)
            lethal = FixedPoint2.New(1);

        var damage = new DamageSpecifier { DamageDict = { ["Blunt"] = lethal } };
        _damageable.TryChangeDamage(corpse, damage, ignoreResistances: true);

        // подстраховка: если броня всё же съела урон — гасим состояние принудительно
        if (!_mobState.IsDead(corpse))
            _mobState.ChangeMobState(corpse, MobState.Dead);
    }
}

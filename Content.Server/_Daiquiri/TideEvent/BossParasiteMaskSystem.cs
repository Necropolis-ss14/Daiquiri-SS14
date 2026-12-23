using Content.Server.Ghost;
using Content.Server.Mind;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Server.Popups;
using Content.Shared.Examine;
using Content.Shared.Ghost;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Content.Shared.Players;
using Content.Shared.Popups;
using Content.Shared.Throwing;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Masks;

public sealed partial class BossParasiteMaskSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private GhostSystem _ghostSystem = default!;
    [Dependency] private HTNSystem _htn = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private NpcFactionSystem _npcFaction = default!;
    [Dependency] private PopupSystem _popup = default!;

    private static readonly ProtoId<HTNCompoundPrototype> TakeoverRootTask = "SimpleHumanoidHostileCompound";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossParasiteMaskComponent, BeingEquippedAttemptEvent>(OnEquipAttempt);
        SubscribeLocalEvent<BossParasiteMaskComponent, ThrowDoHitEvent>(OnThrowHit);
        SubscribeLocalEvent<BossParasiteMaskComponent, GotEquippedEvent>(OnEquipped);
        SubscribeLocalEvent<BossParasiteMaskComponent, GotUnequippedEvent>(OnUnequipped);
        SubscribeLocalEvent<BossParasiteMaskComponent, ExaminedEvent>(OnExamine);
    }

    private void OnExamine(Entity<BossParasiteMaskComponent> ent, ref ExaminedEvent args)
    {
        if (ent.Comp.CooldownEndTime is { } cdEnd && _timing.CurTime < cdEnd)
        {
            var left = Math.Ceiling((cdEnd - _timing.CurTime).TotalSeconds);
            args.PushMarkup($"[color=yellow]Маска истощена. Перезарядка: {left} сек.[/color]");
        }
        else
        {
            args.PushMarkup("[color=green]Маска готова к захвату носителя.[/color]");
        }
    }

    private void OnEquipAttempt(Entity<BossParasiteMaskComponent> ent, ref BeingEquippedAttemptEvent args)
    {
        if (HasComp<GhostComponent>(args.EquipTarget) || !HasComp<MobStateComponent>(args.EquipTarget))
            args.Cancel();
    }

    private void OnThrowHit(Entity<BossParasiteMaskComponent> ent, ref ThrowDoHitEvent args)
    {
        // если кинул босс — запоминаем его, чтоб маска потом вернулась к нему
        if (args.Component.Thrower is { } thrower && HasComp<BossMaskOwnerComponent>(thrower))
            ent.Comp.BossOwner = thrower;

        var target = args.Target;

        if (ent.Comp.CooldownEndTime is { } cdEnd && _timing.CurTime < cdEnd)
        {
            _popup.PopupEntity("Маска ещё не перезарядилась!", ent.Owner, PopupType.SmallCaution);
            return;
        }

        if (HasComp<GhostComponent>(target) ||
            !HasComp<MobStateComponent>(target) ||
            !HasComp<InventoryComponent>(target) ||
            HasComp<BossMaskOwnerComponent>(target))
        {
            return;
        }

        RemComp<ThrownItemComponent>(ent);
        ent.Comp.PendingTarget = target;
    }

    private void OnEquipped(Entity<BossParasiteMaskComponent> ent, ref GotEquippedEvent args)
    {
        if (args.Slot != "mask")
            return;

        var wearer = args.EquipTarget;

        if (HasComp<BossMaskOwnerComponent>(wearer))
        {
            ent.Comp.BossOwner = wearer;
            return;
        }

        if (ent.Comp.CooldownEndTime is { } cdEnd && _timing.CurTime < cdEnd)
            return;

        if (!_random.Prob(ent.Comp.AngerChance))
            return;

        if (TryComp<ActorComponent>(wearer, out var actor) && actor.PlayerSession.GetMind() is { } mind)
        {
            var session = actor.PlayerSession;
            if (_ghostSystem.OnGhostAttempt(mind, false))
            {
                ent.Comp.StolenMind = mind;
                _popup.PopupEntity("Маска захватила ваш разум!", wearer, session, PopupType.LargeCaution);
            }
        }

        var npcFaction = EnsureComp<NpcFactionMemberComponent>(wearer);
        var factionEnt = new Entity<NpcFactionMemberComponent?>(wearer, npcFaction);
        ent.Comp.OldFactions.Clear();
        ent.Comp.OldFactions.UnionWith(npcFaction.Factions);
        _npcFaction.ClearFactions(factionEnt, false);
        _npcFaction.AddFaction(factionEnt, ent.Comp.HostileFaction);

        ent.Comp.HadHtn = HasComp<HTNComponent>(wearer);
        var htn = EnsureComp<HTNComponent>(wearer);
        htn.RootTask = new HTNCompoundTask { Task = TakeoverRootTask };
        htn.Blackboard.SetValue(NPCBlackboard.Owner, wearer);
        _npc.WakeNPC(wearer, htn);
        _htn.Replan(htn);

        EnsureComp<UnremoveableComponent>(ent);
        ent.Comp.Wearer = wearer;
        ent.Comp.EndTime = _timing.CurTime + ent.Comp.Duration;
    }

    private void OnUnequipped(Entity<BossParasiteMaskComponent> ent, ref GotUnequippedEvent args)
    {
        if (args.Slot != "mask")
            return;

        // маску сняли с того, кого мы НЕ контролим (напр. надевал сам босс) — не трогаем.
        // у контролируемой жертвы Wearer выставлен; у босса, надевшего маску, он null
        if (ent.Comp.Wearer != args.EquipTarget)
            return;

        RestoreVictim(ent, args.EquipTarget);
    }
    private void RestoreVictim(Entity<BossParasiteMaskComponent> ent, EntityUid wearer)
    {
        var wasControlling = ent.Comp.Wearer != null;

        RemComp<UnremoveableComponent>(ent);
        ent.Comp.EndTime = null;
        ent.Comp.Wearer = null;

        if (wasControlling)
        {
            ent.Comp.CooldownEndTime = _timing.CurTime + ent.Comp.CooldownDuration;
        }

        if (Exists(wearer))
        {
            if (!ent.Comp.HadHtn)
                RemComp<HTNComponent>(wearer);
            ent.Comp.HadHtn = false;

            if (TryComp<NpcFactionMemberComponent>(wearer, out var npcFaction))
            {
                var factionEnt = new Entity<NpcFactionMemberComponent?>(wearer, npcFaction);
                _npcFaction.RemoveFaction(factionEnt, ent.Comp.HostileFaction, false);
                _npcFaction.AddFactions(factionEnt, ent.Comp.OldFactions);
            }
            ent.Comp.OldFactions.Clear();

            if (ent.Comp.StolenMind is { } mind && Exists(mind))
            {
                _mind.TransferTo(mind, wearer);
            }
            ent.Comp.StolenMind = null;
        }

        // ставим возврат маски в очередь на следующий тик, чтоб не ломать контейнеры
        if (wasControlling && ent.Comp.BossOwner is { } boss && Exists(boss))
        {
            ent.Comp.PendingReturnTo = boss;
        }
    }

    private void ReturnMaskToBoss(EntityUid maskUid, EntityUid bossUid)
    {
        if (_inventory.TryEquip(bossUid, maskUid, "mask", silent: false, force: true))
            return;

        if (_hands.TryPickupAnyHand(bossUid, maskUid))
            return;

        _transform.SetCoordinates(maskUid, Transform(bossUid).Coordinates);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BossParasiteMaskComponent>();

        while (query.MoveNext(out var uid, out var comp))
        {
            // возврат маски боссу на новом тике
            if (comp.PendingReturnTo is { } bossToReturn)
            {
                comp.PendingReturnTo = null;
                if (Exists(bossToReturn))
                    ReturnMaskToBoss(uid, bossToReturn);
            }

            // надевание на жертву после попадания броском
            if (comp.PendingTarget is { } target)
            {
                comp.PendingTarget = null;
                if (Exists(target))
                {
                    if (_inventory.TryGetSlotEntity(target, "mask", out var oldMask) && oldMask != uid)
                        _inventory.TryUnequip(target, "mask", silent: true, force: true);

                    _inventory.TryEquip(target, uid, "mask", silent: false, force: true);
                }
            }

            if (comp.EndTime == null || curTime < comp.EndTime.Value)
                continue;

            var wearer = comp.Wearer;
            RemComp<UnremoveableComponent>(uid);

            if (wearer != null && Exists(wearer.Value))
            {
                _inventory.TryUnequip(wearer.Value, "mask", silent: false, force: true);
            }
            else
            {
                comp.EndTime = null;
                comp.Wearer = null;
                comp.CooldownEndTime = curTime + comp.CooldownDuration;

                if (comp.BossOwner is { } boss && Exists(boss))
                    comp.PendingReturnTo = boss;
            }
        }
    }
}

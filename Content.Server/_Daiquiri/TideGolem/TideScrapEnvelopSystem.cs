using Content.Server.Stunnable;
using Content.Shared._Daiquiri.TideGolem;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Systems;
using Content.Shared.Throwing;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.TideGolem;

/// <summary>
/// Отдельный скилл «Мусорного Голема Тайда» — «Обволакивание». Выдаётся голему прототипом
/// действия (<c>ActionGrant</c> + <c>ActionTideScrapEnvelop</c>). При применении голем отрывает
/// часть своего мусора и полностью обкладывает им ближайшего гуманоида, после чего постепенно
/// срывает и поглощает его одежду. Голем-ИИ активирует скилл сам, когда рядом есть цель.
/// </summary>
public sealed partial class TideScrapEnvelopSystem : EntitySystem
{
    /// <summary>Контейнер на обволочённой цели, в котором лежит «облепивший» её мусор.</summary>
    public const string EnvelopContainerId = "tide_envelop_container";

    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private StunSystem _stun = default!;
    [Dependency] private TideScrapGolemSystem _golem = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TideScrapEnvelopActionEvent>(OnEnvelopAction);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;

        // постепенно срываем одежду; когда время вышло — снимаем обволакивание.
        // Автокаста нет: скилл срабатывает только когда его активируют (действие голема).
        var finished = new List<EntityUid>();
        var envQuery = EntityQueryEnumerator<TideScrapEnvelopComponent>();
        while (envQuery.MoveNext(out var victim, out var env))
        {
            if (curTime >= env.Until)
            {
                finished.Add(victim);
                continue;
            }

            if (curTime < env.NextStrip || env.PendingClothing.Count == 0)
                continue;

            env.NextStrip = curTime + env.StripInterval;
            StripOneClothing(victim, env);
        }

        foreach (var victim in finished)
            EndEnvelop(victim);
    }

    private void OnEnvelopAction(TideScrapEnvelopActionEvent args)
    {
        var golem = args.Performer;
        if (!TryComp<TideScrapGolemComponent>(golem, out var comp))
            return;

        var target = FindEnvelopTarget(golem, comp, _transform.GetMapCoordinates(golem));
        if (target == null)
            return;

        if (!EnvelopTarget(golem, comp, target.Value))
            return;

        comp.NextEnvelop = _timing.CurTime + comp.EnvelopInterval;
        args.Handled = true;
    }

    // ищем ближайшего живого гуманоида с инвентарём, которого ещё не обволакивали
    private EntityUid? FindEnvelopTarget(EntityUid golem, TideScrapGolemComponent comp, MapCoordinates origin)
    {
        var mobs = new HashSet<Entity<InventoryComponent>>();
        _lookup.GetEntitiesInRange(origin, comp.EnvelopRange, mobs, LookupFlags.Uncontained);

        EntityUid? target = null;
        var nearest = float.MaxValue;

        foreach (var (mob, _) in mobs)
        {
            if (mob == golem || !_mobState.IsAlive(mob))
                continue;

            if (HasComp<TideScrapEnvelopComponent>(mob))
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

    // отрываем часть мусора, полностью обкладываем им цель и берём её одежду «на срыв»
    private bool EnvelopTarget(EntityUid golem, TideScrapGolemComponent comp, EntityUid target)
    {
        if (!_container.TryGetContainer(golem, TideScrapGolemSystem.ScrapContainerId, out var golemContainer))
            return false;

        var cost = Math.Min(comp.EnvelopScrapCost, comp.AbsorbedEntities.Count);
        if (cost <= 0)
            return false;

        EnsureComp<ContainerManagerComponent>(target);
        var envelopContainer = _container.EnsureContainer<Container>(target, EnvelopContainerId);

        var env = EnsureComp<TideScrapEnvelopComponent>(target);
        env.Scrap.Clear();

        for (var i = 0; i < cost; i++)
        {
            var idx = comp.AbsorbedEntities.Count - 1;
            if (idx < 0)
                break;

            var net = comp.AbsorbedEntities[idx];
            comp.AbsorbedEntities.RemoveAt(idx);
            if (idx < comp.BodyParts.Count)
                comp.BodyParts.RemoveAt(idx);

            if (!TryGetEntity(net, out var itemUid))
                continue;

            var item = itemUid.Value;
            if (golemContainer.Contains(item))
                _container.Remove(item, golemContainer, force: true);

            if (!_container.Insert(item, envelopContainer, force: true))
                continue;

            if (TryComp<PhysicsComponent>(item, out var physics))
                _physics.SetCanCollide(item, false);

            env.Scrap.Add(net);
        }

        env.Golem = golem;
        env.PendingClothing = GatherClothing(target);
        env.StripInterval = comp.EnvelopStripInterval;
        env.Until = _timing.CurTime + comp.EnvelopDuration;
        env.NextStrip = _timing.CurTime + comp.EnvelopStripInterval;
        Dirty(target, env);

        _stun.TryKnockdown((target, null), comp.EnvelopStun, force: true);

        _golem.RecalculateBonuses(golem, comp);
        return true;
    }

    // снимаем с цели одну (последнюю в очереди) вещь и вплавляем её в голема
    private void StripOneClothing(EntityUid victim, TideScrapEnvelopComponent env)
    {
        while (env.PendingClothing.Count > 0)
        {
            var last = env.PendingClothing.Count - 1;
            var item = env.PendingClothing[last];
            env.PendingClothing.RemoveAt(last);

            if (!Exists(item))
                continue;

            var golem = env.Golem;

            if (_container.TryGetContainingContainer(victim, item, out var slotContainer))
                _container.Remove(item, slotContainer, force: true);

            if (!Exists(golem) || _mobState.IsDead(golem))
                return; // голем мёртв/исчез — вещь просто осталась на полу

            if (!TryComp<TideScrapGolemComponent>(golem, out var comp))
                return;

            if (!_container.TryGetContainer(golem, TideScrapGolemSystem.ScrapContainerId, out var golemContainer))
                return;

            if (!_container.Insert(item, golemContainer, force: true))
                continue;

            comp.AbsorbedEntities.Add(GetNetEntity(item));
            comp.BodyParts.Add(TideScrapGolemSystem.NextBodyPart(comp));
            _golem.RecalculateBonuses(golem, comp);
            return;
        }
    }

    private List<EntityUid> GatherClothing(EntityUid target)
    {
        var items = new List<EntityUid>();
        if (!TryComp<InventoryComponent>(target, out var inventory))
            return items;

        var slots = _inventory.GetSlotEnumerator((target, inventory));
        while (slots.NextItem(out var item))
            items.Add(item);

        return items;
    }

    // время обволакивания вышло: мусор осыпается, оставшаяся одежда падает
    private void EndEnvelop(EntityUid victim)
    {
        if (_container.TryGetContainer(victim, EnvelopContainerId, out var container))
        {
            var dropped = _container.EmptyContainer(container, force: true);
            foreach (var item in dropped)
            {
                if (!Exists(item))
                    continue;

                if (TryComp<PhysicsComponent>(item, out var physics))
                {
                    _physics.SetCanCollide(item, true);
                    _physics.SetBodyStatus(item, physics, BodyStatus.OnGround);
                }

                _throwing.TryThrow(item, _random.NextVector2(1f), 4.0f, victim);
            }
        }

        if (TryComp<TideScrapEnvelopComponent>(victim, out var env))
        {
            foreach (var item in env.PendingClothing)
            {
                if (!Exists(item))
                    continue;

                if (_container.TryGetContainingContainer(victim, item, out var slot))
                    _container.Remove(item, slot, force: true);
            }
        }

        RemComp<TideScrapEnvelopComponent>(victim);
    }
}

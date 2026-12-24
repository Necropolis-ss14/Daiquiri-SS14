using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

// дружим скилл «призвать грейтайдеров» с действием: зовём пару-тройку громил в серой робе.
// толпу не даём спамить — если союзников рядом хватает, скилл не срабатывает.
// миньоны лезут по одному (см. BossTiderSummonComponent), чтоб пачка гуманоидов не сбивала PVS
public sealed partial class BossSummonTidersSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly EntProtoId ThugProtoId = "MobGreytiderThug";

    // скок миньонов зовём за раз
    private const int SummonCount = 3;

    // максимум союзников рядом, чтоб не плодить бесконечную толпу
    private const int MaxAllies = 9;

    // радиус проверки скок союзников уже рядом
    private const float AllyCheckRadius = 10f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossSummonTidersActionEvent>(OnSummon);
    }

    private void OnSummon(Entity<BossMaskOwnerComponent> ent, ref BossSummonTidersActionEvent args)
    {
        if (args.Handled)
            return;

        var boss = ent.Owner;
        var summon = EnsureComp<BossTiderSummonComponent>(boss);

        // если призыв уже капает — ждём очереди, кд не трогаем
        if (summon.Remaining > 0)
        {
            args.Handled = true;
            return;
        }

        var bossMap = _transform.GetMapCoordinates(boss);

        // считаем уже призванных рядом — против спама толпой
        var allies = new HashSet<Entity<NpcFactionMemberComponent>>();
        _lookup.GetEntitiesInRange(bossMap, AllyCheckRadius, allies, LookupFlags.Uncontained);

        var allyCount = 0;
        foreach (var (uid, _) in allies)
        {
            if (uid == boss)
                continue;

            if (_faction.IsEntityFriendly((boss, null), (uid, null)))
                allyCount++;
        }

        if (allyCount >= MaxAllies)
        {
            args.Handled = true; // уходим в кд, но никого не зовём
            return;
        }

        summon.Remaining = Math.Min(SummonCount, MaxAllies - allyCount);
        summon.NextSpawn = _timing.CurTime;

        args.Handled = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BossTiderSummonComponent>();
        while (query.MoveNext(out var boss, out var summon))
        {
            if (summon.Remaining <= 0)
            {
                RemComp<BossTiderSummonComponent>(boss);
                continue;
            }

            if (curTime < summon.NextSpawn)
                continue;

            if (!Exists(boss) || TerminatingOrDeleted(boss))
            {
                summon.Remaining = 0;
                continue;
            }

            var coords = _transform.GetMapCoordinates(boss).Offset(_random.NextVector2(summon.SpawnRadius));
            Spawn(ThugProtoId, coords);

            summon.Remaining--;
            summon.NextSpawn = curTime + TimeSpan.FromSeconds(summon.Interval);
        }
    }
}

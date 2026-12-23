using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

// «второе дыхание» — пассивка босса. когда хп переходит пороги, босс разово приходит в себя:
// ревёт, заваривает раны (лечится), на миг неуязвим и валит с ног врагов рядом.
// каждый порог срабатывает один раз за жизнь
public sealed partial class BossSecondWindSystem : EntitySystem
{
    [Dependency] private MobThresholdSystem _thresholds = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossSecondWindComponent, DamageChangedEvent>(OnDamaged);
        SubscribeLocalEvent<BossSecondWindComponent, BeforeDamageChangedEvent>(OnBeforeDamage);
    }

    private void OnBeforeDamage(Entity<BossSecondWindComponent> ent, ref BeforeDamageChangedEvent args)
    {
        // короткая неуязвимость в момент срабатывания — чтоб не пробили в тот же кадр
        if (ent.Comp.InvulnEndTime != null)
            args.Cancelled = true;
    }

    private void OnDamaged(EntityUid uid, BossSecondWindComponent comp, DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta == null)
            return;

        if (!_thresholds.TryGetDeadPercentage(uid, _damageable.GetTotalDamage(uid), out var percent))
            return;

        var current = percent.Value.Float();

        // собираем ВСЕ перешагнутые, но ещё не сработавшие пороги
        var crossed = new List<float>();
        foreach (var threshold in comp.Thresholds)
        {
            if (comp.Triggered.Contains(threshold))
                continue;

            if (current < threshold)
                continue;

            crossed.Add(threshold);
        }

        if (crossed.Count == 0)
            return;

        // каждый порог срабатывает сам по себе (75/50/25), а не ток самый высокий:
        // иначе один крупный залп пометил бы все пройденные пороги и рёв звучал один раз
        foreach (var threshold in crossed)
            Trigger((uid, comp), threshold);
    }

    private void Trigger(Entity<BossSecondWindComponent> ent, float threshold)
    {
        ent.Comp.Triggered.Add(threshold);
        ent.Comp.InvulnEndTime = _timing.CurTime + TimeSpan.FromSeconds(ent.Comp.InvulnDuration);

        // лечим: убираем часть накопленного урона (доля от смертельного порога)
        if (_thresholds.TryGetDeadThreshold(ent.Owner, out var deadThreshold))
        {
            var heal = deadThreshold.Value * ent.Comp.HealFraction;
            _damageable.HealEvenly(ent.Owner, -heal);
        }

        // рёв
        if (ent.Comp.RoarSound != null)
            _audio.PlayPvs(ent.Comp.RoarSound, ent.Owner);

        _popup.PopupEntity("Босс вновь полон сил!", ent.Owner, PopupType.LargeCaution);

        // валим с ног всех живых врагов рядом
        var bossMap = _transform.GetMapCoordinates(ent.Owner);
        var mobs = new HashSet<Entity<MobStateComponent>>();
        _lookup.GetEntitiesInRange(bossMap, ent.Comp.StunRadius, mobs);
        foreach (var (other, _) in mobs)
        {
            if (other == ent.Owner || HasComp<BossMaskOwnerComponent>(other))
                continue;

            if (!_mobState.IsAlive(other))
                continue;

            _stun.TryKnockdown(other, TimeSpan.FromSeconds(ent.Comp.StunDuration), drop: false);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BossSecondWindComponent>();
        while (query.MoveNext(out _, out var comp))
        {
            if (comp.InvulnEndTime is { } end && curTime >= end)
                comp.InvulnEndTime = null;
        }
    }
}

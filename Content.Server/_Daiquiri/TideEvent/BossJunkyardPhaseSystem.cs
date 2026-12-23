using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

// скилл «ура, мусор!»: на низком хп босс неуязвим, замирает, прячется (чисто анимация),
// поднимает хлам вихрем и разом кидает в живых. один раз за жизнь
public sealed partial class BossJunkyardPhaseSystem : EntitySystem
{
    [Dependency] private MobThresholdSystem _thresholds = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private BossMagnetVortexSystem _vortex = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedStealthSystem _stealth = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossJunkyardPhaseComponent, DamageChangedEvent>(OnDamaged);
        SubscribeLocalEvent<BossJunkyardPhaseComponent, BeforeDamageChangedEvent>(OnBeforeDamage);
    }

    private void OnBeforeDamage(Entity<BossJunkyardPhaseComponent> ent, ref BeforeDamageChangedEvent args)
    {
        // во время фазы босс неуязвим — весь входящий урон отменяем
        if (ent.Comp.PhaseEndTime != null)
            args.Cancelled = true;
    }

    private void OnDamaged(EntityUid uid, BossJunkyardPhaseComponent comp, DamageChangedEvent args)
    {
        if (comp.Triggered || !args.DamageIncreased)
            return;

        if (!_thresholds.TryGetDeadPercentage(uid, _damageable.GetTotalDamage(uid), out var percent))
            return;

        if (percent.Value.Float() < comp.ThresholdPercent)
            return;

        TriggerPhase((uid, comp));
    }

    private void TriggerPhase(Entity<BossJunkyardPhaseComponent> ent)
    {
        ent.Comp.Triggered = true;
        ent.Comp.PhaseEndTime = _timing.CurTime + TimeSpan.FromSeconds(ent.Comp.InvulnDuration);

        // босс замирает: рушится на месте, роняя всё из рук
        _stun.TryKnockdown((ent.Owner, null), TimeSpan.FromSeconds(ent.Comp.InvulnDuration), force: true);

        // скрытие — босс «тонет» в тени техтоннелей (чисто анимация, без надписей)
        var stealth = EnsureComp<StealthComponent>(ent.Owner);
        _stealth.SetVisibility(ent.Owner, -1f, stealth);
        _stealth.SetEnabled(ent.Owner, true, stealth);

        // поднимаем хлам и запускаем вихрь с укороченным временем
        var vortex = EnsureComp<BossMagnetVortexComponent>(ent.Owner);
        vortex.Radius = MathF.Max(vortex.Radius, ent.Comp.Radius);
        vortex.Duration = ent.Comp.VortexDuration;
        _vortex.StartVortex(ent.Owner, vortex);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BossJunkyardPhaseComponent>();
        while (query.MoveNext(out var uid, out var phase))
        {
            if (phase.PhaseEndTime is not { } end || curTime < end)
                continue;

            phase.PhaseEndTime = null;

            // возвращаем босса: снимаем скрытность (неуязвимость спадает сама с PhaseEndTime)
            if (TryComp<StealthComponent>(uid, out var stealth))
                _stealth.SetVisibility(uid, 1f, stealth);
        }
    }
}

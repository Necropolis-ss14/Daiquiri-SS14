using Content.Shared._Daiquiri.Boss;
using Content.Shared.Stunnable;
using Content.Shared.StatusEffectNew;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.Boss;

// защита от стана босса. отменяет обычные источники нокдауна/оглушения/паралича:
// скользкие полы, тазеры, дубинки, вспышки и т.п. скриптовые эффекты с флагом force
// (напр. фаза «ура, мусор!») всё равно работают — они обходят отмену
public sealed partial class BossStunImmunitySystem : EntitySystem
{
    // прототип статус-эффекта оглушения (паралича)
    private static readonly EntProtoId StunStatusEffect = "StatusEffectStunned";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossStunImmunityComponent, KnockDownAttemptEvent>(OnKnockdownAttempt);
        SubscribeLocalEvent<BossStunImmunityComponent, BeforeStatusEffectAddedEvent>(OnStatusEffectAttempt);
    }

    private void OnKnockdownAttempt(Entity<BossStunImmunityComponent> ent, ref KnockDownAttemptEvent args)
    {
        // добровольный нокдаун (напр. от своего скилла) не блокируем
        if (args.Voluntary)
            return;

        args.Cancelled = true;
    }

    private void OnStatusEffectAttempt(Entity<BossStunImmunityComponent> ent, ref BeforeStatusEffectAddedEvent args)
    {
        // блокируем статус-эффект оглушения/паралича
        if (args.Effect == StunStatusEffect)
            args.Cancelled = true;
    }
}

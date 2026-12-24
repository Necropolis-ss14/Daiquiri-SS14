using Content.Shared._Daiquiri.Boss;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Map;

namespace Content.Server._Daiquiri.Boss;

// «рикошет» — пассивка босса. часть физурона (Blunt/Slash/Piercing), который босс ловит
// от нападавшего рядом в зоне видимости, летит обратно в стрелка.
// урон окружения без источника (огонь, падение, вихрь) не отражается
public sealed partial class BossRicochetSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    // физ типы урона, что отражаем
    private static readonly string[] PhysicalTypes = { "Blunt", "Slash", "Piercing" };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossRicochetComponent, DamageChangedEvent>(OnDamaged);
    }

    private void OnDamaged(EntityUid uid, BossRicochetComponent comp, DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta == null)
            return;

        // нужен конкретный нападавший (не окружение) и живой
        if (args.Origin is not { } attacker || attacker == uid)
            return;

        if (!TryComp<MobStateComponent>(attacker, out _) || !_mobState.IsAlive(attacker))
            return;

        // только вблизи и в зоне видимости
        var bossCoords = _transform.GetMapCoordinates(uid);
        var attackerCoords = _transform.GetMapCoordinates(attacker);
        if (bossCoords.MapId != attackerCoords.MapId)
            return;

        if ((attackerCoords.Position - bossCoords.Position).Length() > comp.ReflectRadius)
            return;

        if (!_interaction.InRangeUnobstructed(uid, attacker))
            return;

        // считаем сумму физурона в этом ударе
        var physical = new DamageSpecifier();
        var totalPhysical = 0f;
        foreach (var (type, value) in args.DamageDelta.DamageDict)
        {
            if (value <= 0)
                continue;

            if (Array.IndexOf(PhysicalTypes, type.Id) < 0)
                continue;

            physical.DamageDict[type] = value;
            totalPhysical += value.Float();
        }

        if (totalPhysical <= 0f || physical.DamageDict.Count == 0)
            return;

        // отражаем фиксированную долю, но не больше потолка за удар
        var reflectAmount = MathF.Min(totalPhysical * comp.ReflectFraction, comp.MaxReflectPerHit.Float());
        if (reflectAmount <= 0f)
            return;

        var factor = FixedPoint2.New(reflectAmount / totalPhysical);
        var reflected = new DamageSpecifier(physical);
        foreach (var key in reflected.DamageDict.Keys)
            reflected.DamageDict[key] *= factor;

        // наносим отражённый урон нападавшему на сервере, в обход брони,
        // с реальными типами урона из этого удара.
        // без ignoreResistances: true отражение могло гаситься бронёй/модификаторами
        _damageable.TryChangeDamage(attacker, reflected,
            ignoreResistances: true, origin: uid);
    }
}

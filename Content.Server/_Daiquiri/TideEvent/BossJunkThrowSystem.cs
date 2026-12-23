using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Projectiles;
using Content.Shared.Throwing;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Spawners;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class BossJunkThrowSystem : EntitySystem
{
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private DamageableSystem _damageable = default!;

    // звук втыкания хлама
    private static readonly SoundSpecifier EmbedSound = new SoundCollectionSpecifier("MetalThud");

    private static readonly EntProtoId[] JunkPool =
    {
        // инструменты
        "Screwdriver",
        "Wirecutter",
        "Wrench",
        "Crowbar",
        // осколки
        "ShardGlass",
        "ShardGlassReinforced",
        "ShardGlassClockwork",
        "ShardGlassPlasma",
        "ShardGlassUranium",
        // металлолом и детали
        "PartRodMetal1",
        "PartRodMetal",
        "Igniter",
        // столовые приборы и кухонная утварь
        "Fork",
        "KitchenKnife",
        "ButchCleaver",
        "Plunger",
        // прочий кустарный мусор
        "Pen",
        "CrayonMime",
        "BikeHorn",
        "Lighter",
        "Candle",
        "TrashBananaPeel"
    };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossJunkThrowActionEvent>(OnJunkThrow);
        SubscribeLocalEvent<BossJunkProjectileComponent, ThrowDoHitEvent>(OnJunkHit);
    }

    private void OnJunkThrow(Entity<BossMaskOwnerComponent> ent, ref BossJunkThrowActionEvent args)
    {
        if (args.Handled)
            return;

        var performer = ent.Owner;
        var originMap = _transform.GetMapCoordinates(performer);
        var targetMap = _transform.ToMapCoordinates(args.Target);

        if (originMap.MapId != targetMap.MapId)
            return;

        var baseDir = targetMap.Position - originMap.Position;
        if (baseDir.LengthSquared() < 0.001f)
            return;

        var baseAngle = baseDir.ToWorldAngle();
        // полный вектор до цели важен: по нему считается время полёта (и сколько живёт
        // «бросковый» коллайдер). кинем единичный — полёт ~0.03 с, коллайдер удалится
        // и хлам пролетит сквозь существ. потому даём полный вектор, чтоб долетел и воткнулся
        var throwDistance = baseDir.Length();
        const int count = 6;
        var spread = Angle.FromDegrees(36);

        for (var i = 0; i < count; i++)
        {
            var proto = _random.Pick(JunkPool);
            var junk = Spawn(proto, originMap);

            var embeddable = EnsureComp<EmbeddableProjectileComponent>(junk);
            embeddable.Sound = EmbedSound; // звук втыкания при попадании
            EnsureComp<ThrowingAngleComponent>(junk);
            EnsureComp<BossJunkProjectileComponent>(junk);

            var despawn = EnsureComp<TimedDespawnComponent>(junk);
            despawn.Lifetime = 15f;

            var fraction = count == 1 ? 0f : (float)i / (count - 1) - 0.5f;
            var angle = baseAngle + spread * fraction + Angle.FromDegrees(_random.NextFloat(-3f, 3f));
            // вектор с полной длиной до цели — время полёта корректное, потому хлам долетает
            // и втыкается в существ, а не пролетает насквозь
            var dir = angle.ToWorldVec() * throwDistance;

            _throwing.TryThrow(junk, dir, 35f, performer);
        }

        // именно args.Handled = true запускает 12-секундный кд кнопки
        args.Handled = true;
    }

    private void OnJunkHit(Entity<BossJunkProjectileComponent> ent, ref ThrowDoHitEvent args)
    {
        var damage = new DamageSpecifier
        {
            DamageDict = { ["Piercing"] = 25 }
        };

        _damageable.TryChangeDamage(args.Target, damage, origin: args.Component.Thrower);
    }
}

[RegisterComponent]
public sealed partial class BossJunkProjectileComponent : Component;

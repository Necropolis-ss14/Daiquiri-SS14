using System.Numerics;
using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Ensnaring.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Projectiles;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.Boss;

// самонаводящаяся бола: каждый кадр доворачивает полёт к Target, чтоб догнать существо
[RegisterComponent]
public sealed partial class BossHomingBolaComponent : Component
{
    // существо, за которым летит бола
    [ViewVariables]
    public EntityUid? Target;

    // максималка поворота в град/сек. выше — резче наводится
    [DataField]
    public float TurnRate = 240f;
}

// ведёт болы за целью каждый кадр, поворачивая вектор скорости к её позиции
public sealed partial class BossHomingBolaSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<BossHomingBolaComponent, PhysicsComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var bola, out var physics, out var xform))
        {
            // цель потеряна — бола летит по инерции
            if (bola.Target is not { } target || !Exists(target) || TerminatingOrDeleted(target))
                continue;

            // цель мертва — наведение не нужно
            if (!_mobState.IsAlive(target))
                continue;

            var currentSpeed = physics.LinearVelocity.Length();
            if (currentSpeed < 0.1f)
                continue;

            var currentMap = _transform.GetMapCoordinates(uid, xform);
            var targetMap = _transform.GetMapCoordinates(target);

            // цель ушла на другую карту — снимаем наведение
            if (currentMap.MapId != targetMap.MapId)
            {
                bola.Target = null;
                continue;
            }

            var toTarget = targetMap.Position - currentMap.Position;
            if (toTarget.LengthSquared() < 0.01f)
                continue;

            var desiredDir = Vector2.Normalize(toTarget);
            var currentDir = Vector2.Normalize(physics.LinearVelocity);

            // максимальный поворот за кадр (радианы)
            var maxTurn = float.DegreesToRadians(bola.TurnRate) * frameTime;

            var dot = Math.Clamp(Vector2.Dot(currentDir, desiredDir), -1f, 1f);
            var angleToTarget = MathF.Acos(dot);

            Vector2 newDir;
            if (angleToTarget <= maxTurn)
            {
                newDir = desiredDir;
            }
            else
            {
                var cross = (currentDir.X * desiredDir.Y) - (currentDir.Y * desiredDir.X);
                var rotAngle = cross >= 0f ? maxTurn : -maxTurn;
                var cos = MathF.Cos(rotAngle);
                var sin = MathF.Sin(rotAngle);
                newDir = new Vector2(
                    (cos * currentDir.X) - (sin * currentDir.Y),
                    (sin * currentDir.X) + (cos * currentDir.Y));
            }

            _physics.SetLinearVelocity(uid, newDir * currentSpeed, body: physics);
        }
    }
}

// дружим скилл с действием: кидает по одной самонаводящейся боле в каждое живое существо рядом.
// бола сама втыкается в цель и сковывает ноги
public sealed partial class BossHomingBolasActionSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    private static readonly EntProtoId BolaProtoId = "BossHomingBola";

    // максималка дистанции поиска живых целей (в тайлах). 0 или меньше — без лимита
    private const float MaxRange = 40f;

    // кэп на бол за залп (защита от просадок при толпе)
    private const int MaxTargets = 16;

    // начальная скорость полёта болы
    private const float BolaSpeed = 11f;

    // на скок тайлов бола спавнится от босса в сторону цели. спавн в теле заставляет
    // физику расталкивать пересекающиеся коллайдеры — босса дёргает, клиент кидает его.
    // потому выносим болу за габарит
    private const float BolaSpawnOffset = 0.6f;

    public override void Initialize()
    {
        base.Initialize();

        // кнопка скилла выдаётся в BossActionsSystem (одна точка подписки на MapInitEvent)
        SubscribeLocalEvent<BossMaskOwnerComponent, BossHomingBolasActionEvent>(OnThrowBolas);
    }

    private void OnThrowBolas(Entity<BossMaskOwnerComponent> ent, ref BossHomingBolasActionEvent args)
    {
        if (args.Handled)
            return;

        var performer = ent.Owner;
        var originMap = _transform.GetMapCoordinates(performer);
        var maxRangeSq = MaxRange > 0f ? MaxRange * MaxRange : float.PositiveInfinity;

        var thrown = 0;
        var mobQuery = EntityQueryEnumerator<MobStateComponent, TransformComponent>();
        while (mobQuery.MoveNext(out var target, out _, out var targetXform))
        {
            if (thrown >= MaxTargets)
                break;

            // целимся только в живых, не в себя и не в других боссов
            if (target == performer
                || HasComp<BossMaskOwnerComponent>(target)
                || !_mobState.IsAlive(target))
            {
                continue;
            }

            var targetMap = _transform.GetMapCoordinates(target, targetXform);
            if (targetMap.MapId != originMap.MapId)
                continue;

            var toTarget = targetMap.Position - originMap.Position;
            var distSq = toTarget.LengthSquared();
            if (distSq > maxRangeSq)
                continue;

            ThrowBola(performer, originMap, target, toTarget);
            thrown++;
        }

        // даже если целей нет, залп считается применённым (уходит в кд)
        args.Handled = true;
    }

    private void ThrowBola(EntityUid performer, MapCoordinates originMap, EntityUid target, Vector2 toTarget)
    {
        var dir = toTarget.LengthSquared() > 0.0001f
            ? Vector2.Normalize(toTarget)
            : new Vector2(1f, 0f);

        // спавним болу в стороне от босса, а не в теле: иначе коллайдеры расталкивают
        // босса, клиент кидает и босс «телепортируется»
        var spawnMap = originMap.Offset(dir * BolaSpawnOffset);
        var bola = Spawn(BolaProtoId, spawnMap);

        // цель для самонаведения
        var homing = EnsureComp<BossHomingBolaComponent>(bola);
        homing.Target = target;

        // чтоб бола сковала ноги, у цели должен быть Ensnareable.
        // у гуманоидов он уже есть, но подстрахуемся для прочих живых
        EnsureComp<EnsnareableComponent>(target);

        // помечаем босса стрелком, чтоб бола первые мгновения не цепляла его самого
        if (TryComp<ProjectileComponent>(bola, out var projectile))
        {
            projectile.Shooter = performer;
            var shotEv = new ProjectileShotEvent();
            RaiseLocalEvent(bola, ref shotEv);
        }

        if (TryComp<PhysicsComponent>(bola, out var physics))
            _physics.SetLinearVelocity(bola, dir * BolaSpeed, body: physics);
    }
}

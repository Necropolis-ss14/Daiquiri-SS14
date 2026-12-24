using System.Numerics;
using Content.Shared._Daiquiri.Submarine;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server._Daiquiri.Submarine;

public sealed partial class SubmarineSpeedSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;

    public const float MaxSpeed = 15f;

    private const float BrakeAcceleration = 4f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SubmarineSpeedComponent, SubmarineSetSpeedMessage>(OnSetSpeed);
    }

    private void OnSetSpeed(Entity<SubmarineSpeedComponent> ent, ref SubmarineSetSpeedMessage args)
    {
        var value = Math.Clamp(args.Speed, 0f, MaxSpeed);

        if (MathF.Abs(ent.Comp.Speed - value) < 0.01f)
            return;

        ent.Comp.Speed = value;
        Dirty(ent.Owner, ent.Comp);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var dt = MathF.Min(frameTime, 0.1f);
        var query = EntityQueryEnumerator<SubmarineSpeedComponent, TransformComponent>();

        while (query.MoveNext(out _, out var comp, out var xform))
        {
            if (xform.GridUid is not { } grid || HasComp<FTLComponent>(grid))
                continue;

            if (!TryComp<PhysicsComponent>(grid, out var body))
                continue;

            var max = Math.Clamp(comp.Speed, 0f, MaxSpeed);
            var velocity = body.LinearVelocity;
            var speed = velocity.Length();

            if (speed <= max || speed <= 0f)
                continue;

            var newSpeed = MathF.Max(max, speed - BrakeAcceleration * dt);
            if (newSpeed >= speed)
                continue;

            _physics.SetLinearVelocity(grid, velocity / speed * newSpeed, body: body);
        }
    }
}
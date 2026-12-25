using Content.Server._Daiquiri.Masks;
using System.Numerics;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Projectiles;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Boss;

public sealed partial class BossBulletDeflectSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly SoundSpecifier ActivateSound = new SoundPathSpecifier("/Audio/Effects/sparks1.ogg");

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossBulletDeflectActionEvent>(OnActivate);
    }

    private void OnActivate(Entity<BossMaskOwnerComponent> ent, ref BossBulletDeflectActionEvent args)
    {
        if (args.Handled)
            return;

        var uid = ent.Owner;
        var comp = EnsureComp<BossBulletDeflectComponent>(uid);
        comp.Radius = 5.5f;
        comp.DeflectStrength = 45f;
        comp.ExpireTime = _timing.CurTime + TimeSpan.FromSeconds(comp.Duration);

        if (!HasComp<PointLightComponent>(uid))
        {
            var light = _light.EnsureLight(uid);
            _light.SetRadius(uid, 5.5f, light);
            _light.SetEnergy(uid, 3.5f, light);
            _light.SetColor(uid, Color.FromHex("#38BDF8"), light);
            comp.AddedLight = true;
        }

        _audio.PlayPvs(ActivateSound, uid);
        args.Handled = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var expired = new List<Entity<BossBulletDeflectComponent>>();
        var projectiles = new HashSet<Entity<ProjectileComponent>>();

        var query = EntityQueryEnumerator<BossBulletDeflectComponent, TransformComponent>();
        while (query.MoveNext(out var bossUid, out var comp, out var bossXform))
        {
            if (curTime >= comp.ExpireTime)
            {
                expired.Add((bossUid, comp));
                continue;
            }

            var bossMapPos = _transform.GetMapCoordinates(bossUid, bossXform);
            projectiles.Clear();
            // Без LookupFlags.Dynamic, чтобы ловить проджектайлы любых типов физики и сенсоров
            _lookup.GetEntitiesInRange(bossMapPos, comp.Radius, projectiles);

            foreach (var (projUid, projComp) in projectiles)
            {
                if (projComp.Shooter == bossUid)
                    continue;

                if (!TryComp<PhysicsComponent>(projUid, out var physics))
                    continue;

                var velocity = physics.LinearVelocity;
                var speed = velocity.Length();
                if (speed < 0.1f)
                    continue;

                var projWorldPos = _transform.GetWorldPosition(projUid);
                var offset = projWorldPos - bossMapPos.Position;
                var dist = offset.Length();
                if (dist < 0.05f)
                    continue;

                var radialDir = offset / dist;
                var tangent = new Vector2(-radialDir.Y, radialDir.X);

                if (Vector2.Dot(velocity, tangent) < 0f)
                    tangent = -tangent;

                var proximityFactor = Math.Clamp(1.25f - (dist / comp.Radius), 0.3f, 1.25f);
                var desiredDir = (tangent + radialDir * 0.65f).Normalized();

                var blend = Math.Clamp(comp.DeflectStrength * proximityFactor * frameTime, 0f, 1f);
                var blendedVelocity = Vector2.Lerp(velocity.Normalized(), desiredDir, blend);
                if (blendedVelocity.LengthSquared() < 0.001f)
                    continue;

                var finalVelocity = blendedVelocity.Normalized() * speed;
                _physics.SetLinearVelocity(projUid, finalVelocity, body: physics);
                _transform.SetWorldRotation(projUid, finalVelocity.ToAngle());
            }
        }

        foreach (var (bossUid, comp) in expired)
        {
            if (!Exists(bossUid) || TerminatingOrDeleted(bossUid))
                continue;

            if (comp.AddedLight)
                RemComp<PointLightComponent>(bossUid);

            RemComp<BossBulletDeflectComponent>(bossUid);
        }
    }
}

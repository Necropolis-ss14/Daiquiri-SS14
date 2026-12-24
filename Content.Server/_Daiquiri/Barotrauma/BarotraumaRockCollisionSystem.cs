using System.Collections.Generic;
using System.Numerics;
using Content.Shared._Daiquiri.Barotrauma;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Physics;
using Content.Shared.Shuttles.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Barotrauma;

public sealed partial class BarotraumaRockCollisionSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const float MinDamageSpeed = 6f;
    private const float TileBreakSpeed = 10f;
    private const float DamagePerSpeed = 1.2f;
    private const int MaxBrokenTiles = 1;
    private const float BrakeTargetSpeed = 6f;
    private const float BrakeAccel = 40f;
    private const float MaxLookahead = 8f;
    private static readonly TimeSpan ImpactCooldown = TimeSpan.FromSeconds(0.5f);

    private readonly HashSet<EntityUid> _entities = new();
    private readonly HashSet<EntityUid> _brakeEntities = new();
    private readonly HashSet<EntityUid> _tileEntities = new();
    private readonly Dictionary<EntityUid, TimeSpan> _lastImpact = new();
    private readonly Dictionary<EntityUid, Vector2> _ramVelocity = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var dt = MathF.Min(frameTime, 0.1f);
        var query = EntityQueryEnumerator<ShuttleComponent, MapGridComponent, PhysicsComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var grid, out var body, out var xform))
        {
            if (body.BodyType != BodyType.Dynamic)
                continue;

            var velocity = body.LinearVelocity;
            var speed = velocity.Length();
            if (speed < 0.01f)
                continue;

            var worldMatrix = _transform.GetWorldMatrix(xform);
            var aabb = worldMatrix.TransformBox(grid.LocalAABB);

            var braked = BrakeForRocks(xform.MapID, aabb, velocity, dt, out var approaching);
            if (braked != velocity)
                _physics.SetLinearVelocity(uid, braked, body: body);

            if (approaching)
            {
                if (!_ramVelocity.TryGetValue(uid, out var prevRam) || prevRam.LengthSquared() < velocity.LengthSquared())
                    _ramVelocity[uid] = velocity;
            }
            else
            {
                _ramVelocity.Remove(uid);
            }

            var startVelocity = braked;
            speed = startVelocity.Length();
            if (speed < 0.01f)
                continue;

            _ramVelocity.TryGetValue(uid, out var ramVelocity);

            _entities.Clear();
            _lookup.GetEntitiesIntersecting(xform.MapID, aabb, _entities, LookupFlags.Static | LookupFlags.Approximate);

            var changed = false;
            var maxImpact = 0f;
            var impactPoint = Vector2.Zero;
            var newVelocity = startVelocity;

            foreach (var ent in _entities)
            {
                if (!HasComp<BarotraumaRockComponent>(ent))
                    continue;

                var rockPos = _transform.GetWorldPosition(ent);
                var rockAabb = new Box2(rockPos - new Vector2(0.5f), rockPos + new Vector2(0.5f));
                if (!aabb.Intersects(rockAabb))
                    continue;

                if (!TryGetHullNormal(uid, grid, worldMatrix, rockPos, rockAabb, out var normal))
                    continue;

                var dot = Vector2.Dot(newVelocity, normal);
                if (dot >= 0f)
                    continue;

                newVelocity -= normal * dot;
                changed = true;

                var damageSpeed = MathF.Max(-dot, -Vector2.Dot(ramVelocity, normal));
                if (damageSpeed > maxImpact)
                {
                    maxImpact = damageSpeed;
                    impactPoint = rockPos;
                }
            }

            if (changed)
                _physics.SetLinearVelocity(uid, newVelocity, body: body);

            if (maxImpact >= MinDamageSpeed && TryImpactCooldown(uid))
            {
                DamageShuttle(uid, grid, impactPoint, maxImpact);
                _ramVelocity.Remove(uid);
            }
        }
    }

    private bool TryGetHullNormal(EntityUid uid, MapGridComponent grid, Matrix3x2 worldMatrix, Vector2 rockPos, Box2 rockAabb, out Vector2 normal)
    {
        normal = default;

        if (!Matrix3x2.Invert(worldMatrix, out var inv))
            return false;

        var local = Vector2.Transform(rockPos, inv);
        var baseX = (int)MathF.Floor(local.X);
        var baseY = (int)MathF.Floor(local.Y);

        var bestDist = float.MaxValue;
        var bestCenter = Vector2.Zero;
        var found = false;

        for (var dx = -2; dx <= 2; dx++)
        {
            for (var dy = -2; dy <= 2; dy++)
            {
                var tile = new Vector2i(baseX + dx, baseY + dy);
                if (!_map.TryGetTileRef(uid, grid, tile, out var tileRef) || tileRef.Tile.IsEmpty)
                    continue;

                var tileLocal = new Box2(tile.X, tile.Y, tile.X + 1f, tile.Y + 1f);
                var tileWorld = worldMatrix.TransformBox(tileLocal);
                if (!tileWorld.Enlarged(0.05f).Intersects(rockAabb))
                    continue;

                var center = Vector2.Transform(new Vector2(tile.X + 0.5f, tile.Y + 0.5f), worldMatrix);
                var dist = (center - rockPos).LengthSquared();
                if (dist >= bestDist)
                    continue;

                bestDist = dist;
                bestCenter = center;
                found = true;
            }
        }

        if (!found)
            return false;

        var toHull = bestCenter - rockPos;
        if (toHull.LengthSquared() < 0.0001f)
            return false;

        normal = Vector2.Normalize(toHull);
        return true;
    }

    private Vector2 BrakeForRocks(MapId mapId, Box2 aabb, Vector2 velocity, float dt, out bool approaching)
    {
        approaching = false;

        var speed = velocity.Length();
        if (speed < 0.01f)
            return velocity;

        var dir = velocity / speed;
        var perp = new Vector2(-dir.Y, dir.X);
        var half = new Vector2((aabb.Right - aabb.Left) * 0.5f, (aabb.Top - aabb.Bottom) * 0.5f);
        var frontExtent = MathF.Abs(half.X * dir.X) + MathF.Abs(half.Y * dir.Y);
        var latExtent = MathF.Abs(half.X * perp.X) + MathF.Abs(half.Y * perp.Y);

        var lookahead = (speed * speed - BrakeTargetSpeed * BrakeTargetSpeed) / (2f * BrakeAccel);
        lookahead = Math.Clamp(lookahead, 2f, MaxLookahead);
        var expanded = aabb.Enlarged(lookahead);

        _brakeEntities.Clear();
        _lookup.GetEntitiesIntersecting(mapId, expanded, _brakeEntities, LookupFlags.Static | LookupFlags.Approximate);

        var targetSpeed = speed;

        foreach (var ent in _brakeEntities)
        {
            if (!HasComp<BarotraumaRockComponent>(ent))
                continue;

            var rel = _transform.GetWorldPosition(ent) - aabb.Center;
            var ahead = Vector2.Dot(rel, dir);
            if (ahead <= 0f)
                continue;

            var lateral = MathF.Abs(Vector2.Dot(rel, perp));
            if (lateral > latExtent + 0.75f)
                continue;

            var gap = ahead - frontExtent - 0.5f;
            if (gap > lookahead)
                continue;

            approaching = true;

            if (gap < 0f)
                gap = 0f;

            var allowed = MathF.Sqrt(BrakeTargetSpeed * BrakeTargetSpeed + 2f * BrakeAccel * gap);
            if (allowed < targetSpeed)
                targetSpeed = allowed;
        }

        if (speed <= BrakeTargetSpeed || targetSpeed >= speed)
            return velocity;

        var newSpeed = MathF.Max(targetSpeed, speed - BrakeAccel * dt);
        return dir * newSpeed;
    }

    private bool TryImpactCooldown(EntityUid uid)
    {
        if (_lastImpact.TryGetValue(uid, out var last) && _timing.CurTime < last + ImpactCooldown)
            return false;

        _lastImpact[uid] = _timing.CurTime;
        return true;
    }

    private void DamageShuttle(EntityUid uid, MapGridComponent grid, Vector2 worldPoint, float impactSpeed)
    {
        var centerTile = _map.WorldToTile(uid, grid, worldPoint);
        var severity = impactSpeed - MinDamageSpeed;
        var radius = Math.Clamp(severity * 0.3f + 1.5f, 1.5f, 2.5f);
        var canBreakTiles = impactSpeed >= TileBreakSpeed;

        var damageSpec = new DamageSpecifier
        {
            DamageDict =
            {
                ["Blunt"] = severity * DamagePerSpeed,
                ["Structural"] = severity * DamagePerSpeed * 0.5f,
            },
        };

        var brokenTiles = new List<(Vector2i, Tile)>();

        foreach (var tileRef in _map.GetLocalTilesIntersecting(uid, grid, new Circle(centerTile, radius)))
        {
            var tile = tileRef.GridIndices;

            _tileEntities.Clear();
            _lookup.GetLocalEntitiesIntersecting(uid, tile, _tileEntities, gridComp: grid);

            var blockTile = false;
            foreach (var ent in _tileEntities)
            {
                if (TryComp<DamageableComponent>(ent, out var damageable))
                    _damage.ChangeDamage((ent, damageable), damageSpec);

                if (TerminatingOrDeleted(ent) || EntityManager.IsQueuedForDeletion(ent))
                    continue;

                if (TryComp<PhysicsComponent>(ent, out var entBody)
                    && (entBody.BodyType & BodyType.Static) != 0
                    && (entBody.CollisionLayer & (int)CollisionGroup.Impassable) != 0)
                {
                    blockTile = true;
                }
            }

            if (canBreakTiles && !blockTile && brokenTiles.Count < MaxBrokenTiles)
                brokenTiles.Add((tile, Tile.Empty));
        }

        if (brokenTiles.Count > 0)
            _map.SetTiles(uid, grid, brokenTiles);

        Spawn("EffectSparks", _map.GridTileToLocal(uid, grid, centerTile));

        Log.Info($"Barotrauma impact: {ToPrettyString(uid)} hit rock at {impactSpeed:0.0} m/s, broke {brokenTiles.Count} tiles at {centerTile}");
    }
}

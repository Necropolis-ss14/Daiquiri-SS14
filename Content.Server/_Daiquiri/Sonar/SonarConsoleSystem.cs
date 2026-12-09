using System.Numerics;
using Content.Shared._Daiquiri.Sonar;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Sonar;

public sealed partial class SonarConsoleSystem : EntitySystem
{
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly TimeSpan ActiveInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan IdleInterval = TimeSpan.FromSeconds(10);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SonarConsoleComponent, ComponentStartup>(OnStartup);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = AllEntityQuery<SonarConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
            UpdateState(uid, comp);
    }

    private void OnStartup(Entity<SonarConsoleComponent> ent, ref ComponentStartup args) => UpdateState(ent.Owner, ent.Comp);

    private void UpdateState(EntityUid uid, SonarConsoleComponent comp)
    {
        if (!_ui.HasUi(uid, SonarConsoleUiKey.Key))
            return;

        var idle = comp.LastInterfaceUpdateTime + IdleInterval < _timing.CurTime;
        var active = comp.LastInterfaceUpdateTime + ActiveInterval < _timing.CurTime &&
                     _ui.IsUiOpen(uid, SonarConsoleUiKey.Key);
        if (!idle && !active)
            return;

        comp.LastInterfaceUpdateTime = _timing.CurTime;

        var xform = Transform(uid);
        var onGrid = xform.ParentUid == xform.GridUid;

        EntityCoordinates? coordinates;
        Angle? angle;

        if (comp.FollowEntity)
        {
            coordinates = new EntityCoordinates(uid, Vector2.Zero);
            angle = Angle.Zero;
        }
        else if (onGrid)
        {
            coordinates = xform.Coordinates;
            angle = xform.LocalRotation;
        }
        else if (xform.MapUid is { } mapUid)
        {
            coordinates = new EntityCoordinates(mapUid, _transform.GetWorldPosition(xform));
            angle = _transform.GetWorldRotation(xform);
        }
        else
        {
            coordinates = null;
            angle = null;
        }

        var state = new SonarInterfaceState(
            comp.MaxRange,
            coordinates == null ? null : GetNetCoordinates(coordinates.Value),
            angle);

        var consoleMapCoords = _transform.GetMapCoordinates(uid);
        var maxRangeSq = comp.MaxRange * comp.MaxRange;
        var contacts = AllEntityQuery<SonarTrackableComponent, TransformComponent>();

        while (contacts.MoveNext(out var contactUid, out var trackable, out var contactXform))
        {
            if (contactXform.MapID != consoleMapCoords.MapId)
                continue;

            var mapCoords = _transform.GetMapCoordinates(contactUid, contactXform);
            if ((mapCoords.Position - consoleMapCoords.Position).LengthSquared() > maxRangeSq)
                continue;

            var name = Name(contactUid);
            state.Contacts.Add(new SonarContactData(
                GetNetCoordinates(contactXform.Coordinates),
                name,
                trackable.Label,
                trackable.Color,
                trackable.Scale,
                SonarContactKind.Object));
        }

        var mobs = AllEntityQuery<MobStateComponent, TransformComponent>();
        while (mobs.MoveNext(out var mobUid, out var mobState, out var mobXform))
        {
            if (mobState.CurrentState == MobState.Dead || HasComp<SonarTrackableComponent>(mobUid))
                continue;

            if (mobXform.MapID != consoleMapCoords.MapId)
                continue;

            var mobCoords = _transform.GetMapCoordinates(mobUid, mobXform);
            if ((mobCoords.Position - consoleMapCoords.Position).LengthSquared() > maxRangeSq)
                continue;

            state.Contacts.Add(new SonarContactData(
                GetNetCoordinates(mobXform.Coordinates),
                Name(mobUid),
                string.Empty,
                Color.FromHex("#FF5A5A"),
                0.8f,
                SonarContactKind.Mob));
        }

        if (xform.MapUid is { } gridMapUid)
        {
            var grids = AllEntityQuery<MapGridComponent, TransformComponent>();
            while (grids.MoveNext(out var gridUid, out var grid, out var gridXform))
            {
                if (gridXform.MapID != consoleMapCoords.MapId || HasComp<MapComponent>(gridUid))
                    continue;

                var worldMatrix = _transform.GetWorldMatrix(gridXform);
                var aabb = worldMatrix.TransformBox(grid.LocalAABB);
                var closest = Vector2.Clamp(consoleMapCoords.Position, aabb.BottomLeft, aabb.TopRight);
                if ((closest - consoleMapCoords.Position).LengthSquared() > maxRangeSq)
                    continue;

                var half = new Vector2(aabb.Width, aabb.Height) / 2f;
                var center = new EntityCoordinates(gridMapUid, aabb.Center);

                state.Contacts.Add(new SonarContactData(
                    GetNetCoordinates(center),
                    Name(gridUid),
                    string.Empty,
                    Color.FromHex("#8FE6B0"),
                    1f,
                    SonarContactKind.Grid,
                    half));
            }
        }

        _ui.SetUiState(uid, SonarConsoleUiKey.Key, new SonarBoundUserInterfaceState(state));
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Client._Daiquiri.Sonar;
using Content.Client.Shuttles.UI;
using Content.Shared._Daiquiri.Sonar;
using Content.Shared.Parallax.Biomes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Noise;

namespace Content.Client._Daiquiri.Sonar.UI;

public sealed partial class SonarNavControl : BaseShuttleControl
{
    private static readonly Color GridColor = Color.FromHex("#1E4B7A").WithAlpha(0.35f);
    private static readonly Color RingColor = Color.FromHex("#2F7FD1").WithAlpha(0.25f);
    private static readonly Color TextColor = Color.FromHex("#9BD8FF");
    private static readonly Color SelfColor = Color.FromHex("#4DA6FF");
    private static readonly Color SonarBackingColor = Color.FromHex("#06131F");

    private readonly SharedTransformSystem _transform;
    private readonly SharedMapSystem _maps;
    private readonly SharedBiomeSystem _biomes;

    [Dependency] private ITileDefinitionManager _tileDefs = default!;

    private EntityCoordinates? _coordinates;
    private List<SonarContactData> _contacts = new();

    public bool ShowEnemies { get; set; } = true;
    public bool ShowRocks { get; set; } = true;
    public bool ShowGrids { get; set; } = true;

    private readonly List<Vector2> _terrain = new();
    private readonly Dictionary<int, FastNoiseLite> _terrainNoise = new();
    private MapId _terrainMap = MapId.Nullspace;
    private Vector2 _terrainOrigin;
    private float _terrainRange;
    private float _terrainCell;

    public SonarNavControl() : base(64f, 2048f, 1024f)
    {
        RobustXamlLoader.Load(this);
        _transform = EntManager.System<SharedTransformSystem>();
        _maps = EntManager.System<SharedMapSystem>();
        _biomes = EntManager.System<SharedBiomeSystem>();
    }

    public void UpdateState(SonarInterfaceState state)
    {
        _coordinates = EntManager.GetCoordinates(state.Coordinates);
        _contacts = state.Contacts;

        WorldMaxRange = state.MaxRange;
        if (WorldMaxRange < WorldRange)
            ActualRadarRange = WorldMaxRange;
        if (WorldMaxRange < WorldMinRange)
            WorldMinRange = WorldMaxRange;

        ActualRadarRange = Math.Clamp(ActualRadarRange, WorldMinRange, WorldMaxRange);

        RebuildTerrain();
    }

    private void RebuildTerrain()
    {
        if (_coordinates == null)
        {
            _terrain.Clear();
            return;
        }

        var mapCoords = _transform.ToMapCoordinates(_coordinates.Value);
        var cell = MathF.Max(6f, WorldRange / 48f);

        if (_terrainMap == mapCoords.MapId
            && (mapCoords.Position - _terrainOrigin).LengthSquared() <= cell * cell
            && MathF.Abs(WorldRange - _terrainRange) <= MathF.Max(4f, WorldRange * 0.2f))
        {
            return;
        }

        if (_terrainMap != mapCoords.MapId)
            _terrainNoise.Clear();

        _terrainMap = mapCoords.MapId;
        _terrainOrigin = mapCoords.Position;
        _terrainRange = WorldRange;
        _terrainCell = cell;

        SonarTerrainRenderer.Build(
            EntManager,
            _maps,
            _biomes,
            _tileDefs,
            _terrainMap,
            _terrainOrigin,
            WorldRange,
            cell,
            _terrain,
            _terrainNoise);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        handle.DrawRect(PixelSizeBox, SonarBackingColor);
        DrawSonarGrid(handle);

        if (_coordinates == null)
            return;

        var consoleMapCoords = _transform.ToMapCoordinates(_coordinates.Value);
        var worldOffset = new Vector2(-consoleMapCoords.Position.X, consoleMapCoords.Position.Y);
        var origin = ScalePosition(worldOffset);

        if (ShowRocks)
        {
            SonarTerrainRenderer.Draw(
                handle,
                _terrain,
                MathF.Max(1.5f, _terrainCell * MinimapScale * 0.5f),
                position => MidPointVector + new Vector2(
                    (position.X - consoleMapCoords.Position.X) * MinimapScale,
                    -(position.Y - consoleMapCoords.Position.Y) * MinimapScale));
        }

        handle.DrawPrimitives(
            DrawPrimitiveTopology.TriangleFan,
            new[]
            {
                origin + new Vector2(0f, -4f),
                origin + new Vector2(3f, 3f),
                origin + new Vector2(-3f, 3f),
            },
            SelfColor);

        var rangeSq = WorldRange * WorldRange;

        foreach (var contact in _contacts)
        {
            if (contact.Kind == SonarContactKind.Mob && !ShowEnemies)
                continue;

            if (contact.Kind == SonarContactKind.Grid && !ShowGrids)
                continue;

            var mapCoords = _transform.ToMapCoordinates(EntManager.GetCoordinates(contact.Coordinates));
            if (mapCoords.MapId != consoleMapCoords.MapId)
                continue;

            var delta = mapCoords.Position - consoleMapCoords.Position;
            if (delta.LengthSquared() > rangeSq)
                continue;

            var color = contact.Color;

            if (contact.Kind == SonarContactKind.Grid)
            {
                var half = contact.Size == Vector2.Zero ? new Vector2(1f) : contact.Size;
                var bottomLeft = mapCoords.Position - half;
                var topRight = mapCoords.Position + half;
                var screenBl = MidPointVector + new Vector2(
                    (bottomLeft.X - consoleMapCoords.Position.X) * MinimapScale,
                    -(bottomLeft.Y - consoleMapCoords.Position.Y) * MinimapScale);
                var screenTr = MidPointVector + new Vector2(
                    (topRight.X - consoleMapCoords.Position.X) * MinimapScale,
                    -(topRight.Y - consoleMapCoords.Position.Y) * MinimapScale);
                var box = new UIBox2(screenBl, screenTr);
                handle.DrawRect(box, color.WithAlpha(0.15f), true);
                handle.DrawRect(box, color, false);
                continue;
            }

            var screen = MidPointVector + new Vector2(delta.X * MinimapScale, -delta.Y * MinimapScale);

            handle.DrawCircle(screen, 4f * contact.Scale, color, true);
            handle.DrawCircle(screen, 7f * contact.Scale, color.WithAlpha(0.35f), false);

            var label = string.IsNullOrEmpty(contact.Label) ? contact.Name : contact.Label;
            var distance = delta.Length();
            var text = $"{label} ({distance:0})";
            var size = handle.GetDimensions(Font, text, 0.8f);
            handle.DrawString(Font, screen + new Vector2(8f, -size.Y / 2f), text, 0.8f, TextColor);
        }
    }

    private void DrawSonarGrid(DrawingHandleScreen handle)
    {
        var origin = ScalePosition(Vector2.Zero);

        for (var radius = 64f; radius <= WorldRange; radius *= 2f)
        {
            var scaled = radius * MinimapScale;
            if (scaled > ScaledMinimapRadius * 1.5f)
                break;

            handle.DrawCircle(origin, scaled, RingColor, false);
        }

        const int spokes = 8;
        for (var i = 0; i < spokes; i++)
        {
            Angle angle = (Math.PI / spokes) * i;
            var extent = angle.ToVec() * ScaledMinimapRadius;
            handle.DrawLine(origin - extent, origin + extent, GridColor);
        }
    }
}
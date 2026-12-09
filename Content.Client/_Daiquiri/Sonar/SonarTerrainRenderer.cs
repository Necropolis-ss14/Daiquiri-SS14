using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Shared.Maps;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Parallax.Biomes.Layers;
using Robust.Client.Graphics;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Noise;
using Robust.Shared.Prototypes;

namespace Content.Client._Daiquiri.Sonar;

public static class SonarTerrainRenderer
{
    public static readonly Color TerrainColor = Color.FromHex("#3E7C99");

    public static void Build(
        IEntityManager entMan,
        SharedMapSystem maps,
        SharedBiomeSystem biomes,
        ITileDefinitionManager tileDefs,
        MapId mapId,
        Vector2 origin,
        float worldRange,
        float cellSize,
        List<Vector2> output,
        Dictionary<int, FastNoiseLite> noiseCache)
    {
        output.Clear();

        var mapUid = maps.GetMapOrInvalid(mapId);
        if (!mapUid.IsValid())
            return;

        if (!entMan.TryGetComponent<BiomeComponent>(mapUid, out var biome))
            return;

        if (!entMan.TryGetComponent<MapGridComponent>(mapUid, out var grid))
            return;

        if (biome.Layers.Count == 0)
            return;

        var hasEntityLayer = false;
        ITileDefinition? tileDef = null;

        foreach (var layer in biome.Layers)
        {
            switch (layer)
            {
                case BiomeEntityLayer:
                    hasEntityLayer = true;
                    break;
                case BiomeTileLayer tileLayer:
                    tileDef ??= tileDefs[tileLayer.Tile.Id];
                    break;
            }
        }

        if (!hasEntityLayer || tileDef == null)
            return;

        var tile = new Tile(tileDef.TileId);
        var gridEntity = (mapUid, grid);
        var half = (int) MathF.Ceiling(worldRange / cellSize);
        var rangeSq = worldRange * worldRange;

        for (var x = -half; x <= half; x++)
        {
            for (var y = -half; y <= half; y++)
            {
                var local = new Vector2(x * cellSize, y * cellSize);
                if (local.LengthSquared() > rangeSq)
                    continue;

                var world = origin + local;
                var indices = maps.WorldToTile(mapUid, grid, world);

                if (biomes.TryGetEntity(indices, biome.Layers, tile, biome.Seed, gridEntity, out _, noiseCache))
                    output.Add(world);
            }
        }
    }

    public static void Draw(
        DrawingHandleScreen handle,
        List<Vector2> cells,
        float markSize,
        Func<Vector2, Vector2> toScreen)
    {
        foreach (var world in cells)
        {
            var center = toScreen(world);
            var min = center - new Vector2(markSize, markSize);
            var max = center + new Vector2(markSize, markSize);
            handle.DrawRect(new UIBox2(min, max), TerrainColor);
        }
    }
}
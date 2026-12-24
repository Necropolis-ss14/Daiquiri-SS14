// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._Daiquiri.Harpy.Flight.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._Daiquiri.Harpy.Flight;

/// <summary>
/// Handles offsetting an entity while flying
/// </summary>
public sealed partial class FlyingVisualizerSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const float LayerOffsetScale = 16f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<FlightVisualsComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnShutdown(EntityUid uid, FlightVisualsComponent comp, ComponentShutdown args)
    {
        if (!comp.AnimateLayer || string.IsNullOrEmpty(comp.TargetLayer) || !TryComp<SpriteComponent>(uid, out var sprite))
            return;

        for (var i = 0; i < sprite.LayerData.Count; i++)
        {
            if (MatchesLayer(sprite.LayerData[i], comp.TargetLayer))
                _sprite.LayerSetOffset((uid, sprite), i, Vector2.Zero);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<FlightVisualsComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var comp, out var sprite))
        {
            if (!comp.AnimateLayer || string.IsNullOrEmpty(comp.TargetLayer))
                continue;

            var verticalOffset = (MathF.Sin((float)_timing.CurTime.TotalSeconds * comp.Speed) + comp.Offset)
                * comp.Multiplier * LayerOffsetScale;

            for (var i = 0; i < sprite.LayerData.Count; i++)
            {
                if (!MatchesLayer(sprite.LayerData[i], comp.TargetLayer))
                    continue;

                _sprite.LayerSetOffset((uid, sprite), i, new Vector2(0f, verticalOffset));
            }
        }
    }

    private static bool MatchesLayer(ISpriteLayer layer, string targetLayer)
    {
        var rsi = layer.ActualRsi;
        if (rsi == null)
            return false;

        return PathMatches(rsi.Path.ToString(), targetLayer);
    }

    private static bool PathMatches(string layerPath, string targetLayer)
    {
        layerPath = layerPath.Replace('\\', '/').TrimStart('/');
        targetLayer = targetLayer.Replace('\\', '/').TrimStart('/');

        if (layerPath.Equals(targetLayer, StringComparison.OrdinalIgnoreCase))
            return true;

        const string textures = "Textures/";
        if (layerPath.StartsWith(textures, StringComparison.OrdinalIgnoreCase))
            layerPath = layerPath[textures.Length..];
        if (targetLayer.StartsWith(textures, StringComparison.OrdinalIgnoreCase))
            targetLayer = targetLayer[textures.Length..];

        return layerPath.Equals(targetLayer, StringComparison.OrdinalIgnoreCase);
    }
}

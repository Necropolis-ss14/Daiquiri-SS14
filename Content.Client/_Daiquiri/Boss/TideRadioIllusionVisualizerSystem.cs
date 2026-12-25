using System.Linq;
using Content.Client._Starlight.Humanoid;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Humanoid;
using Robust.Client.GameObjects;
using Robust.Client.Player;
using Robust.Shared.Maths;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Daiquiri.Boss;

public sealed partial class TideRadioIllusionVisualizerSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private HumanoidAppearanceSystem _humanoid = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const string FakeJumpsuitKey = "tide_fake_jumpsuit";
    private const string FakeShoesKey = "tide_fake_shoes";
    private const string FakeGlovesKey = "tide_fake_gloves";
    private const string FakeVestKey = "tide_fake_vest";
    private const string FakeMaskKey = "tide_fake_mask";
    private const string FakeHeadKey = "tide_fake_head";

    private static readonly string[] FakeKeys =
    {
        FakeJumpsuitKey, FakeShoesKey, FakeGlovesKey, FakeVestKey, FakeMaskKey, FakeHeadKey
    };

    private TimeSpan _nextTick;
    private readonly HashSet<EntityUid> _disguised = new();
    private readonly HashSet<EntityUid> _current = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextTick)
            return;

        _nextTick = _timing.CurTime + TimeSpan.FromSeconds(0.5);

        var local = _player.LocalEntity;
        var active = local != null && HasComp<TideRadioIllusionComponent>(local.Value);

        if (!active && _disguised.Count == 0)
            return;

        _current.Clear();

        if (active && local != null)
        {
            var pos = _transform.GetMapCoordinates(local.Value);
            foreach (var ent in _lookup.GetEntitiesInRange<HumanoidAppearanceComponent>(pos, 16f, LookupFlags.Dynamic))
            {
                _current.Add(ent.Owner);
                if (TryComp<SpriteComponent>(ent.Owner, out var sprite))
                    ApplyTideLook((ent.Owner, sprite));
            }
        }

        foreach (var uid in _disguised)
        {
            if (_current.Contains(uid))
                continue;

            if (TryComp<HumanoidAppearanceComponent>(uid, out var hum) && TryComp<SpriteComponent>(uid, out var sprite))
                RestoreLook((uid, hum, sprite));
        }

        _disguised.Clear();
        foreach (var uid in _current)
            _disguised.Add(uid);
    }

    private void ApplyTideLook(Entity<SpriteComponent> ent)
    {
        var startIdx = int.MaxValue;
        foreach (var anchor in new[] { "jumpsuit", "shoes", "outerClothing", "head", "mask", "eyes", "ears", "neck", "back", "belt", "gloves", "id", "suitstorage" })
        {
            if (_sprite.LayerMapTryGet(ent.AsNullable(), anchor, out var idx, false) && idx < startIdx)
                startIdx = idx;
        }

        var keep = new HashSet<int>();
        foreach (var key in FakeKeys.Concat(new[] { "r_hand", "l_hand" }))
        {
            if (_sprite.LayerMapTryGet(ent.AsNullable(), key, out var idx, false))
                keep.Add(idx);
        }

        if (startIdx != int.MaxValue)
        {
            var total = ent.Comp.AllLayers.Count();
            for (var i = startIdx; i < total; i++)
            {
                if (!keep.Contains(i))
                    _sprite.LayerSetVisible(ent.AsNullable(), i, false);
            }
        }

        EnsureFakeLayer(ent, FakeJumpsuitKey, "Clothing/Uniforms/Jumpsuit/color.rsi", "equipped-INNERCLOTHING", Color.FromHex("#808080"));
        EnsureFakeLayer(ent, FakeShoesKey, "Clothing/Shoes/Boots/workboots.rsi", "equipped-FEET", null);
        EnsureFakeLayer(ent, FakeGlovesKey, "Clothing/Hands/Gloves/fingerlessinsuls.rsi", "equipped-HAND", null);
        EnsureFakeLayer(ent, FakeVestKey, "Clothing/OuterClothing/Vests/vest.rsi", "equipped-OUTERCLOTHING", null);
        EnsureFakeLayer(ent, FakeMaskKey, "Clothing/Mask/gas.rsi", "equipped-MASK", null);
        EnsureFakeLayer(ent, FakeHeadKey, "Clothing/Head/Welding/welding.rsi", "up-equipped-HELMET", null);
    }

    private void EnsureFakeLayer(Entity<SpriteComponent> ent, string key, string rsiPath, string state, Color? color)
    {
        if (!_sprite.LayerMapTryGet(ent.AsNullable(), key, out var idx, false))
        {
            var spec = new SpriteSpecifier.Rsi(new ResPath(rsiPath), state);
            idx = _sprite.AddLayer(ent.AsNullable(), spec);
            _sprite.LayerMapSet(ent.AsNullable(), key, idx);
        }

        if (color != null)
            _sprite.LayerSetColor(ent.AsNullable(), idx, color.Value);

        _sprite.LayerSetVisible(ent.AsNullable(), idx, true);
    }

    private void RestoreLook(Entity<HumanoidAppearanceComponent, SpriteComponent> ent)
    {
        foreach (var key in FakeKeys)
        {
            if (_sprite.LayerMapTryGet((ent.Owner, ent.Comp2), key, out var idx, false))
                _sprite.RemoveLayer((ent.Owner, ent.Comp2), idx);
        }

        var total = ent.Comp2.AllLayers.Count();
        for (var i = 0; i < total; i++)
        {
            _sprite.LayerSetVisible((ent.Owner, ent.Comp2), i, true);
        }

        _humanoid.UpdateSprite(ent);

        if (TryComp<AppearanceComponent>(ent.Owner, out var appearance))
            _appearance.QueueUpdate(ent.Owner, appearance);
    }
}
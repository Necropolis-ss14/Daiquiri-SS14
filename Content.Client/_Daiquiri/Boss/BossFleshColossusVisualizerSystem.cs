using System.Numerics;
using Content.Shared._Daiquiri.Boss;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._Daiquiri.Boss;

public sealed partial class BossFleshColossusVisualizerSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const float WobbleAmplitude = 0.03f;
    private const float WobbleSpeed = 3.5f;
    private const float PhaseStep = 0.9f;

    private const float PunchDistance = 0.45f;
    private const float PunchDuration = 0.25f;

    private readonly Dictionary<EntityUid, PunchState> _punches = new();

    private struct PunchState
    {
        public int Arm;
        public TimeSpan End;
    }

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<BossColossusPunchEvent>(OnPunch);
        SubscribeLocalEvent<BossFleshColossusPartComponent, ComponentShutdown>(OnPartShutdown);
    }

    private void OnPunch(BossColossusPunchEvent ev)
    {
        var boss = GetEntity(ev.Boss);
        _punches[boss] = new PunchState
        {
            Arm = ev.Arm,
            End = _timing.CurTime + TimeSpan.FromSeconds(PunchDuration),
        };
    }

    private void OnPartShutdown(EntityUid uid, BossFleshColossusPartComponent component, ComponentShutdown args)
    {
        if (TryComp<SpriteComponent>(uid, out var sprite))
            _sprite.SetOffset((uid, sprite), Vector2.Zero);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var curTime = _timing.CurTime;
        var time = (float)curTime.TotalSeconds;

        var query = EntityQueryEnumerator<BossFleshColossusPartComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var part, out var sprite))
        {
            if (!part.Attached)
                continue;

            var boss = GetEntity(part.Boss);
            if (!Exists(boss) || !TryComp<BossFleshColossusComponent>(boss, out var colossus) || !colossus.Active)
                continue;

            if (!TryComp<SpriteComponent>(boss, out var bossSprite))
                continue;

            var cardinalDir = Transform(boss).LocalRotation.GetCardinalDir();
            

            var (baseOffset, depthDelta) = GetSlotConfig(colossus, cardinalDir, part.Slot);

            var wobble = MathF.Sin(time * WobbleSpeed + part.Slot * PhaseStep) * WobbleAmplitude;
            var animOffset = part.Slot >= 2
                ? new Vector2(0f, wobble)
                : new Vector2(wobble * 0.5f, wobble);

            if (_punches.TryGetValue(boss, out var punch))
            {
                if (curTime < punch.End)
                {
                    if (part.Slot == punch.Arm)
                    {
                        var remaining = (float)((punch.End - curTime).TotalSeconds / PunchDuration);
                        var ease = MathF.Sin(Math.Clamp(remaining, 0f, 1f) * MathF.PI);
                        var punchDir = cardinalDir.ToVec();
                        animOffset += punchDir * (PunchDistance * ease);
                    }
                }
                else
                {
                    _punches.Remove(boss);
                }
            }

            _sprite.SetOffset((uid, sprite), baseOffset + animOffset);
            _sprite.SetDrawDepth((uid, sprite), bossSprite.DrawDepth + depthDelta);
        }
    }

    private static (Vector2 Offset, int DepthDelta) GetSlotConfig(BossFleshColossusComponent c, Direction dir, int slot)
    {
        return dir switch
        {
            Direction.North => slot switch
            {
                0 => (c.NorthSlot0Offset, c.NorthSlot0Depth),
                1 => (c.NorthSlot1Offset, c.NorthSlot1Depth),
                2 => (c.NorthSlot2Offset, c.NorthSlot2Depth),
                _ => (c.NorthSlot3Offset, c.NorthSlot3Depth),
            },
            Direction.West => slot switch
            {
                0 => (c.WestSlot0Offset, c.WestSlot0Depth),
                1 => (c.WestSlot1Offset, c.WestSlot1Depth),
                2 => (c.WestSlot2Offset, c.WestSlot2Depth),
                _ => (c.WestSlot3Offset, c.WestSlot3Depth),
            },
            Direction.East => slot switch
            {
                0 => (c.EastSlot0Offset, c.EastSlot0Depth),
                1 => (c.EastSlot1Offset, c.EastSlot1Depth),
                2 => (c.EastSlot2Offset, c.EastSlot2Depth),
                _ => (c.EastSlot3Offset, c.EastSlot3Depth),
            },
            _ => slot switch
            {
                0 => (c.SouthSlot0Offset, c.SouthSlot0Depth),
                1 => (c.SouthSlot1Offset, c.SouthSlot1Depth),
                2 => (c.SouthSlot2Offset, c.SouthSlot2Depth),
                _ => (c.SouthSlot3Offset, c.SouthSlot3Depth),
            },
        };
    }
}

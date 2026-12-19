using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Client.Resources;
using Content.Shared.Input;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.IoC;
using Robust.Shared.Maths;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using Color = Robust.Shared.Maths.Color;

namespace Content.Client._Daiquiri.Flappy;

public sealed class FlappyPopup : Control
{
    public int GameId { get; }

    private readonly FlappyBoardControl _board;
    private readonly Label _timeLeftText;
    private readonly ProgressBar _timeBar;

    public FlappyPopup(int gameId, float durationSeconds, float startDelaySeconds, Action<int, bool> onScore)
    {
        GameId = gameId;
        MinWidth = 300;
        MaxWidth = 500;

        AddChild(new PanelContainer
        {
            StyleClasses = { "BackgroundPanel" },
        });

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(4),
        };
        AddChild(root);

        root.AddChild(new Label
        {
            Text = Loc.GetString("flappy-window-title"),
        });

        _board = new FlappyBoardControl(durationSeconds, startDelaySeconds, onScore)
        {
            MinSize = new Vector2(288, 360),
            HorizontalExpand = true,
            CanKeyboardFocus = true,
            KeyboardFocusOnClick = true,
            MouseFilter = MouseFilterMode.Stop,
            RectClipContent = true,
        };
        root.AddChild(_board);

        var timeRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
        };
        _timeBar = new ProgressBar
        {
            Margin = new Thickness(4),
            HorizontalExpand = true,
            MinValue = 0,
            MaxValue = 1,
        };
        _timeLeftText = new Label();
        timeRow.AddChild(_timeBar);
        timeRow.AddChild(_timeLeftText);
        root.AddChild(timeRow);
    }

    public void FocusBoard()
    {
        _board.GrabKeyboardFocus();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        _timeBar.Value = _board.Progress;
        var seconds = _board.Finished ? 0f : _board.CountdownActive ? _board.Duration : _board.TimeLeft;
        var totalSeconds = (int) Math.Ceiling(Math.Max(0f, seconds));
        _timeLeftText.Text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}

public sealed class FlappyBoardControl : Control
{
    private const float Gravity = 1150f;
    private const float FlapVelocity = -345f;
    private const float PipeSpeed = 125f;
    private const float PipeWidth = 52f;
    private const float PipeCapHeight = 26f;
    private const float PipeCapOverhang = 4f;
    private const float PipeGap = 100f;
    private const float PipeSpacing = 170f;
    private const float GroundHeight = 72f;
    private const float BirdHalfWidth = 14f;
    private const float BirdHalfHeight = 10f;

    private static readonly Color SkyTop = Color.FromHex("#4EC0CA");
    private static readonly Color SkyBottom = Color.FromHex("#A6E7E8");
    private static readonly Color CloudColor = Color.FromHex("#FFFFFF");
    private static readonly Color CityColor = Color.FromHex("#96DDD4");
    private static readonly Color CityShade = Color.FromHex("#84D2C9");
    private static readonly Color CityWindow = Color.FromHex("#B9EEE6");
    private static readonly Color BushLight = Color.FromHex("#7BCB3E");
    private static readonly Color BushDark = Color.FromHex("#67B534");
    private static readonly Color GroundDirt = Color.FromHex("#DED895");
    private static readonly Color GroundStripe = Color.FromHex("#D2C67F");
    private static readonly Color GroundGrass = Color.FromHex("#73BF2E");
    private static readonly Color GroundGrassLight = Color.FromHex("#9EE05A");
    private static readonly Color GroundGrassDark = Color.FromHex("#558B2F");
    private static readonly Color PipeOutline = Color.FromHex("#2E5E1F");
    private static readonly Color PipeMain = Color.FromHex("#73BF2E");
    private static readonly Color PipeHighlight = Color.FromHex("#A8E05F");
    private static readonly Color PipeShadow = Color.FromHex("#4F8F27");
    private static readonly Color PipeBand = Color.FromHex("#62AA27");
    private static readonly Color BirdOutline = Color.FromHex("#1F1F1F");
    private static readonly Color BirdYellow = Color.FromHex("#F8D347");
    private static readonly Color BirdLight = Color.FromHex("#FFE873");
    private static readonly Color BirdShade = Color.FromHex("#E0A91A");
    private static readonly Color WingColor = Color.FromHex("#F5B82E");
    private static readonly Color WingLight = Color.FromHex("#FFD25A");
    private static readonly Color BeakOrange = Color.FromHex("#F47B20");
    private static readonly Color BeakDark = Color.FromHex("#D35412");
    private static readonly Color PanelColor = Color.FromHex("#DED895");
    private static readonly Color PanelBorder = Color.FromHex("#5A4A2A");
    private static readonly Color PanelLight = Color.FromHex("#EFE7B5");
    private static readonly Color GameOverOrange = Color.FromHex("#E86A17");
    private static readonly Color GoldMedal = Color.FromHex("#FFD700");
    private static readonly Color SilverMedal = Color.FromHex("#C8CED4");
    private static readonly Color BronzeMedal = Color.FromHex("#CD7F32");
    private static readonly Color PlatinumMedal = Color.FromHex("#E8F4F2");
    private static readonly Color NoMedal = Color.FromHex("#8C825F");

    private static readonly string[] BirdSprite =
    {
        ".......KKKKKK.......",
        ".....KKLLLLYYKK.....",
        "....KLLLLYYYYYYK....",
        "...KLLYYYYYYYYYYK...",
        "..KLLYYYYYYYYYYYYK..",
        ".KLYYYYYYYYYWWWWK...",
        ".KLYYYYYYYYKWWWBK...",
        ".KYYYYYYYYYKWWWBK...",
        ".KYYYYYYYYYYWWWWK...",
        "..KYYYYYYYYYYYOOOK..",
        "..KYYYYYYYYYYYYRRK..",
        "...KYYYYYYYYYYYYK...",
        "....KYYYYYYYYYYK....",
        ".....KKDDDDDDKK.....",
    };

    private static readonly string[] WingSprite =
    {
        "KKKKKKK",
        "KLLLLLK",
        "KAAAAAK",
        "KKKKKKK",
    };

    private enum BoardState
    {
        Countdown,
        Ready,
        Playing,
        Dying,
        GameOver,
        TimeUp,
    }

    private sealed class Pipe
    {
        public float X;
        public float GapY;
        public bool Scored;
    }

    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public float Duration { get; }
    public float StartDelay { get; }
    public float TimeLeft { get; private set; }
    public bool CountdownActive => _state == BoardState.Countdown;
    public bool Running => _state == BoardState.Playing;
    public bool Finished => _state == BoardState.TimeUp;
    public bool Dead => _state is BoardState.Dying or BoardState.GameOver;
    public float Progress => Finished ? 1f : CountdownActive ? 0f : Duration <= 0f ? 1f : Math.Clamp(1f - TimeLeft / Duration, 0f, 1f);

    private readonly Action<int, bool> _onScore;
    private readonly Font _scoreFont;
    private readonly Font _bigFont;
    private readonly Font _midFont;
    private readonly Font _smallFont;
    private readonly List<Pipe> _pipes = new();
    private readonly Random _random = new();
    private BoardState _state = BoardState.Countdown;
    private float _countdown;
    private float _elapsed;
    private float _birdY;
    private float _birdV;
    private float _birdAngle;
    private float _flapAnim;
    private float _restartTimer;
    private float _groundOffset;
    private float _cloudOffset;
    private bool _participated;

    public FlappyBoardControl(float durationSeconds, float startDelaySeconds, Action<int, bool> onScore)
    {
        Duration = Math.Max(1f, durationSeconds);
        StartDelay = Math.Max(0f, startDelaySeconds);
        _countdown = StartDelay;
        TimeLeft = Duration;
        _onScore = onScore;

        var cache = IoCManager.Resolve<IResourceCache>();
        _scoreFont = cache.GetFont("/Fonts/_Daiquiri/PressStart2P-Regular.ttf", 24);
        _bigFont = cache.GetFont("/Fonts/_Daiquiri/PressStart2P-Regular.ttf", 16);
        _midFont = cache.GetFont("/Fonts/_Daiquiri/PressStart2P-Regular.ttf", 12);
        _smallFont = cache.GetFont("/Fonts/_Daiquiri/PressStart2P-Regular.ttf", 8);
    }

    private float BoardWidth => PixelSize.X > 1 ? PixelSize.X : (float) MinSize.X;
    private float BoardHeight => PixelSize.Y > 1 ? PixelSize.Y : (float) MinSize.Y;
    private static float BirdX(float width) => width * 0.26f;

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = Math.Min(args.DeltaSeconds, 0.05f);
        _elapsed += dt;
        _groundOffset += PipeSpeed * dt;
        _cloudOffset += 9f * dt;
        if (_flapAnim > 0f)
            _flapAnim = Math.Max(0f, _flapAnim - dt);

        if (_state == BoardState.TimeUp)
            return;

        if (_state == BoardState.Countdown)
        {
            _countdown -= dt;
            _birdY = BoardHeight * 0.42f + MathF.Sin(_elapsed * 4f) * 6f;
            _birdAngle = 0f;
            if (_countdown > 0f)
                return;
            _countdown = 0f;
            _state = BoardState.Ready;
            return;
        }

        TimeLeft -= dt;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            FinishTimeUp();
            return;
        }

        if (_state == BoardState.Ready)
        {
            _birdY = BoardHeight * 0.42f + MathF.Sin(_elapsed * 4f) * 6f;
            _birdAngle = 0f;
            return;
        }

        switch (_state)
        {
            case BoardState.Playing:
                UpdatePlaying(dt);
                break;
            case BoardState.Dying:
                UpdateDying(dt);
                break;
            case BoardState.GameOver:
                if (_restartTimer > 0f)
                    _restartTimer -= dt;
                break;
        }
    }

    private void StartRun()
    {
        _state = BoardState.Playing;
        Score = 0;
        _pipes.Clear();
        _birdY = BoardHeight * 0.42f;
        _birdV = 0f;
        _birdAngle = 0f;
        SpawnPipe(BoardWidth + 80f, BoardHeight - GroundHeight);
    }

    private void RestartRun()
    {
        _state = BoardState.Playing;
        Score = 0;
        _pipes.Clear();
        _birdY = BoardHeight * 0.42f;
        _birdV = 0f;
        _birdAngle = 0f;
        _restartTimer = 0f;
        SpawnPipe(BoardWidth + 80f, BoardHeight - GroundHeight);
    }

    private void UpdatePlaying(float dt)
    {
        var width = BoardWidth;
        var height = BoardHeight;
        var groundY = height - GroundHeight;

        _birdV += Gravity * dt;
        _birdY += _birdV * dt;
        var topLimit = BirdHalfHeight + 2f;
        if (_birdY < topLimit)
        {
            _birdY = topLimit;
            if (_birdV < 0f)
                _birdV = 0f;
        }

        if (_birdY + BirdHalfHeight >= groundY)
        {
            _birdY = groundY - BirdHalfHeight;
            EnterDying(true);
            return;
        }

        var targetAngle = _birdV < 0f ? -0.38f : Math.Clamp(_birdV / 520f, 0f, 1f) * 1.35f;
        _birdAngle += (targetAngle - _birdAngle) * (1f - MathF.Exp(-14f * dt));

        var birdX = BirdX(width);
        for (var i = _pipes.Count - 1; i >= 0; i--)
        {
            var pipe = _pipes[i];
            pipe.X -= PipeSpeed * dt;
            if (pipe.X + PipeWidth < -12f)
            {
                _pipes.RemoveAt(i);
                continue;
            }

            var gapTop = pipe.GapY - PipeGap / 2f;
            var gapBottom = pipe.GapY + PipeGap / 2f;
            if (birdX + BirdHalfWidth > pipe.X && birdX - BirdHalfWidth < pipe.X + PipeWidth &&
                (_birdY - BirdHalfHeight < gapTop || _birdY + BirdHalfHeight > gapBottom))
            {
                EnterDying(false);
                return;
            }

            if (!pipe.Scored && pipe.X + PipeWidth < birdX - BirdHalfWidth)
            {
                pipe.Scored = true;
                Score++;
                if (Score > BestScore)
                    BestScore = Score;
                _onScore(Score, false);
            }
        }

        if (_pipes.Count == 0 || _pipes[^1].X <= width - PipeSpacing)
        {
            var nextX = _pipes.Count == 0 ? width + 60f : _pipes[^1].X + PipeSpacing;
            SpawnPipe(nextX, groundY);
        }
    }

    private void UpdateDying(float dt)
    {
        var groundY = BoardHeight - GroundHeight;
        _birdV += Gravity * dt;
        _birdY += _birdV * dt;
        _birdAngle += (MathF.PI / 2f - _birdAngle) * (1f - MathF.Exp(-9f * dt));
        if (_birdY + BirdHalfHeight >= groundY)
        {
            _birdY = groundY - BirdHalfHeight;
            _birdV = 0f;
            _state = BoardState.GameOver;
            _restartTimer = 0.55f;
        }
    }

    private void EnterDying(bool grounded)
    {
        _state = BoardState.Dying;
        _onScore(Score, false);
        if (!grounded)
            return;

        _birdV = 0f;
        _state = BoardState.GameOver;
        _restartTimer = 0.55f;
    }

    private void SpawnPipe(float x, float groundY)
    {
        var minCenter = PipeGap / 2f + PipeCapHeight + 14f;
        var maxCenter = Math.Max(minCenter + 1f, groundY - PipeGap / 2f - PipeCapHeight - 14f);
        var gapY = minCenter + (float) _random.NextDouble() * (maxCenter - minCenter);
        _pipes.Add(new Pipe { X = x, GapY = gapY });
    }

    private void FinishTimeUp()
    {
        if (_state == BoardState.TimeUp)
            return;
        _state = BoardState.TimeUp;
        _onScore(Score, false);
    }

    private void Tap()
    {
        if (_state is BoardState.Countdown or BoardState.Ready)
        {
            _countdown = 0f;
            StartRun();
            Flap();
            return;
        }

        if (_state == BoardState.Playing)
        {
            Flap();
            return;
        }

        if (_state == BoardState.GameOver && _restartTimer <= 0f)
        {
            RestartRun();
            Flap();
        }
    }

    private void Flap()
    {
        _birdV = FlapVelocity;
        _flapAnim = 0.28f;
        if (_participated)
            return;

        _participated = true;
        _onScore(Score, true);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function == ContentKeyFunctions.Jump ||
            args.Function == EngineKeyFunctions.MoveUp ||
            args.Function == EngineKeyFunctions.Use ||
            args.Function == EngineKeyFunctions.UIClick ||
            args.Function == EngineKeyFunctions.UIRightClick)
        {
            args.Handle();
            Tap();
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        var width = BoardWidth;
        var height = BoardHeight;
        if (width <= 2f || height <= 2f)
            return;

        var groundY = height - GroundHeight;

        DrawSky(handle, width, groundY);
        DrawClouds(handle, width);
        DrawCity(handle, width, groundY);
        DrawBushes(handle, width, groundY);

        foreach (var pipe in _pipes)
        {
            var gapTop = pipe.GapY - PipeGap / 2f;
            var gapBottom = pipe.GapY + PipeGap / 2f;
            DrawPipeBody(handle, pipe.X, 0f, gapTop - PipeCapHeight);
            DrawPipeCap(handle, pipe.X, gapTop - PipeCapHeight);
            DrawPipeBody(handle, pipe.X, gapBottom + PipeCapHeight, groundY);
            DrawPipeCap(handle, pipe.X, gapBottom);
        }

        DrawGround(handle, width, height, groundY);

        var birdX = BirdX(width);
        DrawBird(handle, birdX, _birdY);

        DrawOverlays(handle, width, height, groundY);
    }

    private void DrawSky(DrawingHandleScreen handle, float width, float groundY)
    {
        const int bands = 20;
        var bandHeight = groundY / bands;
        for (var i = 0; i < bands; i++)
        {
            var t = i / (float) (bands - 1);
            var color = LerpColor(SkyTop, SkyBottom, t);
            var y1 = i * bandHeight;
            var y2 = i == bands - 1 ? groundY : (i + 1) * bandHeight;
            handle.DrawRect(new UIBox2(0f, y1, width, y2), color);
        }
    }

    private void DrawClouds(DrawingHandleScreen handle, float width)
    {
        var wrap = width + 120f;
        var color = CloudColor.WithAlpha(0.86f);
        var baseX = new[] { 0.18f, 0.64f, 0.38f, 0.84f };
        var baseY = new[] { 62f, 94f, 150f, 44f };
        var speeds = new[] { 0.35f, 0.22f, 0.28f, 0.18f };
        for (var i = 0; i < baseX.Length; i++)
        {
            var x = Wrap(baseX[i] * width - _cloudOffset * speeds[i], wrap) - 50f;
            DrawCloud(handle, x, baseY[i], i % 2 == 0 ? 1f : 0.8f, color);
        }
    }

    private static void DrawCloud(DrawingHandleScreen handle, float x, float y, float scale, Color color)
    {
        handle.DrawRect(new UIBox2(x + 12f * scale, y, x + 54f * scale, y + 16f * scale), color);
        handle.DrawRect(new UIBox2(x, y + 8f * scale, x + 70f * scale, y + 22f * scale), color);
        handle.DrawRect(new UIBox2(x + 20f * scale, y - 8f * scale, x + 46f * scale, y + 10f * scale), color);
        handle.DrawRect(new UIBox2(x + 42f * scale, y - 4f * scale, x + 60f * scale, y + 10f * scale), color);
    }

    private static void DrawCity(DrawingHandleScreen handle, float width, float groundY)
    {
        int[] heights = { 38, 58, 48, 72, 42, 64, 52, 80, 46, 60, 36, 68 };
        int[] widths = { 26, 32, 24, 30, 28, 26, 34, 24, 30, 28, 26, 32 };
        var x = -8f;
        var index = 0;
        while (x < width + 10f)
        {
            var w = widths[index % widths.Length];
            var h = heights[index % heights.Length];
            var top = groundY - 10f - h;
            var color = index % 2 == 0 ? CityColor : CityShade;
            handle.DrawRect(new UIBox2(x, top, x + w, groundY - 8f), color);

            for (var wy = top + 8f; wy < groundY - 20f; wy += 12f)
            {
                for (var wx = x + 5f; wx < x + w - 5f; wx += 10f)
                {
                    handle.DrawRect(new UIBox2(wx, wy, wx + 4f, wy + 5f), CityWindow);
                }
            }

            x += w + 4f;
            index++;
        }
    }

    private static void DrawBushes(DrawingHandleScreen handle, float width, float groundY)
    {
        handle.DrawRect(new UIBox2(0f, groundY - 12f, width, groundY), BushDark);
        var x = -18f;
        var index = 0;
        while (x < width + 30f)
        {
            var radius = index % 2 == 0 ? 22f : 17f;
            var center = new Vector2(x, groundY - 6f);
            handle.DrawCircle(center, radius, BushDark);
            handle.DrawCircle(center + new Vector2(-2f, -3f), radius * 0.72f, BushLight);
            x += 32f;
            index++;
        }
    }

    private static void DrawPipeBody(DrawingHandleScreen handle, float x, float top, float bottom)
    {
        if (bottom <= top)
            return;
        handle.DrawRect(new UIBox2(x, top, x + PipeWidth, bottom), PipeOutline);
        handle.DrawRect(new UIBox2(x + 2f, top, x + PipeWidth - 2f, bottom), PipeMain);
        handle.DrawRect(new UIBox2(x + 6f, top, x + 14f, bottom), PipeHighlight);
        handle.DrawRect(new UIBox2(x + 18f, top, x + 26f, bottom), PipeBand);
        handle.DrawRect(new UIBox2(x + PipeWidth - 12f, top, x + PipeWidth - 2f, bottom), PipeShadow);
    }

    private static void DrawPipeCap(DrawingHandleScreen handle, float x, float y)
    {
        var left = x - PipeCapOverhang;
        var right = x + PipeWidth + PipeCapOverhang;
        var bottom = y + PipeCapHeight;
        handle.DrawRect(new UIBox2(left, y, right, bottom), PipeOutline);
        handle.DrawRect(new UIBox2(left + 2f, y + 2f, right - 2f, bottom - 2f), PipeMain);
        handle.DrawRect(new UIBox2(left + 6f, y + 4f, left + 14f, bottom - 4f), PipeHighlight);
        handle.DrawRect(new UIBox2(left + 18f, y + 4f, left + 26f, bottom - 4f), PipeBand);
        handle.DrawRect(new UIBox2(right - 12f, y + 4f, right - 4f, bottom - 4f), PipeShadow);
        handle.DrawRect(new UIBox2(left + 4f, y + 4f, right - 4f, y + 7f), PipeHighlight.WithAlpha(0.45f));
    }

    private void DrawGround(DrawingHandleScreen handle, float width, float height, float groundY)
    {
        handle.DrawRect(new UIBox2(0f, groundY, width, height), GroundDirt);

        var spacing = 48f;
        var offset = _groundOffset % spacing;
        for (var x = -spacing + offset; x < width + spacing; x += spacing)
        {
            DrawQuad(handle,
                new Vector2(x, groundY + 18f),
                new Vector2(x + 12f, groundY + 18f),
                new Vector2(x + 12f - 26f, height),
                new Vector2(x - 26f, height),
                GroundStripe);
        }

        handle.DrawRect(new UIBox2(0f, groundY, width, groundY + 14f), GroundGrass);
        handle.DrawRect(new UIBox2(0f, groundY, width, groundY + 4f), GroundGrassLight);
        handle.DrawRect(new UIBox2(0f, groundY + 14f, width, groundY + 18f), GroundGrassDark);

        var tile = 24f;
        var tileOffset = _groundOffset % tile;
        for (var x = -tile + tileOffset; x < width + tile; x += tile)
        {
            handle.DrawRect(new UIBox2(x + 12f, groundY + 4f, x + 24f, groundY + 14f), GroundGrass);
            handle.DrawRect(new UIBox2(x + 4f, groundY + 6f, x + 10f, groundY + 12f), GroundGrassLight.WithAlpha(0.55f));
        }
    }

    private void DrawBird(DrawingHandleScreen handle, float birdX, float birdY)
    {
        var oldTransform = handle.GetTransform();
        var rotation = Matrix3x2.CreateRotation(_birdAngle, new Vector2(birdX, birdY));
        handle.SetTransform(rotation * oldTransform);

        const float pixel = 2f;
        var x0 = birdX - BirdSprite[0].Length * pixel / 2f;
        var y0 = birdY - BirdSprite.Length * pixel / 2f;

        for (var row = 0; row < BirdSprite.Length; row++)
        {
            var line = BirdSprite[row];
            for (var col = 0; col < line.Length; col++)
            {
                var color = BirdPixelColor(line[col]);
                if (color.A <= 0f)
                    continue;
                handle.DrawRect(new UIBox2(x0 + col * pixel, y0 + row * pixel, x0 + (col + 1) * pixel, y0 + (row + 1) * pixel), color);
            }
        }

        var wingFrame = GetWingFrame();
        var wingCol = wingFrame == 2 ? 5 : 4;
        var wingRow = wingFrame == 0 ? 6 : wingFrame == 1 ? 8 : 10;
        for (var row = 0; row < WingSprite.Length; row++)
        {
            var line = WingSprite[row];
            for (var col = 0; col < line.Length; col++)
            {
                var color = WingPixelColor(line[col]);
                if (color.A <= 0f)
                    continue;
                var px = x0 + (wingCol + col) * pixel;
                var py = y0 + (wingRow + row) * pixel;
                handle.DrawRect(new UIBox2(px, py, px + pixel, py + pixel), color);
            }
        }

        handle.SetTransform(oldTransform);
    }

    private int GetWingFrame()
    {
        var speed = _flapAnim > 0f ? 22f : 7f;
        return (int) (_elapsed * speed) % 3;
    }

    private static Color BirdPixelColor(char c)
    {
        return c switch
        {
            'K' => BirdOutline,
            'Y' => BirdYellow,
            'L' => BirdLight,
            'D' => BirdShade,
            'W' => Color.White,
            'B' => Color.Black,
            'O' => BeakOrange,
            'R' => BeakDark,
            _ => Color.Transparent,
        };
    }

    private static Color WingPixelColor(char c)
    {
        return c switch
        {
            'K' => BirdOutline,
            'L' => WingLight,
            'A' => WingColor,
            _ => Color.Transparent,
        };
    }

    private void DrawOverlays(DrawingHandleScreen handle, float width, float height, float groundY)
    {
        if (_state == BoardState.Playing || _state == BoardState.Dying)
        {
            DrawCenteredText(handle, _scoreFont, Score.ToString(), width / 2f, 28f, 1f, Color.White, BirdOutline);
        }

        if (_state == BoardState.Countdown)
        {
            DrawCenteredText(handle, _bigFont, "GET READY", width / 2f, 104f, 1f, Color.White, PipeOutline);
            var seconds = (int) Math.Ceiling(Math.Max(0f, _countdown));
            DrawCenteredText(handle, _midFont, $"STARTING IN {seconds}", width / 2f, 138f, 1f, Color.White, PipeOutline);
            DrawCenteredText(handle, _smallFont, "SPACE / CLICK", width / 2f, groundY - 36f, 1f, Color.White, PipeOutline);
        }
        else if (_state == BoardState.Ready)
        {
            DrawCenteredText(handle, _bigFont, "GET READY", width / 2f, 104f, 1f, Color.White, PipeOutline);
            var pulse = 0.65f + 0.35f * MathF.Sin(_elapsed * 6f);
            DrawCenteredText(handle, _midFont, "TAP TO START", width / 2f, 138f, 1f, Color.White.WithAlpha(pulse), PipeOutline);
            DrawCenteredText(handle, _smallFont, "SPACE / CLICK", width / 2f, groundY - 36f, 1f, Color.White, PipeOutline);
        }

        if (_state == BoardState.GameOver)
            DrawGameOver(handle, width, height);

        if (_state == BoardState.TimeUp)
        {
            DrawCenteredText(handle, _bigFont, "TIME UP", width / 2f, height * 0.4f, 1f, Color.White, PipeOutline);
        }
    }

    private void DrawGameOver(DrawingHandleScreen handle, float width, float height)
    {
        const float panelWidth = 212f;
        const float panelHeight = 136f;
        var panelX = (width - panelWidth) / 2f;
        var panelY = height * 0.24f;
        handle.DrawRect(new UIBox2(panelX - 3f, panelY - 3f, panelX + panelWidth + 3f, panelY + panelHeight + 3f), PanelBorder);
        handle.DrawRect(new UIBox2(panelX, panelY, panelX + panelWidth, panelY + panelHeight), PanelColor);
        handle.DrawRect(new UIBox2(panelX + 4f, panelY + 4f, panelX + panelWidth - 4f, panelY + 8f), PanelLight);
        handle.DrawRect(new UIBox2(panelX + 4f, panelY + panelHeight - 8f, panelX + panelWidth - 4f, panelY + panelHeight - 4f), GroundStripe);

        DrawCenteredText(handle, _bigFont, "GAME OVER", width / 2f, panelY + 16f, 1f, GameOverOrange, PanelBorder);

        var medal = Score >= 40 ? PlatinumMedal :
            Score >= 30 ? GoldMedal :
            Score >= 20 ? SilverMedal :
            Score >= 10 ? BronzeMedal : NoMedal;
        var medalCenter = new Vector2(panelX + 42f, panelY + 76f);
        handle.DrawCircle(medalCenter, 19f, PanelBorder);
        handle.DrawCircle(medalCenter, 16f, medal);
        handle.DrawCircle(medalCenter, 10f, LerpColor(medal, Color.White, 0.35f));

        DrawCenteredText(handle, _smallFont, "SCORE", panelX + 140f, panelY + 50f, 1f, PanelBorder, PanelColor);
        DrawCenteredText(handle, _midFont, Score.ToString(), panelX + 140f, panelY + 64f, 1f, PanelBorder, PanelColor);
        DrawCenteredText(handle, _smallFont, "BEST", panelX + 140f, panelY + 90f, 1f, PanelBorder, PanelColor);
        DrawCenteredText(handle, _midFont, BestScore.ToString(), panelX + 140f, panelY + 104f, 1f, PanelBorder, PanelColor);

        if (_restartTimer <= 0f)
        {
            var pulse = 0.65f + 0.35f * MathF.Sin(_elapsed * 7f);
            DrawCenteredText(handle, _smallFont, "TAP TO RETRY", width / 2f, panelY + panelHeight + 14f, 1f, Color.White.WithAlpha(pulse), PipeOutline);
        }
    }

    private static void DrawCenteredText(DrawingHandleScreen handle, Font font, string text, float centerX, float y, float scale, Color color, Color outlineColor)
    {
        var size = handle.GetDimensions(font, text, scale);
        var pos = new Vector2(centerX - size.X * 0.5f, y);
        handle.DrawString(font, pos, text, scale, color, new TextOutline(2f, outlineColor));
    }

    private static void DrawQuad(DrawingHandleScreen handle, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        var vertices = new[] { a, b, c, a, c, d };
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, vertices, color);
    }

    private static Color LerpColor(Color a, Color b, float t)
    {
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    private static float Wrap(float value, float max)
    {
        value %= max;
        if (value < 0f)
            value += max;
        return value;
    }
}

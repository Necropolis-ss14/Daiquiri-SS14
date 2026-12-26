using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client.Resources;
using Content.Client.UserInterface.Controls;
using Content.Shared._Daiquiri.Robot;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.IoC;
using Robust.Shared.Localization;
using Robust.Shared.Maths;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Daiquiri.Robot;

public sealed class RobotCompanionConfigBoundUserInterface : BoundUserInterface
{
    private RobotCompanionConfigWindow? _window;

    public RobotCompanionConfigBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<RobotCompanionConfigWindow>();
        _window.OnApply += message => SendMessage(message);
        _window.OnBindOwner += () => SendMessage(new RobotCompanionOwnerMessage());
        _window.OnUnbindOwner += () => SendMessage(new RobotCompanionOwnerMessage { Unbind = true });
        _window.OnBattery += eject => SendMessage(new RobotCompanionBatteryMessage { Eject = eject });

        var root = IoCManager.Resolve<IUserInterfaceManager>().RootControl;
        _window.FitToScreen(root.Size);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is RobotCompanionConfigState config)
            _window?.UpdateState(config);
    }
}

/// <summary>
/// Animated wireframe hologram for the robot diagnostics panel.
/// </summary>
public sealed class RobotHologramControl : Control
{
    private readonly Font _hudFont;
    private readonly Font _faceFont;
    private float _angle;
    private float _time;
    private float _battery = 100f;
    private string _entityName = "РОБОТ";
    private string _mode = "Компаньон";

    public void SetStatus(float battery, string entityName, string mode)
    {
        _battery = Math.Clamp(battery, 0f, 100f);
        _entityName = string.IsNullOrWhiteSpace(entityName) ? "РОБОТ" : entityName;
        _mode = string.IsNullOrWhiteSpace(mode) ? "Компаньон" : mode;
    }

    public RobotHologramControl()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _hudFont = cache.GetFont(new[]
        {
            "/Fonts/NotoSans/NotoSans-Bold.ttf",
            "/Fonts/RobotoMono/RobotoMono-Bold.ttf",
        }, 10);
        _faceFont = cache.GetFont("/Fonts/RobotoMono/RobotoMono-Regular.ttf", 10);
        MinSize = new Vector2(160, 160);
        HorizontalExpand = true;
        VerticalExpand = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _angle += args.DeltaSeconds * 1.05f;
        _time += args.DeltaSeconds;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        var width = PixelWidth;
        var height = PixelHeight;
        if (width <= 0 || height <= 0)
            return;

        var bg = Color.FromHex("#050914");
        var cyan = Color.FromHex("#1DE9FF");
        var cyanDim = Color.FromHex("#124555");
        var magenta = Color.FromHex("#FF3CAC");
        var violet = Color.FromHex("#8A5CFF");
        var green = Color.FromHex("#5BFF9E");
        var text = Color.FromHex("#CFF8FF");

        handle.DrawRect(new UIBox2(0, 0, width, height), bg);

        var horizon = height * 0.74f;
        for (var i = 0; i < 7; i++)
        {
            var y = horizon + i * i * 1.6f;
            if (y >= height)
                break;
            handle.DrawLine(new Vector2(0, y), new Vector2(width, y), cyanDim.WithAlpha(0.32f - i * 0.03f));
        }

        for (var i = -5; i <= 5; i++)
        {
            var x = width * 0.5f + i * (width * 0.12f);
            handle.DrawLine(new Vector2(width * 0.5f + i * 5f, horizon), new Vector2(x, height), cyanDim.WithAlpha(0.22f));
        }

        var scanY = (int) ((_time * 58f) % Math.Max(1, height));
        handle.DrawRect(new UIBox2(0, scanY, width, scanY + 2), cyan.WithAlpha(0.10f));

        var center = new Vector2(width * 0.5f, height * 0.45f);
        var scale = MathF.Min(width, height) * 0.27f;
        DrawWireCube(handle, center, scale, _angle, cyan, magenta);

        var sway = (int) MathF.Round(MathF.Sin(_angle * 1.4f) * 1.5f);
        var face = new[]
        {
            "      .------------.",
            "     /  .--------.  \\",
            "    |  |  [o] [o] |  |",
            "    |  |    __    |  |",
            "    |   \\  /  \\  /   |",
            "     \\   '----'     /",
            "      '------------'",
        };

        var faceWidth = face.Max(l => l.Length) * 6.2f;
        var faceX = Math.Max(6f, (width - faceWidth) * 0.5f) + sway;
        var faceY = Math.Max(54f, height * 0.28f);
        var lineHeight = MathF.Max(10f, MathF.Min(13f, height * 0.055f));
        for (var i = 0; i < face.Length; i++)
        {
            if (faceY + i * lineHeight > height - 22f)
                break;
            var color = i == 2 ? (MathF.Sin(_time * 4f) > 0.7f ? magenta : cyan) : text;
            handle.DrawString(_faceFont, new Vector2(faceX, faceY + i * lineHeight), face[i], color);
        }

        for (var i = 0; i < 8; i++)
        {
            var a = _angle * (0.7f + i * 0.03f) + i * 0.61f;
            var radius = MathF.Min(width, height) * (0.28f + (i % 3) * 0.035f);
            var point = new Vector2(center.X + MathF.Cos(a) * radius, center.Y + MathF.Sin(a) * radius * 0.45f);
            handle.DrawCircle(point, i % 3 == 0 ? 2.1f : 1.2f, i % 2 == 0 ? cyan : violet, true);
        }

        DrawCornerBrackets(handle, width, height, cyan, 10f);

        var nameLimit = Math.Max(8, (int) (width / 7f) - 9);
        handle.DrawString(_hudFont, new Vector2(8, 7), "СЕРВИСНЫЙ МОДУЛЬ", cyan);
        handle.DrawString(_hudFont, new Vector2(8, 22), $"МОДУЛЬ: {Trim(_entityName, nameLimit)}", text);
        handle.DrawString(_hudFont, new Vector2(8, 37), $"РЕЖИМ: {Trim(_mode.ToUpperInvariant(), nameLimit)}", magenta);

        var batteryText = _battery <= 0f ? "ЗАРЯД: НЕТ" : $"ЗАРЯД: {_battery:0}%";
        handle.DrawString(_hudFont, new Vector2(8, height - 18), batteryText, green);
    }

    private static void DrawWireCube(DrawingHandleScreen handle, Vector2 center, float scale, float angle, Color a, Color b)
    {
        var vertices = new List<Vector3>
        {
            new(-1, -1, -1), new(1, -1, -1), new(1, 1, -1), new(-1, 1, -1),
            new(-1, -1, 1), new(1, -1, 1), new(1, 1, 1), new(-1, 1, 1),
        };

        var edges = new (int A, int B)[]
        {
            (0, 1), (1, 2), (2, 3), (3, 0),
            (4, 5), (5, 6), (6, 7), (7, 4),
            (0, 4), (1, 5), (2, 6), (3, 7),
        };

        var projected = new Vector2[vertices.Count];
        var depths = new float[vertices.Count];

        var cosY = MathF.Cos(angle);
        var sinY = MathF.Sin(angle);
        var cosX = MathF.Cos(angle * 0.37f);
        var sinX = MathF.Sin(angle * 0.37f);

        for (var i = 0; i < vertices.Count; i++)
        {
            var v = vertices[i];
            var x1 = v.X * cosY + v.Z * sinY;
            var z1 = -v.X * sinY + v.Z * cosY;
            var y1 = v.Y * cosX - z1 * sinX;
            var z2 = v.Y * sinX + z1 * cosX;

            var perspective = 4.2f / (4.2f + z2);
            projected[i] = center + new Vector2(x1, y1) * scale * perspective;
            depths[i] = z2;
        }

        foreach (var (aIdx, bIdx) in edges)
        {
            var depth = (depths[aIdx] + depths[bIdx]) * 0.5f;
            var t = Math.Clamp((depth + 1.7f) / 3.4f, 0f, 1f);
            var color = Color.InterpolateBetween(a, b, t).WithAlpha(0.28f + 0.50f * (1f - t));
            handle.DrawLine(projected[aIdx], projected[bIdx], color);
        }

        foreach (var vertex in projected)
            handle.DrawCircle(vertex, 1.8f, a.WithAlpha(0.8f), true);
    }

    private static void DrawCornerBrackets(DrawingHandleScreen handle, int width, int height, Color color, float length)
    {
        var c = color.WithAlpha(0.9f);
        handle.DrawLine(new Vector2(4, 4), new Vector2(4 + length, 4), c);
        handle.DrawLine(new Vector2(4, 4), new Vector2(4, 4 + length), c);
        handle.DrawLine(new Vector2(width - 4, 4), new Vector2(width - 4 - length, 4), c);
        handle.DrawLine(new Vector2(width - 4, 4), new Vector2(width - 4, 4 + length), c);
        handle.DrawLine(new Vector2(4, height - 4), new Vector2(4 + length, height - 4), c);
        handle.DrawLine(new Vector2(4, height - 4), new Vector2(4, height - 4 - length), c);
        handle.DrawLine(new Vector2(width - 4, height - 4), new Vector2(width - 4 - length, height - 4), c);
        handle.DrawLine(new Vector2(width - 4, height - 4), new Vector2(width - 4, height - 4 - length), c);
    }

    private static string Trim(string value, int max)
        => value.Length <= max ? value : value.Substring(0, max) + "...";
}

public sealed class RobotCompanionConfigWindow : FancyWindow
{
    private const int CustomPromptMaxLength = 100;

    private static readonly Color Cyan = Color.FromHex("#1DE9FF");
    private static readonly Color Violet = Color.FromHex("#8A5CFF");
    private static readonly Color SoftText = Color.FromHex("#D7F7FF");
    private static readonly Color MutedText = Color.FromHex("#7FA6BA");
    private static readonly Color Green = Color.FromHex("#5BFF9E");
    private static readonly Color Amber = Color.FromHex("#FFD166");
    private static readonly Color Red = Color.FromHex("#FF8080");

    private readonly Font _font;
    private readonly Font _fontBold;

    private readonly RobotHologramControl _hologram = new();
    private readonly RichTextLabel _statusLabel = new();
    private readonly RichTextLabel _toastLabel = new();
    private readonly Label _batteryLabel = new();
    private readonly ProgressBar _batteryBar = new();
    private readonly Button _ejectBatteryButton;
    private readonly Button _insertBatteryButton;
    private float _battery = 100f;

    private readonly LineEdit _nameEdit = new();
    private readonly LineEdit _addressEdit = new();
    private readonly TextEdit _promptEdit = new();

    private readonly CheckBox _respondCheck = new();
    private readonly CheckBox _ordersCheck = new();
    private readonly CheckBox _drinksCheck = new();
    private readonly CheckBox _foodCheck = new();
    private readonly CheckBox _emotesCheck = new();
    private readonly CheckBox _fleeCheck = new();
    private readonly CheckBox _batteryCheck = new();
    private readonly CheckBox _damageCheck = new();

    private readonly OptionButton _modeOption = new();
    private readonly OptionButton _sexOption = new();
    private readonly RichTextLabel _modeDescLabel = new();
    private readonly RichTextLabel _ownerLabel = new();
    private readonly RichTextLabel _ownerNameLabel = new();

    private readonly Slider _replyCooldownSlider = new();
    private readonly Slider _hearingSlider = new();
    private readonly Label _replyCooldownValue = new();
    private readonly Label _hearingValue = new();

    private readonly BoxContainer _content = new();
    private readonly List<Button> _navButtons = new();
    private readonly List<Control> _pages = new();
    private readonly List<RobotCompanionModeData> _modes = new();

    private static readonly string[] SexIds = { "female", "male", "unsexed" };

    private bool _formLoaded;
    private bool _forceFormApply;
    private string _mode = "companion";
    private string _ownerName = string.Empty;

    private string _snapEntityName = string.Empty;
    private string _snapAddressName = string.Empty;
    private string _snapCustomPrompt = string.Empty;
    private string _snapMode = string.Empty;
    private string _snapSex = string.Empty;
    private string _snapOwnerName = string.Empty;
    private bool _snapRespond;
    private bool _snapOrders;
    private bool _snapDrinks;
    private bool _snapFood;
    private bool _snapEmotes;
    private bool _snapFlee;
    private bool _snapBatteryReport;
    private bool _snapDamageReport;
    private float _snapReplyCooldown;
    private float _snapHearing;

    public event Action<RobotCompanionConfigUpdateMessage>? OnApply;
    public event Action? OnBindOwner;
    public event Action? OnUnbindOwner;
    public event Action<bool>? OnBattery;

    public RobotCompanionConfigWindow()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _font = cache.GetFont(new[]
        {
            "/Fonts/NotoSans/NotoSans-Regular.ttf",
            "/Fonts/RobotoMono/RobotoMono-Regular.ttf",
        }, 12);
        _fontBold = cache.GetFont(new[]
        {
            "/Fonts/NotoSans/NotoSans-Bold.ttf",
            "/Fonts/RobotoMono/RobotoMono-Bold.ttf",
        }, 12);

        _ejectBatteryButton = MakeButton("Извлечь батарею", "#FFD166", "#1B1A0E", Amber);
        _insertBatteryButton = MakeButton("Вставить батарею", "#5BFF9E", "#0D2B1E", Green);
        _ejectBatteryButton.OnPressed += _ => OnBattery?.Invoke(true);
        _insertBatteryButton.OnPressed += _ => OnBattery?.Invoke(false);

        Title = Loc.GetString("robot-companion-ui-title");
        MinSize = new Vector2(600, 400);
        SetSize = new Vector2(900, 620);
        Resizable = true;

        BuildUi();
    }

    public void FitToScreen(Vector2 screenSize)
    {
        var available = Vector2.Max(screenSize - new Vector2(24f, 24f), new Vector2(400f, 300f));
        MinSize = new Vector2(MathF.Min(600f, available.X), MathF.Min(400f, available.Y));
        var target = new Vector2(MathF.Min(900f, available.X), MathF.Min(620f, available.Y));
        SetSize = Vector2.Max(target, MinSize);
    }

    private static StyleBoxFlat MakeBox(string background, string border, float borderThickness = 1f, float padding = 6f)
    {
        return new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex(background),
            BorderColor = Color.FromHex(border),
            BorderThickness = new Thickness(borderThickness),
            ContentMarginLeftOverride = padding,
            ContentMarginTopOverride = padding,
            ContentMarginRightOverride = padding,
            ContentMarginBottomOverride = padding,
        };
    }

    private Label MakeHeading(string text, Color? color = null)
    {
        return new Label
        {
            Text = text,
            FontOverride = _fontBold,
            FontColorOverride = color ?? Cyan,
            ClipText = true,
            HorizontalExpand = true,
        };
    }

    private Label MakeFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            FontOverride = _fontBold,
            FontColorOverride = Violet,
            ClipText = true,
            HorizontalExpand = true,
            Margin = new Thickness(0, 3, 0, 0),
        };
    }

    private RichTextLabel MakeText(string text, Color? color = null)
    {
        var label = new RichTextLabel { HorizontalExpand = true };
        SetText(label, text, color);
        return label;
    }

    private static void SetText(RichTextLabel label, string text, Color? color = null)
    {
        label.SetMessage(FormattedMessage.FromUnformatted(text ?? string.Empty), color ?? SoftText);
    }

    private Button MakeButton(string text, string border = "#1DE9FF", string bg = "#0C1A2E", Color? fg = null, bool compact = false)
    {
        var button = new Button
        {
            Text = text,
            StyleBoxOverride = MakeBox(bg, border, 1f, compact ? 5f : 7f),
            MinHeight = compact ? 26 : 30,
            ClipText = true,
        };
        button.Label.FontOverride = _fontBold;
        button.Label.FontColorOverride = fg ?? SoftText;
        button.Label.ClipText = true;
        return button;
    }

    private void BuildUi()
    {
        var root = new PanelContainer
        {
            PanelOverride = MakeBox("#050914", "#163A54", 1f, 8f),
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        ContentsContainer.AddChild(root);

        var outer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        root.AddChild(outer);

        var body = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        outer.AddChild(body);

        var leftColumn = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            MinWidth = 190,
            MaxWidth = 220,
            VerticalExpand = true,
        };
        body.AddChild(leftColumn);

        var holoPanel = new PanelContainer
        {
            PanelOverride = MakeBox("#030711", "#1DE9FF", 1f, 2f),
            MinHeight = 165,
            MaxHeight = 220,
        };
        leftColumn.AddChild(holoPanel);
        holoPanel.AddChild(_hologram);

        var diagnostics = new PanelContainer
        {
            PanelOverride = MakeBox("#081426", "#8A5CFF", 1f, 7f),
            VerticalExpand = true,
        };
        leftColumn.AddChild(diagnostics);

        var diagBox = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        diagnostics.AddChild(diagBox);
        diagBox.AddChild(MakeHeading("ДИАГНОСТИКА", Violet));

        var batteryRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalExpand = true,
        };
        diagBox.AddChild(batteryRow);
        var batteryTitle = MakeHeading("ЗАРЯД", Green);
        batteryTitle.HorizontalExpand = true;
        batteryRow.AddChild(batteryTitle);
        _batteryLabel.Text = "100%";
        _batteryLabel.FontOverride = _fontBold;
        _batteryLabel.FontColorOverride = Green;
        batteryRow.AddChild(_batteryLabel);

        _batteryBar.MinValue = 0;
        _batteryBar.MaxValue = 100;
        _batteryBar.Value = 100;
        _batteryBar.MinHeight = 8;
        _batteryBar.HorizontalExpand = true;
        _batteryBar.BackgroundStyleBoxOverride = MakeBox("#0E1C2E", "#123247", 1f, 0f);
        _batteryBar.ForegroundStyleBoxOverride = MakeBox("#5BFF9E", "#5BFF9E", 0f, 0f);
        diagBox.AddChild(_batteryBar);

        var batteryButtons = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            HorizontalExpand = true,
        };
        diagBox.AddChild(batteryButtons);
        _ejectBatteryButton.HorizontalExpand = true;
        _insertBatteryButton.HorizontalExpand = true;
        batteryButtons.AddChild(_ejectBatteryButton);
        batteryButtons.AddChild(_insertBatteryButton);

        var statusScroll = new ScrollContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            HScrollEnabled = false,
            ReturnMeasure = true,
            MinHeight = 48,
        };
        diagBox.AddChild(statusScroll);
        var statusBox = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            HorizontalExpand = true,
        };
        statusScroll.AddChild(statusBox);
        _statusLabel.HorizontalExpand = true;
        statusBox.AddChild(_statusLabel);
        _toastLabel.HorizontalExpand = true;
        statusBox.AddChild(_toastLabel);

        var rightColumn = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        body.AddChild(rightColumn);

        var tabs = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 4,
            HorizontalExpand = true,
        };
        rightColumn.AddChild(tabs);

        var navTitles = new[] { "Основное", "Характер", "Функции", "Режим", "Владелец" };
        var pageList = new Control[5];
        pageList[0] = BuildIdentityPage();
        pageList[1] = BuildPromptPage();
        pageList[2] = BuildFunctionsPage();
        pageList[3] = BuildModePage();
        pageList[4] = BuildOwnerPage();

        for (var i = 0; i < navTitles.Length; i++)
        {
            var index = i;
            var button = MakeButton(navTitles[i], "#163A54", "#0A1728", SoftText, compact: true);
            button.ToggleMode = true;
            button.HorizontalExpand = true;
            button.OnPressed += _ => SelectPage(index);
            tabs.AddChild(button);
            _navButtons.Add(button);
            _pages.Add(pageList[i]);
        }

        var contentPanel = new PanelContainer
        {
            PanelOverride = MakeBox("#07101F", "#1DE9FF", 1f, 8f),
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        rightColumn.AddChild(contentPanel);

        _content.Orientation = BoxContainer.LayoutOrientation.Vertical;
        _content.HorizontalExpand = true;
        _content.VerticalExpand = true;
        contentPanel.AddChild(_content);

        foreach (var page in _pages)
        {
            page.HorizontalExpand = true;
            page.VerticalExpand = true;
            _content.AddChild(page);
        }

        var footer = new PanelContainer
        {
            PanelOverride = MakeBox("#081426", "#5BFF9E", 1f, 5f),
            HorizontalExpand = true,
        };
        outer.AddChild(footer);

        var applyButton = MakeButton("Записать настройки", "#5BFF9E", "#0D2B1E", Color.FromHex("#B8FFD9"));
        applyButton.HorizontalExpand = true;
        applyButton.OnPressed += _ => ApplyPressed();
        footer.AddChild(applyButton);

        SelectPage(0);
    }

    private Control BuildIdentityPage()
    {
        var page = MakePage("Опознание", "Имя и слово для обращения помогают роботу понять, что речь адресована ему.");

        page.AddChild(MakeFieldLabel("ИМЯ РОБОТА"));
        _nameEdit.PlaceHolder = "Например: Робот-Интеллектуал";
        _nameEdit.MinHeight = 28;
        _nameEdit.HorizontalExpand = true;
        _nameEdit.StyleBoxOverride = MakeBox("#0B1729", "#1DE9FF", 1f, 5f);
        page.AddChild(_nameEdit);

        page.AddChild(MakeFieldLabel("СЛОВО ДЛЯ ОБРАЩЕНИЯ"));
        _addressEdit.PlaceHolder = "Например: Няня, Малютка";
        _addressEdit.MinHeight = 28;
        _addressEdit.HorizontalExpand = true;
        _addressEdit.StyleBoxOverride = MakeBox("#0B1729", "#1DE9FF", 1f, 5f);
        page.AddChild(_addressEdit);

        page.AddChild(MakeFieldLabel("ВЛАДЕЛЕЦ"));
        _ownerLabel.HorizontalExpand = true;
        page.AddChild(_ownerLabel);

        return WrapPageScroll(page);
    }

    private Control BuildPromptPage()
    {
        var page = MakePage("Характер", "Опишите манеру речи и привычки робота. Служебные ограничения прошивки действуют всегда.");

        _promptEdit.MinHeight = 140;
        _promptEdit.HorizontalExpand = true;
        _promptEdit.VerticalExpand = true;
        _promptEdit.Placeholder = new Rope.Leaf("Например: вежливый, любит порядок и чай...");
        _promptEdit.OnTextChanged += args =>
        {
            var text = Rope.Collapse(args.TextRope);
            if (text.Length <= CustomPromptMaxLength)
                return;

            var cursor = _promptEdit.CursorPosition;
            _promptEdit.TextRope = new Rope.Leaf(text[..CustomPromptMaxLength]);
            _promptEdit.CursorPosition = cursor;
        };
        page.AddChild(_promptEdit);

        page.AddChild(MakeText($"До {CustomPromptMaxLength} символов.", MutedText));

        var resetButton = MakeButton("Сбросить", "#FF3CAC", "#24101E", Color.FromHex("#FFB3DE"));
        resetButton.OnPressed += _ => _promptEdit.TextRope = Rope.Leaf.Empty;
        page.AddChild(resetButton);

        return WrapPageScroll(page);
    }

    private Control BuildFunctionsPage()
    {
        var page = MakePage("Функции", "Подключённые модули робота.");

        page.AddChild(ConfigureCheck(_respondCheck, "Реагировать на речь", "Отвечать, когда к роботу обращаются."));
        page.AddChild(MakeText("Отвечать, когда к роботу обращаются.", MutedText));
        page.AddChild(ConfigureCheck(_ordersCheck, "Слушать приказы", "Идти за говорящим, ждать, заряжаться, двигаться и поворачиваться."));
        page.AddChild(MakeText("Идти за говорящим, ждать, заряжаться, двигаться и поворачиваться.", MutedText));
        page.AddChild(ConfigureCheck(_drinksCheck, "Готовить напитки", "Приносить чай, кофе и другие напитки."));
        page.AddChild(MakeText("Приносить чай, кофе и другие напитки.", MutedText));
        page.AddChild(ConfigureCheck(_foodCheck, "Готовить еду", "Приносить простую еду и закуски."));
        page.AddChild(MakeText("Приносить простую еду и закуски.", MutedText));
        page.AddChild(ConfigureCheck(_emotesCheck, "Показывать эмоции", "Показывать эмоции и действия."));
        page.AddChild(MakeText("Показывать эмоции и действия.", MutedText));
        page.AddChild(ConfigureCheck(_fleeCheck, "Убегать от врагов", "Отходить от враждебных существ и возвращаться к сопровождению."));
        page.AddChild(MakeText("Отходить от враждебных существ и возвращаться к сопровождению.", MutedText));
        page.AddChild(ConfigureCheck(_batteryCheck, "Видеть заряд", "Учитывать заряд батареи."));
        page.AddChild(MakeText("Учитывать заряд батареи.", MutedText));
        page.AddChild(ConfigureCheck(_damageCheck, "Видеть повреждения", "Учитывать свои повреждения."));
        page.AddChild(MakeText("Учитывать свои повреждения.", MutedText));

        page.AddChild(MakeFieldLabel("РАДИУС СЛУХА"));
        var hearingRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalExpand = true,
        };
        page.AddChild(hearingRow);
        StyleSlider(_hearingSlider, 1, 15, 1);
        _hearingSlider.HorizontalExpand = true;
        _hearingSlider.OnValueChanged += _ => UpdateValueLabels();
        hearingRow.AddChild(_hearingSlider);
        _hearingValue.FontOverride = _fontBold;
        _hearingValue.FontColorOverride = Cyan;
        _hearingValue.MinWidth = 44;
        hearingRow.AddChild(_hearingValue);

        return WrapPageScroll(page);
    }

    private Control BuildModePage()
    {
        var page = MakePage("Режим", "Выберите характер робота и его пол.");

        page.AddChild(MakeFieldLabel("ХАРАКТЕР"));
        _modeOption.MinHeight = 28;
        _modeOption.HorizontalExpand = true;
        _modeOption.StyleBoxOverride = MakeBox("#0B1729", "#1DE9FF", 1f, 5f);
        _modeOption.OnItemSelected += args =>
        {
            _modeOption.SelectId(args.Id);
            if (args.Id >= 0 && args.Id < _modes.Count)
            {
                _mode = _modes[args.Id].Id;
                ApplyModeAddress(args.Id);
            }
            UpdateModeDescription();
            RefreshOwnerLabels();
            UpdateValueLabels();
        };
        page.AddChild(_modeOption);

        _modeDescLabel.HorizontalExpand = true;
        page.AddChild(_modeDescLabel);

        page.AddChild(MakeFieldLabel("ПОЛ"));
        _sexOption.AddItem("Женский", 0);
        _sexOption.AddItem("Мужской", 1);
        _sexOption.AddItem("Неопределённый", 2);
        _sexOption.MinHeight = 28;
        _sexOption.HorizontalExpand = true;
        _sexOption.StyleBoxOverride = MakeBox("#0B1729", "#FF3CAC", 1f, 5f);
        _sexOption.OnItemSelected += args => _sexOption.SelectId(args.Id);
        page.AddChild(_sexOption);
        page.AddChild(MakeText("Влияет на голос и обращение.", MutedText));

        return WrapPageScroll(page);
    }

    private Control BuildOwnerPage()
    {
        var page = MakePage("Владелец", "Привязка ID-карты и задержка ответа.");

        var ownerPanel = new PanelContainer
        {
            PanelOverride = MakeBox("#0B1729", "#FFD166", 1f, 7f),
            HorizontalExpand = true,
        };
        page.AddChild(ownerPanel);
        var ownerBox = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            HorizontalExpand = true,
        };
        ownerPanel.AddChild(ownerBox);
        _ownerNameLabel.HorizontalExpand = true;
        ownerBox.AddChild(_ownerNameLabel);

        var ownerButtons = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalExpand = true,
        };
        ownerBox.AddChild(ownerButtons);
        var bindButton = MakeButton("Привязать ID", "#5BFF9E", "#0D2B1E", Color.FromHex("#B8FFD9"), compact: true);
        bindButton.HorizontalExpand = true;
        bindButton.OnPressed += _ => OnBindOwner?.Invoke();
        ownerButtons.AddChild(bindButton);
        var unbindButton = MakeButton("Отвязать", "#FF6B6B", "#2A1014", Color.FromHex("#FFB3B3"), compact: true);
        unbindButton.HorizontalExpand = true;
        unbindButton.OnPressed += _ => OnUnbindOwner?.Invoke();
        ownerButtons.AddChild(unbindButton);

        page.AddChild(MakeText("ID-карта должна быть в руке или слоте ID.", MutedText));

        page.AddChild(MakeFieldLabel("ЗАДЕРЖКА ОТВЕТА"));
        var replyRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalExpand = true,
        };
        page.AddChild(replyRow);
        StyleSlider(_replyCooldownSlider, 0, 120, 1);
        _replyCooldownSlider.HorizontalExpand = true;
        _replyCooldownSlider.OnValueChanged += _ => UpdateValueLabels();
        replyRow.AddChild(_replyCooldownSlider);
        _replyCooldownValue.FontOverride = _fontBold;
        _replyCooldownValue.FontColorOverride = Cyan;
        _replyCooldownValue.MinWidth = 48;
        replyRow.AddChild(_replyCooldownValue);
        page.AddChild(MakeText("Задержка между ответами робота.", MutedText));

        return WrapPageScroll(page);
    }

    private BoxContainer MakePage(string title, string subtitle)
    {
        var box = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 5,
            HorizontalExpand = true,
            VerticalExpand = true,
            Margin = new Thickness(2),
        };
        box.AddChild(MakeHeading(title, Cyan));
        box.AddChild(MakeText(subtitle, MutedText));
        return box;
    }

    private Control WrapPageScroll(BoxContainer box)
    {
        box.VerticalExpand = true;
        var scroll = new ScrollContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            HScrollEnabled = false,
            ReturnMeasure = true,
            Children = { box },
        };
        return scroll;
    }

    private CheckBox ConfigureCheck(CheckBox check, string label, string tooltip)
    {
        check.Text = label;
        check.ToolTip = tooltip;
        check.Label.FontOverride = _fontBold;
        check.Label.FontColorOverride = SoftText;
        check.Label.ClipText = false;
        check.ClipText = false;
        check.MinHeight = 22;
        check.Margin = new Thickness(0, 2, 0, 0);
        check.HorizontalExpand = true;
        return check;
    }

    private void StyleSlider(Slider slider, float min, float max, float step)
    {
        slider.MinValue = min;
        slider.MaxValue = max;
        slider.Step = step;
        slider.Rounded = true;
        slider.MinHeight = 22;
        slider.BackgroundStyleBoxOverride = MakeBox("#0E1C2E", "#123247", 1f, 2f);
        slider.FillStyleBoxOverride = MakeBox("#1DE9FF", "#1DE9FF", 0f, 2f);
        slider.GrabberStyleBoxOverride = MakeBox("#FF3CAC", "#FF3CAC", 1f, 3f);
    }

    private void SelectPage(int index)
    {
        for (var i = 0; i < _pages.Count; i++)
        {
            var selected = i == index;
            _pages[i].Visible = selected;
            if (i < _navButtons.Count)
            {
                var button = _navButtons[i];
                button.Pressed = selected;
                button.StyleBoxOverride = MakeBox(selected ? "#123A55" : "#0A1728",
                    selected ? "#1DE9FF" : "#163A54", 1f, 5f);
            }
        }
    }

    private void ApplyModeAddress(int index)
    {
        if (index < 0 || index >= _modes.Count)
            return;

        var preset = _modes[index].AddressName;
        if (!string.IsNullOrWhiteSpace(preset))
            _addressEdit.SetText(preset);
    }

    private string GetSelectedModeName()
    {
        if (_modes.Count > 0)
        {
            var idx = Math.Clamp(_modeOption.SelectedId, 0, _modes.Count - 1);
            if (!string.IsNullOrWhiteSpace(_modes[idx].Name))
                return _modes[idx].Name;
        }

        return "Компаньон";
    }

    private string GetSelectedOwnerRole()
    {
        if (_modes.Count > 0)
        {
            var idx = Math.Clamp(_modeOption.SelectedId, 0, _modes.Count - 1);
            var role = _modes[idx].OwnerRole;
            if (!string.IsNullOrWhiteSpace(role))
                return role;
        }

        return "владелец";
    }

    private static string Capitalize(string text)
    {
        if (string.IsNullOrEmpty(text) || char.IsUpper(text[0]))
            return text;

        var chars = text.ToCharArray();
        chars[0] = char.ToUpperInvariant(chars[0]);
        return new string(chars);
    }

    private void UpdateModeDescription()
    {
        if (_modes.Count == 0)
        {
            SetText(_modeDescLabel, string.Empty);
            return;
        }

        var idx = Math.Clamp(_modeOption.SelectedId, 0, _modes.Count - 1);
        var desc = _modes[idx].Description;
        if (string.IsNullOrWhiteSpace(desc))
            desc = _modes[idx].Name;
        SetText(_modeDescLabel, desc, SoftText);
    }

    private void RefreshOwnerLabels()
    {
        var role = Capitalize(GetSelectedOwnerRole());
        var value = string.IsNullOrWhiteSpace(_ownerName) ? "не привязан" : _ownerName;
        SetText(_ownerLabel, $"{role}: {value}", Amber);
        SetText(_ownerNameLabel, string.IsNullOrWhiteSpace(_ownerName)
            ? $"{role} не привязан"
            : $"{role}: {_ownerName}", Amber);
    }

    private void UpdateValueLabels()
    {
        _replyCooldownValue.Text = $"{(int) _replyCooldownSlider.Value} с";
        _hearingValue.Text = $"{(int) _hearingSlider.Value} кл.";
        _hologram.SetStatus(_battery, _nameEdit.Text ?? string.Empty, GetSelectedModeName());
    }

    private void SetToast(string text, Color? color = null)
    {
        SetText(_toastLabel, text, color ?? Amber);
    }

    private void ApplyPressed()
    {
        var customPrompt = Rope.Collapse(_promptEdit.TextRope).Trim();
        if (customPrompt.Length > CustomPromptMaxLength)
            customPrompt = customPrompt[..CustomPromptMaxLength].TrimEnd();

        var message = new RobotCompanionConfigUpdateMessage
        {
            EntityName = _nameEdit.Text ?? string.Empty,
            AddressName = _addressEdit.Text ?? string.Empty,
            CustomPrompt = customPrompt,
            Mode = _modes.Count > 0
                ? _modes[Math.Clamp(_modeOption.SelectedId, 0, _modes.Count - 1)].Id
                : "companion",
            Sex = SexIds[Math.Clamp(_sexOption.SelectedId, 0, SexIds.Length - 1)],
            RespondToSpeech = _respondCheck.Pressed,
            AllowFollowOrders = _ordersCheck.Pressed,
            AllowDrinks = _drinksCheck.Pressed,
            AllowFood = _foodCheck.Pressed,
            AllowEmotes = _emotesCheck.Pressed,
            FleeFromHostiles = _fleeCheck.Pressed,
            ReportBattery = _batteryCheck.Pressed,
            ReportDamage = _damageCheck.Pressed,
            ReplyCooldown = _replyCooldownSlider.Value,
            HearingRange = _hearingSlider.Value,
        };

        _forceFormApply = true;
        SetToast("Запись настроек...", MutedText);
        OnApply?.Invoke(message);
    }

    private bool ModesDiffer(List<RobotCompanionModeData> incoming)
    {
        if (incoming.Count != _modes.Count)
            return true;

        for (var i = 0; i < incoming.Count; i++)
        {
            var a = incoming[i];
            var b = _modes[i];
            if (!string.Equals(a.Id, b.Id, StringComparison.Ordinal) ||
                !string.Equals(a.Name, b.Name, StringComparison.Ordinal) ||
                !string.Equals(a.Description, b.Description, StringComparison.Ordinal) ||
                !string.Equals(a.OwnerRole, b.OwnerRole, StringComparison.Ordinal) ||
                !string.Equals(a.AddressName, b.AddressName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private void ApplyModes(List<RobotCompanionModeData> incoming, string selectedMode)
    {
        _modes.Clear();
        if (incoming.Count > 0)
            _modes.AddRange(incoming);
        else
            _modes.Add(new RobotCompanionModeData { Id = "companion", Name = "Компаньон" });

        _modeOption.Clear();
        for (var i = 0; i < _modes.Count; i++)
            _modeOption.AddItem(_modes[i].Name, i);

        SelectMode(selectedMode);
    }

    private void SelectMode(string modeId)
    {
        if (_modes.Count == 0)
            return;

        var idx = _modes.FindIndex(m => string.Equals(m.Id, modeId, StringComparison.OrdinalIgnoreCase));
        if (idx < 0)
            idx = 0;
        _modeOption.SelectId(idx);
        _mode = _modes[idx].Id;
        UpdateModeDescription();
        RefreshOwnerLabels();
    }

    private bool ConfigDiffers(RobotCompanionConfigState state)
    {
        if (!_formLoaded)
            return true;

        return !string.Equals(_snapEntityName, state.EntityName ?? string.Empty, StringComparison.Ordinal) ||
               !string.Equals(_snapAddressName, state.AddressName ?? string.Empty, StringComparison.Ordinal) ||
               !string.Equals(_snapCustomPrompt, state.CustomPrompt ?? string.Empty, StringComparison.Ordinal) ||
               !string.Equals(_snapMode, state.Mode ?? string.Empty, StringComparison.Ordinal) ||
               !string.Equals(_snapSex, state.Sex ?? string.Empty, StringComparison.Ordinal) ||
               !string.Equals(_snapOwnerName, state.OwnerName ?? string.Empty, StringComparison.Ordinal) ||
               _snapRespond != state.RespondToSpeech ||
               _snapOrders != state.AllowFollowOrders ||
               _snapDrinks != state.AllowDrinks ||
               _snapFood != state.AllowFood ||
               _snapEmotes != state.AllowEmotes ||
               _snapFlee != state.FleeFromHostiles ||
               _snapBatteryReport != state.ReportBattery ||
               _snapDamageReport != state.ReportDamage ||
               MathF.Abs(_snapReplyCooldown - state.ReplyCooldown) > 0.01f ||
               MathF.Abs(_snapHearing - state.HearingRange) > 0.01f;
    }

    private void SaveSnapshot(RobotCompanionConfigState state)
    {
        _formLoaded = true;
        _snapEntityName = state.EntityName ?? string.Empty;
        _snapAddressName = state.AddressName ?? string.Empty;
        _snapCustomPrompt = state.CustomPrompt ?? string.Empty;
        _snapMode = state.Mode ?? string.Empty;
        _snapSex = state.Sex ?? string.Empty;
        _snapOwnerName = state.OwnerName ?? string.Empty;
        _snapRespond = state.RespondToSpeech;
        _snapOrders = state.AllowFollowOrders;
        _snapDrinks = state.AllowDrinks;
        _snapFood = state.AllowFood;
        _snapEmotes = state.AllowEmotes;
        _snapFlee = state.FleeFromHostiles;
        _snapBatteryReport = state.ReportBattery;
        _snapDamageReport = state.ReportDamage;
        _snapReplyCooldown = state.ReplyCooldown;
        _snapHearing = state.HearingRange;
    }

    private void ApplyFormState(RobotCompanionConfigState state, bool modesChanged)
    {
        if (modesChanged)
            ApplyModes(state.AvailableModes, state.Mode ?? "companion");
        else
            SelectMode(state.Mode ?? "companion");

        _nameEdit.SetText(state.EntityName ?? string.Empty);
        _addressEdit.SetText(state.AddressName ?? string.Empty);
        _promptEdit.TextRope = new Rope.Leaf(state.CustomPrompt ?? string.Empty);

        var sexIndex = Array.IndexOf(SexIds, (state.Sex ?? string.Empty).ToLowerInvariant());
        if (sexIndex >= 0)
            _sexOption.SelectId(sexIndex);

        _respondCheck.Pressed = state.RespondToSpeech;
        _ordersCheck.Pressed = state.AllowFollowOrders;
        _drinksCheck.Pressed = state.AllowDrinks;
        _foodCheck.Pressed = state.AllowFood;
        _emotesCheck.Pressed = state.AllowEmotes;
        _fleeCheck.Pressed = state.FleeFromHostiles;
        _batteryCheck.Pressed = state.ReportBattery;
        _damageCheck.Pressed = state.ReportDamage;

        _replyCooldownSlider.SetValueWithoutEvent(state.ReplyCooldown);
        _hearingSlider.SetValueWithoutEvent(state.HearingRange);

        _ownerName = state.OwnerName ?? string.Empty;
        RefreshOwnerLabels();
        UpdateValueLabels();
        SaveSnapshot(state);
    }

    public void UpdateState(RobotCompanionConfigState state)
    {
        var modesChanged = ModesDiffer(state.AvailableModes);
        if (ConfigDiffers(state) || modesChanged || _forceFormApply)
        {
            ApplyFormState(state, modesChanged);
            if (_forceFormApply)
                SetToast("Настройки сохранены.", Green);
            _forceFormApply = false;
        }

        _battery = state.HasBattery ? Math.Clamp(state.BatteryPercent, 0f, 100f) : 0f;
        _batteryLabel.Text = state.HasBattery ? $"{_battery:0}%" : "нет";
        _batteryBar.Value = _battery;
        _ejectBatteryButton.Disabled = !state.HasBattery;
        _insertBatteryButton.Disabled = state.HasBattery;

        var held = string.IsNullOrWhiteSpace(state.HeldItems) ? "руки пусты" : state.HeldItems;
        var status = $"Повреждения: {(string.IsNullOrWhiteSpace(state.DamageSummary) ? "нет данных" : state.DamageSummary)}\n" +
                     $"В руках: {held}\n" +
                     $"Слух: {state.HearingRange:0} кл.   Задержка: {state.ReplyCooldown:0} с";
        SetText(_statusLabel, status, SoftText);

        _hologram.SetStatus(_battery, state.EntityName ?? string.Empty, GetSelectedModeName());
        UpdateValueLabels();
    }
}

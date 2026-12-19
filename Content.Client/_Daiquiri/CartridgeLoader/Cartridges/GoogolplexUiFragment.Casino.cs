using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using Content.Client.Resources;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared.CartridgeLoader;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.IoC;
using Robust.Shared.Maths;
using Robust.Shared.Timing;
using Color = Robust.Shared.Maths.Color;
using Timer = Robust.Shared.Timing.Timer;

namespace Content.Client._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class GoogolplexUiFragment
{
    private const string CasinoDefaultColor = "#FFD43B";
    private const string CasinoPanelColor = "#0B2A1C";
    private const string CasinoButtonColor = "#145239";
    private const string CasinoAccentColor = "#FFC42E";

    private static readonly int[] CasinoBets = { 10, 25, 50, 100, 250, 500 };
    private static readonly int[] CasinoDeposits = { 100, 500, 1000, 2500 };

    private static readonly string[] CasinoSlotIds =
    {
        "clover", "bar", "bell", "grape", "lemon", "cherry", "blank",
    };

    private static readonly (string Id, string Value)[] CasinoPaytable =
    {
        ("clover", "×3"),
        ("bar", "×2"),
        ("bell", "×1.5"),
        ("grape", "×1.5"),
        ("lemon", "×0.5"),
        ("cherry", "×0.5"),
    };

    private static readonly string[] CasinoSpinSymbols =
    {
        "clover", "bar", "bell", "grape", "lemon", "cherry",
    };

    private static readonly (string Texture, string Name, string Multiplier)[] CasinoPatterns =
    {
        ("pattern_hor", "HOR", "×1"),
        ("pattern_ver", "VER", "×1"),
        ("pattern_diag", "DIAG", "×1"),
        ("pattern_hor_l", "HOR-L", "×2"),
        ("pattern_hor_xl", "HOR-XL", "×3"),
        ("pattern_zig", "ZIG", "×4"),
        ("pattern_zag", "ZAG", "×4"),
        ("pattern_above", "ABOVE", "×7"),
        ("pattern_below", "BELOW", "×7"),
        ("pattern_eye", "EYE", "×8"),
        ("pattern_jackpot", "JACKPOT", "×10"),
    };

    private const int CasinoReelCount = 5;
    private const int CasinoRowCount = 3;
    private const int CasinoSpinStopDelayMs = 1100;
    private const int CasinoSpinStopStaggerMs = 330;

    private int _casinoBalance;
    private int _casinoCredits;
    private string _casinoTab = "slots";
    private int _casinoBet = 50;
    private string[,] _casinoReels =
    {
        { "clover", "bar", "bell" },
        { "grape", "lemon", "cherry" },
        { "bell", "bar", "clover" },
        { "cherry", "lemon", "grape" },
        { "lemon", "bell", "bar" },
    };
    private string _casinoResultText = string.Empty;
    private string _casinoResultColor = CasinoDefaultColor;
    private string _casinoResultGame = string.Empty;
    private int _casinoToastGeneration;

    private readonly List<CasinoReelControl> _casinoReelViews = new();
    private readonly List<(TextureRect Icon, Label Label)> _casinoPaytableViews = new();
    private readonly List<(Label Bulb, Color Base)> _casinoBulbViews = new();
    private CasinoLeverControl? _casinoLeverButton;
    private Button? _casinoSpinButton;
    private Texture[]? _casinoLeverFrames;
    private int _casinoPaytableAnimGeneration;
    private float _casinoPaytableAnimPhase;

    private bool _casinoSlotsSpinning;
    private int _casinoSlotsGeneration;
    private bool _casinoSlotsPending;
    private string[,] _casinoPendingReels = new string[CasinoReelCount, CasinoRowCount];
    private int _casinoPendingBet;
    private int _casinoPendingPayout;
    private string _casinoPendingMessage = string.Empty;
    private string _casinoPendingResultText = string.Empty;
    private string _casinoPendingResultColor = CasinoDefaultColor;
    private readonly bool[] _casinoReelStopStarted = new bool[CasinoReelCount];
    private readonly bool[] _casinoReelStopFinished = new bool[CasinoReelCount];
    private long _casinoSpinAnimLastMs;
    private long _casinoSlotsResultMs;
    private IGameTiming? _casinoTiming;

    private IGameTiming CasinoTiming => _casinoTiming ??= IoCManager.Resolve<IGameTiming>();
    private long CasinoNowMs => (long) CasinoTiming.RealTime.TotalMilliseconds;

    private void SetupCasinoPage()
    {
        CasinoPage.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#090606"),
        };

        CasinoHeader.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#140D0D"),
            BorderColor = Color.FromHex("#FFB000"),
            BorderThickness = new Thickness(0, 0, 0, 2),
        };

        CasinoLogoLabel.FontOverride = _bigFont;
        CasinoLogoLabel.FontColorOverride = Color.FromHex("#FFB000");

        CasinoBalanceLabel.FontOverride = _smallPixelFont;
        CasinoBalanceLabel.FontColorOverride = Color.FromHex("#FFD34E");

        CasinoCreditsLabel.FontOverride = _smallPixelFont;
        CasinoCreditsLabel.FontColorOverride = Color.FromHex("#8FD9A8");

        CasinoBackButton.TextureNormal = _resourceCache.GetTexture("/Textures/Interface/home.png");
        CasinoBackButton.Modulate = Color.FromHex("#FFB000");
        CasinoBackButton.OnPressed += _ => ShowSearchPage();

        CasinoToast.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#1E1210"),
            BorderColor = Color.FromHex("#FFB000"),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 6,
            ContentMarginRightOverride = 6,
        };
        CasinoToastLabel.FontOverride = _smallPixelFont;
        CasinoToastLabel.FontColorOverride = Color.FromHex("#FFD34E");
        CasinoToast.Visible = false;

        CasinoTabs.Visible = false;

        BuildCasinoTabs();
        BuildCasinoBankRow();
        BuildCasinoContent();
        UpdateCasinoHeader();
    }

    private void ShowCasinoPage()
    {
        CancelChessLink();
        _progressCts?.Cancel();
        StopSearchLoading();
        PlayTransition();
        SearchProgress.Visible = false;
        ResultsPage.Visible = false;
        StarWayPage.Visible = false;
        SitesPage.Visible = false;
        ChessPage.Visible = false;
        ChessGamePage.Visible = false;
        ChessFriendPage.Visible = false;
        ChessBotPage.Visible = false;
        ErrorPage.Visible = false;
        _meBooksPage.Visible = false;
        _ntTimesPage.Visible = false;
        _snakePage.Visible = false;
        ColdBerriesPage.Visible = false;
        CasinoPage.Visible = true;
        SearchPanel.Visible = false;
        Tabs.Visible = false;
        Wordmark.Visible = false;
        TopSpacer.Visible = false;
        BottomSpacer.Visible = false;
        _currentStarWayBoardCode = null;
        _currentStarWayThreadId = 0;
        _currentStarWayParentId = -1;
        _awaitingSubthread = false;
        StarWayComposer.Visible = false;
        CloseSubthreadCreator();
        _isEmojiPickerOpen = false;
        StarWayEmojiPicker.Visible = false;

        SetAddress("luckpit.nt");
        _casinoToastGeneration++;
        CasinoToast.Visible = false;
        _casinoResultText = string.Empty;
        _casinoResultGame = string.Empty;
        _casinoTab = "slots";
        CancelCasinoSlotsSpin();

        BuildCasinoTabs();
        BuildCasinoBankRow();
        BuildCasinoContent();
        UpdateCasinoHeader();
        SendCasinoMessage(CasinoUiAction.RequestState);
    }

    public void OnCasinoStateReceived(CasinoUiState state)
    {
        _casinoBalance = state.Balance;
        _casinoCredits = state.Credits;

        if (state.Game == "slots" && _casinoSlotsSpinning)
        {
            if (!state.Success || string.IsNullOrEmpty(state.Result))
            {
                CancelCasinoSlotsSpin();
                UpdateCasinoHeader();
                if (!CasinoPage.Visible)
                    return;

                BuildCasinoContent();
                BuildCasinoBankRow();
                if (!string.IsNullOrEmpty(state.Message))
                    ShowCasinoToast(_localization.GetString(state.Message), false);
                return;
            }

            PrepareCasinoSlotsPending(state);
            UpdateCasinoHeader();
            if (!CasinoPage.Visible)
                return;

            BuildCasinoBankRow();
            return;
        }

        if (!string.IsNullOrEmpty(state.Game))
            ApplyCasinoResult(state);

        UpdateCasinoHeader();

        if (!CasinoPage.Visible)
            return;

        BuildCasinoContent();
        BuildCasinoBankRow();

        if (string.IsNullOrEmpty(state.Message))
            return;

        var text = _localization.GetString(
            state.Message,
            ("amount", state.Bet),
            ("bet", state.Bet),
            ("payout", state.Payout),
            ("balance", state.Balance),
            ("credits", state.Credits));

        ShowCasinoToast(text, state.Success && !state.Message.EndsWith("-lose", StringComparison.Ordinal));
    }

    private void ApplyCasinoResult(CasinoUiState state)
    {
        _casinoResultGame = state.Game;

        switch (state.Game)
        {
            case "slots":
            {
                ParseCasinoReels(state.Result, _casinoReels);
                SetCasinoSlotsResult(state.Payout, state.Bet);
                break;
            }
            case "roulette":
            {
                var parts = state.Result.Split('|');
                var number = parts.Length > 0 ? parts[0] : "0";
                var color = parts.Length > 1 ? parts[1] : "green";
                var colorKey = color switch
                {
                    "red" => "casino-color-red",
                    "black" => "casino-color-black",
                    _ => "casino-color-green",
                };
                _casinoResultText = _localization.GetString(
                    "casino-roulette-result",
                    ("number", number),
                    ("color", _localization.GetString(colorKey)));
                _casinoResultColor = color switch
                {
                    "red" => "#FF6B6B",
                    "black" => "#D8D8D8",
                    _ => "#5CE08A",
                };
                break;
            }
            case "coinflip":
            {
                var key = state.Result == "heads" ? "casino-coinflip-result-heads" : "casino-coinflip-result-tails";
                _casinoResultText = _localization.GetString(key);
                _casinoResultColor = state.Payout > 0 ? "#7CFC9A" : "#FF7A7A";
                break;
            }
            case "dice":
            {
                _casinoResultText = _localization.GetString("casino-dice-result", ("number", state.Result));
                _casinoResultColor = state.Payout > 0 ? "#7CFC9A" : "#FF7A7A";
                break;
            }
        }
    }

    private void SetCasinoSlotsResult(int payout, int bet)
    {
        _casinoResultText = payout > bet
            ? _localization.GetString("casino-slots-result-win", ("payout", payout))
            : payout == bet
                ? _localization.GetString("casino-slots-result-push")
                : _localization.GetString("casino-slots-result-lose");
        _casinoResultColor = payout > bet ? "#7CFC9A" : payout == bet ? "#FFE08A" : "#FF7A7A";
    }

    private void PrepareCasinoSlotsPending(CasinoUiState state)
    {
        ParseCasinoReels(state.Result, _casinoPendingReels);

        _casinoPendingBet = state.Bet;
        _casinoPendingPayout = state.Payout;
        _casinoPendingMessage = state.Message;
        _casinoSlotsPending = true;
        _casinoSlotsResultMs = CasinoNowMs;

        _casinoPendingResultText = state.Payout > state.Bet
            ? _localization.GetString("casino-slots-result-win", ("payout", state.Payout))
            : state.Payout == state.Bet
                ? _localization.GetString("casino-slots-result-push")
                : _localization.GetString("casino-slots-result-lose");
        _casinoPendingResultColor = state.Payout > state.Bet ? "#7CFC9A" : state.Payout == state.Bet ? "#FFE08A" : "#FF7A7A";
    }

    private void CancelCasinoSlotsSpin()
    {
        _casinoSlotsSpinning = false;
        _casinoSlotsPending = false;
        _casinoSlotsGeneration++;
    }

    private void StartCasinoSlotsSpin()
    {
        if (_casinoSlotsSpinning)
            return;

        if (_casinoBalance < _casinoBet)
        {
            ShowCasinoToast(_localization.GetString("casino-error-insufficient-balance"), false);
            return;
        }

        _casinoSlotsSpinning = true;
        _casinoSlotsPending = false;
        _casinoResultText = string.Empty;
        _casinoResultGame = string.Empty;
        _casinoSlotsResultMs = 0;

        for (var i = 0; i < CasinoReelCount; i++)
        {
            _casinoReelStopStarted[i] = false;
            _casinoReelStopFinished[i] = false;
        }

        foreach (var reel in _casinoReelViews)
            reel.StartSpin();

        if (_casinoSpinButton != null)
        {
            _casinoSpinButton.Disabled = true;
            _casinoSpinButton.Text = _localization.GetString("casino-slots-spinning");
        }

        if (_casinoLeverButton != null)
            _casinoLeverButton.CanPull = false;

        var generation = ++_casinoSlotsGeneration;
        _casinoSpinAnimLastMs = CasinoNowMs;
        Timer.Spawn(TimeSpan.FromMilliseconds(16), () => TickCasinoSlots(generation));
        SendCasinoMessage(CasinoUiAction.SpinSlots, _casinoBet);
    }

    private void TickCasinoSlots(int generation)
    {
        if (!_casinoSlotsSpinning || generation != _casinoSlotsGeneration)
            return;

        var now = CasinoNowMs;
        var dt = Math.Clamp((now - _casinoSpinAnimLastMs) / 1000f, 0.001f, 0.05f);
        _casinoSpinAnimLastMs = now;

        var allFinished = _casinoSlotsPending && _casinoReelViews.Count > 0;
        for (var i = 0; i < _casinoReelViews.Count && i < CasinoReelCount; i++)
        {
            var reel = _casinoReelViews[i];
            if (!_casinoReelStopStarted[i] && _casinoSlotsPending &&
                now - _casinoSlotsResultMs >= CasinoSpinStopDelayMs + i * CasinoSpinStopStaggerMs)
            {
                _casinoReelStopStarted[i] = true;
                var finals = new[]
                {
                    _casinoPendingReels[i, 0],
                    _casinoPendingReels[i, 1],
                    _casinoPendingReels[i, 2],
                };
                reel.StopSpin(finals);
            }

            reel.Update(dt);

            if (_casinoReelStopStarted[i] && !_casinoReelStopFinished[i] && reel.IsStopped)
            {
                _casinoReelStopFinished[i] = true;
                PlayGoogolplexSound("/Audio/_Daiquiri/Casino/slot_stop.ogg", -5f);
            }

            if (!_casinoReelStopFinished[i])
                allFinished = false;
        }

        if (allFinished)
        {
            FinishCasinoSlotsSpin();
            return;
        }

        Timer.Spawn(TimeSpan.FromMilliseconds(16), () => TickCasinoSlots(generation));
    }

    private void FinishCasinoSlotsSpin()
    {
        _casinoSlotsSpinning = false;
        _casinoSlotsPending = false;
        _casinoSlotsGeneration++;
        for (var c = 0; c < CasinoReelCount; c++)
        {
            for (var r = 0; r < CasinoRowCount; r++)
                _casinoReels[c, r] = _casinoPendingReels[c, r];
        }

        _casinoResultGame = "slots";
        _casinoResultText = _casinoPendingResultText;
        _casinoResultColor = _casinoPendingResultColor;

        if (_casinoPendingPayout > _casinoPendingBet)
        {
            var big = _casinoPendingPayout >= _casinoPendingBet * 10;
            PlayGoogolplexSound(
                big ? "/Audio/_Daiquiri/Casino/win_big.ogg" : "/Audio/_Daiquiri/Casino/win_small.ogg",
                big ? -3f : -5f);
        }
        else if (_casinoPendingPayout == _casinoPendingBet)
        {
            PlayGoogolplexSound("/Audio/_Daiquiri/Casino/slot_stop.ogg", -8f);
        }
        else
        {
            PlayGoogolplexSound("/Audio/_Daiquiri/Casino/lose.ogg", -9f);
        }

        var text = _localization.GetString(
            _casinoPendingMessage,
            ("payout", _casinoPendingPayout),
            ("bet", _casinoPendingBet));
        ShowCasinoToast(text, _casinoPendingPayout >= _casinoPendingBet);

        if (CasinoPage.Visible)
            BuildCasinoContent();
    }

    private static void ParseCasinoReels(string result, string[,] target)
    {
        var columns = result.Split('|');
        var oldFormat = columns.Length == 3 && !result.Contains(',');

        for (var c = 0; c < CasinoReelCount; c++)
        {
            var rows = !oldFormat && c < columns.Length ? columns[c].Split(',') : System.Array.Empty<string>();
            for (var r = 0; r < CasinoRowCount; r++)
            {
                string? raw = null;
                if (oldFormat)
                {
                    if (r == 1 && c < columns.Length)
                        raw = columns[c];
                }
                else if (r < rows.Length)
                {
                    raw = rows[r];
                }

                target[c, r] = NormalizeCasinoSymbol(raw);
            }
        }
    }

    private static string NormalizeCasinoSymbol(string? id)
    {
        if (string.IsNullOrEmpty(id))
            return "blank";

        foreach (var symbol in CasinoSlotIds)
        {
            if (symbol == id)
                return id;
        }

        return "blank";
    }

    private Texture CasinoSymbolTexture(string? id)
    {
        return _resourceCache.GetTexture($"/Textures/_Daiquiri/Googolplex/Casino/{NormalizeCasinoSymbol(id)}.png");
    }

    private void UpdateCasinoHeader()
    {
        CasinoBalanceLabel.Text = _localization.GetString("casino-balance", ("amount", _casinoBalance));
        CasinoCreditsLabel.Text = _localization.GetString("casino-account", ("amount", _casinoCredits));
    }

    private void ShowCasinoToast(string text, bool success)
    {
        var color = success ? Color.FromHex("#7CFC9A") : Color.FromHex("#FF8A8A");
        var border = success ? Color.FromHex(CasinoAccentColor) : Color.FromHex("#C0392B");

        CasinoToastLabel.Text = text;
        CasinoToastLabel.FontColorOverride = color;
        CasinoToast.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex(success ? "#123D2A" : "#3D1212"),
            BorderColor = border,
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 6,
            ContentMarginRightOverride = 6,
        };
        CasinoToast.Visible = true;

        var generation = ++_casinoToastGeneration;
        Timer.Spawn(TimeSpan.FromSeconds(4), () =>
        {
            if (generation == _casinoToastGeneration)
                CasinoToast.Visible = false;
        });
    }

    private void SendCasinoMessage(CasinoUiAction action, int bet = 0, string choice = "")
    {
        _boundUi?.SendMessage(new CartridgeUiMessage(new CasinoUiMessageEvent(action, bet, choice)));
    }

    private void PlayGoogolplexSound(string path, float volume = -5f)
    {
        _boundUi?.SendMessage(new CartridgeUiMessage(new GoogolplexSoundUiMessageEvent(path, volume)));
    }

    private Button MakeCasinoButton(string text, bool active, Action onPressed, bool expand = false, string? activeColor = null)
    {
        var button = new Button
        {
            Text = text,
            MinHeight = 28,
            HorizontalExpand = expand,
        };

        button.Label.FontOverride = _smallPixelFont;
        button.Label.FontColorOverride = active ? Color.FromHex("#1A0F05") : Color.FromHex("#FFE3A6");
        button.StyleBoxOverride = new StyleBoxFlat
        {
            BackgroundColor = active ? Color.FromHex(activeColor ?? "#E8A317") : Color.FromHex("#211614"),
            BorderColor = Color.FromHex("#8A6A3A"),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 8,
            ContentMarginRightOverride = 8,
            ContentMarginTopOverride = 4,
            ContentMarginBottomOverride = 4,
        };
        button.OnPressed += _ => onPressed();
        return button;
    }

    private void BuildCasinoTabs()
    {
        CasinoTabs.RemoveAllChildren();
        CasinoTabs.Visible = false;
    }

    private void BuildCasinoBankRow()
    {
        CasinoBankRow.RemoveAllChildren();

        CasinoBankRow.AddChild(new Label
        {
            Text = _localization.GetString("casino-bank-label"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#B8F5D0"),
            VerticalAlignment = VAlignment.Center,
        });

        foreach (var amount in CasinoDeposits)
        {
            var value = amount;
            CasinoBankRow.AddChild(MakeCasinoButton(
                _localization.GetString("casino-deposit-button", ("amount", value)),
                false,
                () => SendCasinoMessage(CasinoUiAction.Deposit, value)));
        }

        CasinoBankRow.AddChild(MakeCasinoButton(
            _localization.GetString("casino-withdraw-button"),
            false,
            () =>
            {
                if (_casinoBalance <= 0)
                {
                    ShowCasinoToast(_localization.GetString("casino-error-insufficient-balance"), false);
                    return;
                }

                SendCasinoMessage(CasinoUiAction.Withdraw, _casinoBalance);
            }));
    }

    private void BuildCasinoContent()
    {
        CasinoContent.RemoveAllChildren();
        _casinoReelViews.Clear();
        _casinoLeverButton = null;
        _casinoSpinButton = null;

        var betRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 6,
        };
        betRow.AddChild(new Label
        {
            Text = _localization.GetString("casino-bet-label"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#B8F5D0"),
            VerticalAlignment = VAlignment.Center,
        });

        foreach (var bet in CasinoBets)
        {
            var value = bet;
            var betButton = MakeCasinoButton(value.ToString(), _casinoBet == value, () =>
            {
                _casinoBet = value;
                BuildCasinoContent();
            });
            betButton.Disabled = _casinoSlotsSpinning;
            betRow.AddChild(betButton);
        }

        CasinoContent.AddChild(betRow);

        switch (_casinoTab)
        {
            case "slots":
                BuildCasinoSlots();
                break;
            case "roulette":
                BuildCasinoRoulette();
                break;
            case "coinflip":
                BuildCasinoCoinflip();
                break;
            case "dice":
                BuildCasinoDice();
                break;
        }

        if (_casinoResultGame == _casinoTab && !string.IsNullOrEmpty(_casinoResultText))
        {
            var big = _casinoTab == "slots" && _casinoResultColor == "#7CFC9A";
            CasinoContent.AddChild(new Label
            {
                Text = _casinoResultText,
                FontOverride = big ? _pixelFont : _smallPixelFont,
                FontColorOverride = Color.FromHex(_casinoResultColor),
                HorizontalAlignment = HAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0),
            });
        }
    }

    private Control MakeCasinoBulb(Color color)
    {
        var bulb = new Label
        {
            Text = "●",
            FontOverride = null,
            FontColorOverride = Color.FromHex("#2A2220"),
            Margin = new Thickness(1, 0, 1, 0),
        };
        _casinoBulbViews.Add((bulb, color));
        return bulb;
    }

    private void BuildCasinoSlots()
    {
        var cabinet = new PanelContainer
        {
            HorizontalAlignment = HAlignment.Center,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#120A0A"),
                BorderColor = Color.FromHex("#C89B3C"),
                BorderThickness = new Thickness(3),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
                ContentMarginTopOverride = 4,
                ContentMarginBottomOverride = 6,
            },
        };

        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SeparationOverride = 3,
        };

        _casinoBulbViews.Clear();
        var marquee = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            SeparationOverride = 0,
        };
        var bulbColors = new[]
        {
            Color.FromHex("#FF4B3E"), Color.FromHex("#FFB000"), Color.FromHex("#FFD34E"),
            Color.FromHex("#7FD67A"), Color.FromHex("#53B8FF"),
        };
        for (var i = 0; i < 15; i++)
            marquee.AddChild(MakeCasinoBulb(bulbColors[i % bulbColors.Length]));

        root.AddChild(marquee);

        var middle = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            SeparationOverride = 8,
        };

        var symbolTextures = new Dictionary<string, Texture>();
        foreach (var id in CasinoSlotIds)
            symbolTextures[id] = CasinoSymbolTexture(id);

        var reelsRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 3,
            VerticalAlignment = VAlignment.Center,
        };

        for (var c = 0; c < CasinoReelCount; c++)
        {
            var finals = new[]
            {
                NormalizeCasinoSymbol(_casinoReels[c, 0]),
                NormalizeCasinoSymbol(_casinoReels[c, 1]),
                NormalizeCasinoSymbol(_casinoReels[c, 2]),
            };
            var reel = new CasinoReelControl(symbolTextures, CasinoSpinSymbols, finals)
            {
                VerticalAlignment = VAlignment.Center,
            };
            _casinoReelViews.Add(reel);
            reelsRow.AddChild(reel);
        }

        var reelsFrame = new PanelContainer
        {
            VerticalAlignment = VAlignment.Center,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#050707"),
                BorderColor = Color.FromHex("#7A5C2E"),
                BorderThickness = new Thickness(2),
                ContentMarginLeftOverride = 0,
                ContentMarginRightOverride = 0,
                ContentMarginTopOverride = 0,
                ContentMarginBottomOverride = 0,
            },
        };
        reelsFrame.AddChild(reelsRow);
        middle.AddChild(reelsFrame);

        var canSpin = _casinoBalance >= _casinoBet && !_casinoSlotsSpinning;
        var lever = new CasinoLeverControl(GetCasinoLeverFrames())
        {
            CanPull = canSpin,
            VerticalAlignment = VAlignment.Center,
            ToolTip = _localization.GetString("casino-slots-lever"),
        };
        lever.OnPulled += () =>
        {
            if (!_casinoSlotsSpinning)
                StartCasinoSlotsSpin();
        };
        _casinoLeverButton = lever;
        middle.AddChild(lever);

        var boards = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SeparationOverride = 3,
            VerticalAlignment = VAlignment.Center,
        };

        _casinoPaytableViews.Clear();
        var paytable = new GridContainer
        {
            Columns = 3,
            HorizontalAlignment = HAlignment.Center,
            HSeparationOverride = 5,
            VSeparationOverride = 1,
        };

        foreach (var (id, value) in CasinoPaytable)
        {
            var item = new BoxContainer
            {
                Orientation = LayoutOrientation.Horizontal,
                SeparationOverride = 1,
                VerticalAlignment = VAlignment.Center,
            };
            var icon = new TextureRect
            {
                Texture = CasinoSymbolTexture(id),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                MinSize = new Vector2(18, 18),
                MaxSize = new Vector2(18, 18),
            };
            var label = new Label
            {
                Text = value,
                FontOverride = _smallPixelFont,
                FontColorOverride = Color.FromHex("#FFD34E"),
                VerticalAlignment = VAlignment.Center,
            };
            item.AddChild(icon);
            item.AddChild(label);
            paytable.AddChild(item);
            _casinoPaytableViews.Add((icon, label));
        }

        var paytablePanel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#140D0B"),
                BorderColor = Color.FromHex("#5E4530"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 4,
                ContentMarginRightOverride = 4,
                ContentMarginTopOverride = 2,
                ContentMarginBottomOverride = 2,
            },
        };
        paytablePanel.AddChild(paytable);
        boards.AddChild(paytablePanel);
        StartCasinoPaytableAnimation();

        var patterns = new GridContainer
        {
            Columns = 3,
            HorizontalAlignment = HAlignment.Center,
            HSeparationOverride = 4,
            VSeparationOverride = 1,
        };

        foreach (var (texture, name, multiplier) in CasinoPatterns)
        {
            var item = new BoxContainer
            {
                Orientation = LayoutOrientation.Horizontal,
                SeparationOverride = 1,
                VerticalAlignment = VAlignment.Center,
                ToolTip = $"{name} {multiplier}",
            };
            item.AddChild(new TextureRect
            {
                Texture = _resourceCache.GetTexture($"/Textures/_Daiquiri/Googolplex/Casino/{texture}.png"),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                MinSize = new Vector2(34, 19),
                MaxSize = new Vector2(34, 19),
            });
            item.AddChild(new Label
            {
                Text = multiplier,
                FontOverride = _smallPixelFont,
                FontColorOverride = Color.FromHex("#FFD34E"),
                VerticalAlignment = VAlignment.Center,
            });
            patterns.AddChild(item);
        }

        var patternsPanel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#140D0B"),
                BorderColor = Color.FromHex("#5E4530"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 4,
                ContentMarginRightOverride = 4,
                ContentMarginTopOverride = 2,
                ContentMarginBottomOverride = 2,
            },
        };
        patternsPanel.AddChild(patterns);
        boards.AddChild(patternsPanel);
        middle.AddChild(boards);

        root.AddChild(middle);

        var spinButton = MakeCasinoButton(
            _casinoSlotsSpinning
                ? _localization.GetString("casino-slots-spinning")
                : _localization.GetString("casino-slots-spin", ("bet", _casinoBet)),
            true,
            () =>
            {
                if (!_casinoSlotsSpinning)
                {
                    StartCasinoSlotsSpin();
                    _casinoLeverButton?.PlayAutoPull();
                }
            },
            expand: true,
            activeColor: "#C8891A");
        spinButton.MinHeight = 34;
        spinButton.Label.FontOverride = _pixelFont;
        spinButton.Disabled = _casinoSlotsSpinning || !canSpin;
        _casinoSpinButton = spinButton;
        root.AddChild(spinButton);

        root.AddChild(new Label
        {
            Text = _localization.GetString("casino-slots-rules"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#A8946F"),
            HorizontalAlignment = HAlignment.Center,
        });

        cabinet.AddChild(root);
        CasinoContent.AddChild(cabinet);
    }

    private Texture[] GetCasinoLeverFrames()
    {
        if (_casinoLeverFrames != null)
            return _casinoLeverFrames;

        var frames = new Texture[36];
        for (var i = 0; i < frames.Length; i++)
            frames[i] = _resourceCache.GetTexture($"/Textures/_Daiquiri/Googolplex/Casino/lever_{i:00}.png");

        _casinoLeverFrames = frames;
        return frames;
    }

    private void StartCasinoPaytableAnimation()
    {
        _casinoPaytableAnimGeneration++;
        _casinoPaytableAnimPhase = 0f;
        TickCasinoPaytableAnimation(_casinoPaytableAnimGeneration);
    }

    private void TickCasinoPaytableAnimation(int generation)
    {
        if (generation != _casinoPaytableAnimGeneration || !CasinoPage.Visible)
            return;

        _casinoPaytableAnimPhase += 0.6f;
        for (var i = 0; i < _casinoPaytableViews.Count; i++)
        {
            var (icon, label) = _casinoPaytableViews[i];
            var wave = 0.5f + 0.5f * MathF.Cos(_casinoPaytableAnimPhase - i * 0.95f);
            icon.Modulate = Color.InterpolateBetween(Color.FromHex("#9A9480"), Color.White, wave);
            label.Modulate = Color.InterpolateBetween(Color.FromHex("#9A8446"), Color.White, wave);
        }

        for (var i = 0; i < _casinoBulbViews.Count; i++)
        {
            var (bulb, baseColor) = _casinoBulbViews[i];
            var wave = 0.5f + 0.5f * MathF.Cos(_casinoPaytableAnimPhase * 2.6f - i * 0.75f);
            bulb.FontColorOverride = Color.InterpolateBetween(Color.FromHex("#2A2220"), baseColor, wave);
        }

        Timer.Spawn(TimeSpan.FromMilliseconds(50), () => TickCasinoPaytableAnimation(generation));
    }

    private void BuildCasinoRoulette()
    {
        var row = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0),
        };

        row.AddChild(MakeCasinoButton(
            _localization.GetString("casino-roulette-red", ("payout", 2)),
            false,
            () => SendCasinoMessage(CasinoUiAction.PlayRoulette, _casinoBet, "red"),
            expand: true,
            activeColor: "#C0392B"));
        row.AddChild(MakeCasinoButton(
            _localization.GetString("casino-roulette-black", ("payout", 2)),
            false,
            () => SendCasinoMessage(CasinoUiAction.PlayRoulette, _casinoBet, "black"),
            expand: true,
            activeColor: "#57606F"));
        row.AddChild(MakeCasinoButton(
            _localization.GetString("casino-roulette-green", ("payout", 36)),
            false,
            () => SendCasinoMessage(CasinoUiAction.PlayRoulette, _casinoBet, "green"),
            expand: true,
            activeColor: "#27AE60"));
        CasinoContent.AddChild(row);

        CasinoContent.AddChild(new Label
        {
            Text = _localization.GetString("casino-roulette-rules"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#8DB9A3"),
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0),
        });
    }

    private void BuildCasinoCoinflip()
    {
        var row = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0),
        };

        row.AddChild(MakeCasinoButton(
            _localization.GetString("casino-coinflip-heads"),
            false,
            () => SendCasinoMessage(CasinoUiAction.PlayCoinflip, _casinoBet, "heads"),
            expand: true));
        row.AddChild(MakeCasinoButton(
            _localization.GetString("casino-coinflip-tails"),
            false,
            () => SendCasinoMessage(CasinoUiAction.PlayCoinflip, _casinoBet, "tails"),
            expand: true));
        CasinoContent.AddChild(row);

        CasinoContent.AddChild(new Label
        {
            Text = _localization.GetString("casino-coinflip-rules"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#8DB9A3"),
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0),
        });
    }

    private void BuildCasinoDice()
    {
        var row = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0),
        };

        for (var i = 1; i <= 6; i++)
        {
            var pick = i;
            row.AddChild(MakeCasinoButton(
                pick.ToString(),
                false,
                () => SendCasinoMessage(CasinoUiAction.PlayDice, _casinoBet, pick.ToString()),
                expand: true));
        }

        CasinoContent.AddChild(row);

        CasinoContent.AddChild(new Label
        {
            Text = _localization.GetString("casino-dice-rules"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#8DB9A3"),
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0),
        });
    }

    private sealed class CasinoLeverControl : Control
    {
        private const float PullDistance = 76f;
        private const float PullThreshold = 0.82f;
        private const float SpringStiffness = 420f;
        private const float SpringDamping = 22.5f;
        private const float AutoPullDuration = 0.13f;

        private readonly Texture[] _frames;
        private readonly IGameTiming _timing = IoCManager.Resolve<IGameTiming>();
        private float _progress;
        private float _springVelocity;
        private bool _dragging;
        private bool _autoPulling;
        private float _autoPullElapsed;
        private float _dragStartY;
        private bool _canPull = true;
        private long _lastTickMs;
        private CancellationTokenSource? _animationCts;

        public event Action? OnPulled;

        public bool CanPull
        {
            get => _canPull;
            set
            {
                if (_canPull == value)
                    return;

                _canPull = value;
                Modulate = value ? Color.White : Color.FromHex("#666666");
                if (!value && _dragging)
                {
                    _dragging = false;
                    StartSpringBack();
                }
            }
        }

        public CasinoLeverControl(Texture[] frames)
        {
            _frames = frames;
            MouseFilter = MouseFilterMode.Stop;
            MinSize = new Vector2(48, 120);
            Modulate = Color.White;
        }

        public void PlayAutoPull()
        {
            StopAnimation();
            _dragging = false;
            _progress = 0f;
            _springVelocity = 0f;
            _autoPulling = true;
            _autoPullElapsed = 0f;
            StartAnimationLoop();
        }

        protected override Vector2 MeasureOverride(Vector2 availableSize)
        {
            return new Vector2(48, 120);
        }

        protected override void ExitedTree()
        {
            base.ExitedTree();
            StopAnimation();
        }

        protected override void ControlFocusExited()
        {
            base.ControlFocusExited();
            if (!_dragging)
                return;

            _dragging = false;
            StartSpringBack();
        }

        protected override void KeyBindDown(GUIBoundKeyEventArgs args)
        {
            base.KeyBindDown(args);
            if (args.Function != EngineKeyFunctions.UIClick || !CanPull || _dragging)
                return;

            StopAnimation();
            _dragging = true;
            _autoPulling = false;
            _springVelocity = 0f;
            _progress = 0.03f;
            _dragStartY = GlobalPosition.Y + args.RelativePosition.Y;
            args.Handle();
        }

        protected override void KeyBindUp(GUIBoundKeyEventArgs args)
        {
            base.KeyBindUp(args);
            if (args.Function != EngineKeyFunctions.UIClick || !_dragging)
                return;

            _dragging = false;
            var pulled = _progress >= PullThreshold && CanPull;
            StartSpringBack();
            args.Handle();
            if (pulled)
                OnPulled?.Invoke();
        }

        protected override void MouseMove(GUIMouseMoveEventArgs args)
        {
            base.MouseMove(args);
            if (!_dragging || !CanPull)
                return;

            var delta = args.GlobalPosition.Y - _dragStartY;
            _progress = Math.Clamp(0.03f + delta / PullDistance, 0f, 1f);
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);
            if (_frames.Length == 0)
                return;

            var index = GetFrameIndex(_progress);
            handle.DrawTextureRect(_frames[index], PixelSizeBox);
        }

        private static int GetFrameIndex(float progress)
        {
            if (progress < 0f)
                return Math.Clamp((int) MathF.Round((progress + 0.2f) / 0.04f), 0, 4);

            return 5 + Math.Clamp((int) MathF.Round(progress * 30f), 0, 30);
        }

        private void StartSpringBack()
        {
            StopAnimation();
            _autoPulling = false;
            _springVelocity = 0f;
            StartAnimationLoop();
        }

        private void StartAnimationLoop()
        {
            _lastTickMs = (long) _timing.RealTime.TotalMilliseconds;
            var cts = new CancellationTokenSource();
            _animationCts = cts;
            Timer.SpawnRepeating(TimeSpan.FromMilliseconds(16), () => TickAnimation(cts.Token), cts.Token);
        }

        private void StopAnimation()
        {
            if (_animationCts == null)
                return;

            _animationCts.Cancel();
            _animationCts.Dispose();
            _animationCts = null;
            _autoPulling = false;
        }

        private void TickAnimation(CancellationToken token)
        {
            if (token.IsCancellationRequested)
                return;

            var now = (long) _timing.RealTime.TotalMilliseconds;
            var dt = Math.Clamp((now - _lastTickMs) / 1000f, 0.001f, 0.05f);
            _lastTickMs = now;

            if (_autoPulling)
            {
                _autoPullElapsed += dt;
                var t = Math.Clamp(_autoPullElapsed / AutoPullDuration, 0f, 1f);
                _progress = t * t * (3f - 2f * t);
                if (t >= 1f)
                {
                    _autoPulling = false;
                    _springVelocity = 0f;
                }
                return;
            }

            var remaining = dt;
            while (remaining > 0f)
            {
                var step = MathF.Min(remaining, 0.01f);
                var accel = -SpringStiffness * _progress - SpringDamping * _springVelocity;
                _springVelocity += accel * step;
                _progress += _springVelocity * step;
                remaining -= step;
            }

            if (MathF.Abs(_progress) < 0.003f && MathF.Abs(_springVelocity) < 0.03f)
            {
                _progress = 0f;
                _springVelocity = 0f;
                _animationCts?.Cancel();
            }
        }
    }

    private sealed class CasinoReelControl : Control
    {
        private const float CellWidth = 42f;
        private const float CellHeight = 42f;
        private const float CellGap = 3f;
        private const float CellStep = CellHeight + CellGap;
        private const float ReelHeight = CellHeight * 3f + CellGap * 2f;
        private const float SpinSpeed = 1050f;
        private const float SpinAccelTime = 0.12f;
        private const float SettleDuration = 0.30f;
        private const int StripLength = 256;
        private const int StripBase = 128;

        private readonly Dictionary<string, Texture> _textures;
        private readonly string[] _spinSymbols;
        private readonly string[] _strip = new string[StripLength];
        private string[] _finalSymbols;
        private float _offset;
        private float _spinTime;
        private float _settleTime;
        private float _settleFrom;
        private float _settleTarget;
        private bool _spinning;
        private bool _settling;

        public bool IsStopped => !_spinning;

        public CasinoReelControl(Dictionary<string, Texture> textures, string[] spinSymbols, string[] finalSymbols)
        {
            _textures = textures;
            _spinSymbols = spinSymbols;
            _finalSymbols = (string[]) finalSymbols.Clone();
            RectClipContent = true;
            MinSize = new Vector2(CellWidth, ReelHeight);
        }

        public void StartSpin()
        {
            for (var i = 0; i < StripLength; i++)
                _strip[i] = _spinSymbols[Random.Shared.Next(_spinSymbols.Length)];

            _offset = 0f;
            _spinTime = 0f;
            _settleTime = 0f;
            _spinning = true;
            _settling = false;
        }

        public void StopSpin(string[] finalSymbols)
        {
            if (!_spinning || _settling)
                return;

            _finalSymbols = (string[]) finalSymbols.Clone();
            var current = (int) MathF.Floor(_offset / CellStep);
            var targetLogical = current + 5;
            _strip[Mod(targetLogical)] = _finalSymbols[0];
            _strip[Mod(targetLogical - 1)] = _finalSymbols[1];
            _strip[Mod(targetLogical - 2)] = _finalSymbols[2];

            _settleFrom = _offset;
            _settleTarget = targetLogical * CellStep;
            _settleTime = 0f;
            _settling = true;
        }

        public void Update(float dt)
        {
            if (!_spinning)
                return;

            if (!_settling)
            {
                _spinTime += dt;
                var speed = SpinSpeed * Math.Clamp(_spinTime / SpinAccelTime, 0f, 1f);
                _offset += speed * dt;
                return;
            }

            _settleTime += dt;
            var t = Math.Clamp(_settleTime / SettleDuration, 0f, 1f);
            if (t < 0.75f)
            {
                var x = t / 0.75f;
                var eased = 1f - MathF.Pow(1f - x, 3f);
                _offset = _settleFrom + (_settleTarget - _settleFrom) * eased;
                return;
            }

            var bounce = (t - 0.75f) / 0.25f;
            _offset = _settleTarget + 4f * MathF.Sin(bounce * MathF.PI) * (1f - bounce);
            if (t >= 1f)
            {
                _offset = _settleTarget;
                _spinning = false;
                _settling = false;
            }
        }

        private static int Mod(int index)
        {
            var m = (index + StripBase) % StripLength;
            return m < 0 ? m + StripLength : m;
        }

        protected override Vector2 MeasureOverride(Vector2 availableSize)
        {
            return new Vector2(CellWidth, ReelHeight);
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);
            var scale = UIScale;
            if (!(scale > 0f) || !float.IsFinite(scale))
                scale = 1f;

            var cellW = CellWidth * scale;
            var cellH = CellHeight * scale;

            if (!_spinning || !float.IsFinite(_offset))
            {
                for (var r = 0; r < 3; r++)
                {
                    var y = r * CellStep * scale;
                    var rect = new UIBox2(0, y, cellW, y + cellH);
                    DrawCell(handle, rect, _finalSymbols[r], scale);
                }
                return;
            }

            handle.DrawRect(PixelSizeBox, Color.FromHex("#1A0F0A"));

            var start = (int) MathF.Floor(_offset / CellStep) + 1;
            for (var k = 0; k < 8; k++)
            {
                var j = start - k;
                var y = (_offset - j * CellStep) * scale;
                if (y >= PixelSizeBox.Height || y + cellH <= 0f)
                    continue;

                var rect = new UIBox2(0, y, cellW, y + cellH);
                DrawCell(handle, rect, _strip[Mod(j)], scale);
            }
        }

        private void DrawCell(DrawingHandleScreen handle, UIBox2 rect, string symbol, float scale)
        {
            handle.DrawRect(rect, Color.FromHex("#5A4026"));
            var border = 2f * scale;
            var inner = new UIBox2(rect.Left + border, rect.Top + border, rect.Right - border, rect.Bottom - border);
            handle.DrawRect(inner, Color.FromHex("#101715"));
            var inner2 = new UIBox2(inner.Left + scale, inner.Top + scale, inner.Right - scale, inner.Bottom - scale);
            handle.DrawRect(inner2, Color.FromHex("#17221E"));

            if (!_textures.TryGetValue(symbol, out var texture))
                return;

            var symbolSize = 32f * scale;
            var cx = (rect.Left + rect.Right) * 0.5f;
            var cy = (rect.Top + rect.Bottom) * 0.5f;
            var texRect = UIBox2.FromDimensions(cx - symbolSize * 0.5f, cy - symbolSize * 0.5f, symbolSize, symbolSize);
            handle.DrawTextureRect(texture, texRect);
        }
    }
}

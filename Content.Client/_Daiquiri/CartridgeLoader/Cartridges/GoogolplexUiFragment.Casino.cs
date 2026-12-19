using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Client.Resources;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared.CartridgeLoader;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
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

    private static readonly (string Id, int Multiplier)[] CasinoPaytable =
    {
        ("clover", 300),
        ("bar", 120),
        ("bell", 60),
        ("grape", 30),
        ("lemon", 15),
        ("cherry", 8),
    };

    private int _casinoBalance;
    private int _casinoCredits;
    private string _casinoTab = "slots";
    private int _casinoBet = 50;
    private string[] _casinoReels = { "clover", "clover", "clover" };
    private string _casinoResultText = string.Empty;
    private string _casinoResultColor = CasinoDefaultColor;
    private string _casinoResultGame = string.Empty;
    private int _casinoToastGeneration;

    private readonly List<TextureRect> _casinoReelViews = new();
    private TextureButton? _casinoLeverButton;
    private Button? _casinoSpinButton;

    private bool _casinoSlotsSpinning;
    private int _casinoSlotsGeneration;
    private bool _casinoSlotsPending;
    private string[] _casinoPendingReels = { "clover", "clover", "clover" };
    private int _casinoPendingBet;
    private int _casinoPendingPayout;
    private string _casinoPendingMessage = string.Empty;
    private string _casinoPendingResultText = string.Empty;
    private string _casinoPendingResultColor = CasinoDefaultColor;
    private readonly bool[] _casinoReelUnlocked = new bool[3];
    private readonly bool[] _casinoReelRevealed = new bool[3];

    private void SetupCasinoPage()
    {
        CasinoPage.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#07140E"),
        };

        CasinoHeader.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#0E3B28"),
            BorderColor = Color.FromHex(CasinoAccentColor),
            BorderThickness = new Thickness(0, 0, 0, 2),
        };

        CasinoLogoLabel.FontOverride = _bigFont;
        CasinoLogoLabel.FontColorOverride = Color.FromHex(CasinoDefaultColor);

        CasinoBalanceLabel.FontOverride = _smallPixelFont;
        CasinoBalanceLabel.FontColorOverride = Color.FromHex("#FFE08A");

        CasinoCreditsLabel.FontOverride = _smallPixelFont;
        CasinoCreditsLabel.FontColorOverride = Color.FromHex("#B8F5D0");

        CasinoBackButton.TextureNormal = _resourceCache.GetTexture("/Textures/Interface/home.png");
        CasinoBackButton.Modulate = Color.FromHex(CasinoDefaultColor);
        CasinoBackButton.OnPressed += _ => ShowSearchPage();

        CasinoToast.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#123D2A"),
            BorderColor = Color.FromHex(CasinoAccentColor),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 6,
            ContentMarginRightOverride = 6,
        };
        CasinoToastLabel.FontOverride = _smallPixelFont;
        CasinoToastLabel.FontColorOverride = Color.FromHex(CasinoDefaultColor);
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

        SetAddress("lucky.nt");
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
            TryRevealCasinoSlots();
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
                var reels = state.Result.Split('|');
                for (var i = 0; i < 3; i++)
                    _casinoReels[i] = i < reels.Length ? NormalizeCasinoSymbol(reels[i]) : "blank";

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
        var reels = state.Result.Split('|');
        for (var i = 0; i < 3; i++)
            _casinoPendingReels[i] = i < reels.Length ? NormalizeCasinoSymbol(reels[i]) : "blank";

        _casinoPendingBet = state.Bet;
        _casinoPendingPayout = state.Payout;
        _casinoPendingMessage = state.Message;
        _casinoSlotsPending = true;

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

        for (var i = 0; i < 3; i++)
        {
            _casinoReelUnlocked[i] = false;
            _casinoReelRevealed[i] = false;
        }

        if (_casinoSpinButton != null)
        {
            _casinoSpinButton.Disabled = true;
            _casinoSpinButton.Text = _localization.GetString("casino-slots-spinning");
        }

        var generation = ++_casinoSlotsGeneration;

        if (_casinoLeverButton != null)
        {
            _casinoLeverButton.TextureNormal = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/Casino/lever_down.png");
            Timer.Spawn(TimeSpan.FromMilliseconds(280), () =>
            {
                if (generation == _casinoSlotsGeneration && _casinoLeverButton != null)
                    _casinoLeverButton.TextureNormal = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/Casino/lever_up.png");
            });
        }

        SendCasinoMessage(CasinoUiAction.SpinSlots, _casinoBet);
        Timer.Spawn(TimeSpan.FromMilliseconds(70), () => TickCasinoSlots(generation));
        Timer.Spawn(TimeSpan.FromMilliseconds(720), () => UnlockCasinoReel(0, generation));
        Timer.Spawn(TimeSpan.FromMilliseconds(1020), () => UnlockCasinoReel(1, generation));
        Timer.Spawn(TimeSpan.FromMilliseconds(1400), () => UnlockCasinoReel(2, generation));
    }

    private void TickCasinoSlots(int generation)
    {
        if (!_casinoSlotsSpinning || generation != _casinoSlotsGeneration)
            return;

        for (var i = 0; i < 3; i++)
        {
            if (_casinoReelUnlocked[i] || i >= _casinoReelViews.Count || _casinoReelViews[i] == null)
                continue;

            var symbol = CasinoSlotIds[Random.Shared.Next(CasinoSlotIds.Length)];
            _casinoReelViews[i]!.Texture = CasinoSymbolTexture(symbol);
        }

        Timer.Spawn(TimeSpan.FromMilliseconds(65), () => TickCasinoSlots(generation));
    }

    private void UnlockCasinoReel(int index, int generation)
    {
        if (!_casinoSlotsSpinning || generation != _casinoSlotsGeneration)
            return;

        _casinoReelUnlocked[index] = true;
        TryRevealCasinoSlots();
    }

    private void TryRevealCasinoSlots()
    {
        if (!_casinoSlotsSpinning || !_casinoSlotsPending)
            return;

        for (var i = 0; i < 3; i++)
        {
            if (!_casinoReelUnlocked[i] || _casinoReelRevealed[i])
                continue;

            _casinoReelRevealed[i] = true;
            if (i < _casinoReelViews.Count && _casinoReelViews[i] != null)
                _casinoReelViews[i]!.Texture = CasinoSymbolTexture(_casinoPendingReels[i]);

            PlayGoogolplexSound("/Audio/_Daiquiri/Casino/slot_stop.ogg", -5f);
        }

        if (!_casinoReelRevealed[0] || !_casinoReelRevealed[1] || !_casinoReelRevealed[2])
            return;

        FinishCasinoSlotsSpin();
    }

    private void FinishCasinoSlotsSpin()
    {
        _casinoSlotsSpinning = false;
        _casinoSlotsPending = false;
        _casinoReels = new[] { _casinoPendingReels[0], _casinoPendingReels[1], _casinoPendingReels[2] };
        _casinoResultGame = "slots";
        _casinoResultText = _casinoPendingResultText;
        _casinoResultColor = _casinoPendingResultColor;

        if (_casinoPendingPayout > _casinoPendingBet)
        {
            var big = _casinoPendingPayout >= _casinoPendingBet * 20;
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
        button.Label.FontColorOverride = active ? Color.FromHex("#1A1200") : Color.FromHex("#FFE9A8");
        button.StyleBoxOverride = new StyleBoxFlat
        {
            BackgroundColor = active ? Color.FromHex(activeColor ?? CasinoAccentColor) : Color.FromHex(CasinoButtonColor),
            BorderColor = Color.FromHex(CasinoAccentColor),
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
            betRow.AddChild(MakeCasinoButton(value.ToString(), _casinoBet == value, () =>
            {
                _casinoBet = value;
                BuildCasinoContent();
            }));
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
                Margin = new Thickness(0, 8, 0, 0),
            });
        }
    }

    private static Control MakeCasinoBulb(string color)
    {
        return new Label
        {
            Text = "●",
            FontOverride = null,
            FontColorOverride = Color.FromHex(color),
            Margin = new Thickness(2, 0, 2, 0),
        };
    }

    private void BuildCasinoSlots()
    {
        var cabinet = new PanelContainer
        {
            HorizontalAlignment = HAlignment.Center,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#260B12"),
                BorderColor = Color.FromHex(CasinoAccentColor),
                BorderThickness = new Thickness(3),
                ContentMarginLeftOverride = 12,
                ContentMarginRightOverride = 12,
                ContentMarginTopOverride = 8,
                ContentMarginBottomOverride = 10,
            },
        };

        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SeparationOverride = 8,
        };

        var marquee = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            SeparationOverride = 0,
            Margin = new Thickness(0, 0, 0, 2),
        };
        var bulbColors = new[] { "#FF5A5A", "#FFD43B", "#5CE08A", "#5AB8FF" };
        for (var i = 0; i < 9; i++)
            marquee.AddChild(MakeCasinoBulb(bulbColors[i % bulbColors.Length]));

        root.AddChild(marquee);

        var middle = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            SeparationOverride = 12,
        };

        var reelsRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            VerticalAlignment = VAlignment.Center,
        };

        for (var i = 0; i < 3; i++)
        {
            var reelPanel = new PanelContainer
            {
                MinSize = new Vector2(80, 80),
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#F4E7C3"),
                    BorderColor = Color.FromHex("#1A0F0A"),
                    BorderThickness = new Thickness(3),
                },
            };

            var symbol = _casinoSlotsSpinning
                ? CasinoSlotIds[Random.Shared.Next(CasinoSlotIds.Length)]
                : NormalizeCasinoSymbol(_casinoReels[i]);
            var image = new TextureRect
            {
                Texture = CasinoSymbolTexture(symbol),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                HorizontalAlignment = HAlignment.Center,
                VerticalAlignment = VAlignment.Center,
                MinSize = new Vector2(56, 56),
                MaxSize = new Vector2(56, 56),
            };
            _casinoReelViews.Add(image);
            reelPanel.AddChild(image);
            reelsRow.AddChild(reelPanel);
        }

        middle.AddChild(reelsRow);

        var canSpin = _casinoBalance >= _casinoBet;
        var lever = new TextureButton
        {
            TextureNormal = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/Casino/lever_up.png"),
            VerticalAlignment = VAlignment.Center,
            Modulate = canSpin ? Color.White : Color.FromHex("#666666"),
            ToolTip = _localization.GetString("casino-slots-lever"),
        };
        lever.OnPressed += _ =>
        {
            if (!_casinoSlotsSpinning)
                StartCasinoSlotsSpin();
        };
        lever.Disabled = !canSpin || _casinoSlotsSpinning;
        _casinoLeverButton = lever;
        middle.AddChild(lever);

        root.AddChild(middle);

        var paytable = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            SeparationOverride = 4,
        };

        foreach (var (id, multiplier) in CasinoPaytable)
        {
            paytable.AddChild(new TextureRect
            {
                Texture = CasinoSymbolTexture(id),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                MinSize = new Vector2(22, 22),
                MaxSize = new Vector2(22, 22),
            });
            paytable.AddChild(new Label
            {
                Text = $"×{multiplier}",
                FontOverride = _smallPixelFont,
                FontColorOverride = Color.FromHex("#FFE08A"),
                VerticalAlignment = VAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0),
            });
        }

        root.AddChild(paytable);

        var spinButton = MakeCasinoButton(
            _casinoSlotsSpinning
                ? _localization.GetString("casino-slots-spinning")
                : _localization.GetString("casino-slots-spin", ("bet", _casinoBet)),
            true,
            () =>
            {
                if (!_casinoSlotsSpinning)
                    StartCasinoSlotsSpin();
            },
            expand: true,
            activeColor: "#B8860B");
        spinButton.MinHeight = 38;
        spinButton.Label.FontOverride = _pixelFont;
        spinButton.Disabled = _casinoSlotsSpinning || !canSpin;
        _casinoSpinButton = spinButton;
        root.AddChild(spinButton);

        root.AddChild(new Label
        {
            Text = _localization.GetString("casino-slots-rules"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#8DB9A3"),
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 2, 0, 0),
        });

        cabinet.AddChild(root);
        CasinoContent.AddChild(cabinet);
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
}

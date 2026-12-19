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

    private static readonly (string Id, string Label)[] CasinoSlotSymbols =
    {
        ("seven", "7"),
        ("bar", "BAR"),
        ("bell", "🔔"),
        ("grape", "🍇"),
        ("lemon", "🍋"),
        ("cherry", "🍒"),
        ("blank", "—"),
    };

    private int _casinoBalance;
    private int _casinoCredits;
    private string _casinoTab = "slots";
    private int _casinoBet = 50;
    private string[] _casinoReels = { "seven", "seven", "seven" };
    private string _casinoResultText = string.Empty;
    private string _casinoResultColor = CasinoDefaultColor;
    private string _casinoResultGame = string.Empty;
    private int _casinoToastGeneration;
    private Font? _casinoReelFont;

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

        _casinoReelFont = new StackedFont(
            _resourceCache.GetFont("/Fonts/_Daiquiri/PressStart2P-Regular.ttf", 24),
            _resourceCache.GetFont("/Fonts/NotoEmoji.ttf", 24));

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
                    _casinoReels[i] = i < reels.Length ? reels[i] : "blank";

                _casinoResultText = state.Payout > state.Bet
                    ? _localization.GetString("casino-slots-result-win", ("payout", state.Payout))
                    : state.Payout == state.Bet
                        ? _localization.GetString("casino-slots-result-push")
                        : _localization.GetString("casino-slots-result-lose");
                _casinoResultColor = state.Payout > state.Bet ? "#7CFC9A" : state.Payout == state.Bet ? "#FFE08A" : "#FF7A7A";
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

        var tabs = new (string Id, string Key)[]
        {
            ("slots", "casino-tab-slots"),
            ("roulette", "casino-tab-roulette"),
            ("coinflip", "casino-tab-coinflip"),
            ("dice", "casino-tab-dice"),
        };

        foreach (var (id, key) in tabs)
        {
            var tab = id;
            var active = _casinoTab == tab;
            var button = MakeCasinoButton(_localization.GetString(key), active, () =>
            {
                if (_casinoTab == tab)
                    return;

                _casinoTab = tab;
                BuildCasinoTabs();
                BuildCasinoContent();
            }, expand: true);
            CasinoTabs.AddChild(button);
        }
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
            CasinoContent.AddChild(new Label
            {
                Text = _casinoResultText,
                FontOverride = _pixelFont,
                FontColorOverride = Color.FromHex(_casinoResultColor),
                HorizontalAlignment = HAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
            });
        }
    }

    private string SlotSymbolLabel(string id)
    {
        foreach (var (symbolId, label) in CasinoSlotSymbols)
        {
            if (symbolId == id)
                return label;
        }

        return "—";
    }

    private void BuildCasinoSlots()
    {
        var reelsRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 10,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 10, 0, 10),
        };

        for (var i = 0; i < 3; i++)
        {
            var reelPanel = new PanelContainer
            {
                MinSize = new Vector2(76, 76),
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#0B1F16"),
                    BorderColor = Color.FromHex(CasinoAccentColor),
                    BorderThickness = new Thickness(2),
                },
            };

            var symbol = SlotSymbolLabel(_casinoReels[i]);
            var label = new Label
            {
                Text = symbol,
                FontOverride = _casinoReelFont,
                FontColorOverride = Color.FromHex(symbol == "—" ? "#557766" : CasinoDefaultColor),
                HorizontalAlignment = HAlignment.Center,
                VerticalAlignment = VAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
            };
            reelPanel.AddChild(label);
            reelsRow.AddChild(reelPanel);
        }

        CasinoContent.AddChild(reelsRow);

        var spinButton = MakeCasinoButton(
            _localization.GetString("casino-slots-spin", ("bet", _casinoBet)),
            true,
            () => SendCasinoMessage(CasinoUiAction.SpinSlots, _casinoBet),
            expand: true);
        spinButton.MinHeight = 40;
        spinButton.Label.FontOverride = _pixelFont;
        CasinoContent.AddChild(spinButton);

        CasinoContent.AddChild(new Label
        {
            Text = _localization.GetString("casino-slots-rules"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#8DB9A3"),
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0),
        });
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

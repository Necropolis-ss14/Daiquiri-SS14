using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client.Resources;
using Content.Shared.CartridgeLoader;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;
using Robust.Shared.Utility;
using Color = Robust.Shared.Maths.Color;

namespace Content.Client._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class GoogolplexUiFragment
{
    private PanelContainer _ntTimesPage = null!;
    private ScrollContainer _ntTimesScroll = null!;
    private BoxContainer _ntTimesContent = null!;
    private List<NTTimesArticleInfo> _ntTimesArticles = new();
    private List<NTTimesApplicationInfo> _ntTimesApplications = new();
    private bool _ntTimesIsEditor;
    private bool _ntTimesIsAdmin;
    private string _ntTimesViewerName = string.Empty;
    private string _ntTimesView = "front";
    private string _ntTimesArticleId = string.Empty;
    private string _ntTimesSectionFilter = string.Empty;
    private string _ntTimesNotice = string.Empty;
    private bool _ntTimesNoticeSuccess;
    private string _ntTimesDeleteConfirmId = string.Empty;
    private Font _ntHeadlineFont = null!;
    private Font _ntTitleFont = null!;
    private Font _ntSubtitleFont = null!;
    private Font _ntBodyFont = null!;
    private Font _ntSmallFont = null!;
    private Font _ntUiFont = null!;
    private Texture _ntBackgroundTexture = null!;
    private Texture _ntLogoTexture = null!;
    private Texture _ntIconTexture = null!;
    private Texture _ntImage1 = null!;
    private Texture _ntImage2 = null!;
    private Texture _ntImage3 = null!;

    private const string NTTimesDomain = "NTtimes.inspace";
    private const string NTTimesGold = "#D6A400";
    private const string NTTimesPaper = "#F4F0E6";
    private const string NTTimesInk = "#161616";
    private const string NTTimesMuted = "#B8C4D9";

    private static readonly string[] NTTimesSections =
    {
        "station",
        "space",
        "science",
        "politics",
        "culture",
        "incidents",
    };

    private static readonly string[] NTTimesImages =
    {
        "",
        "news-1",
        "news-2",
        "news-3",
    };

    private void SetupNTTimesPage()
    {
        _ntHeadlineFont = _resourceCache.GetFont("/Fonts/_Daiquiri/PlayfairDisplaySC-Regular.ttf", 26);
        _ntTitleFont = _resourceCache.GetFont("/Fonts/_Daiquiri/PlayfairDisplaySC-Regular.ttf", 17);
        _ntSubtitleFont = _resourceCache.GetFont("/Fonts/_Daiquiri/Cormorant-Regular.ttf", 18);
        _ntBodyFont = _resourceCache.GetFont("/Fonts/_Daiquiri/Cormorant-Regular.ttf", 16);
        _ntSmallFont = _resourceCache.GetFont("/Fonts/NotoSansDisplay/NotoSansDisplay-Regular.ttf", 11);
        _ntUiFont = _resourceCache.GetFont("/Fonts/NotoSansDisplay/NotoSansDisplay-Regular.ttf", 13);

        _ntBackgroundTexture = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/nttimes/background.png");
        _ntLogoTexture = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/nttimes/logo.png");
        _ntIconTexture = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/nttimes/icon.png");
        _ntImage1 = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/nttimes/news-1.png");
        _ntImage2 = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/nttimes/news-2.png");
        _ntImage3 = _resourceCache.GetTexture("/Textures/_Daiquiri/Googolplex/nttimes/news-3.png");

        _ntTimesPage = new PanelContainer
        {
            Visible = false,
            MouseFilter = MouseFilterMode.Stop,
            PanelOverride = new StyleBoxTexture { Texture = _ntBackgroundTexture },
        };
        LayoutContainer.SetAnchorLeft(_ntTimesPage, 0f);
        LayoutContainer.SetAnchorTop(_ntTimesPage, 0f);
        LayoutContainer.SetAnchorRight(_ntTimesPage, 1f);
        LayoutContainer.SetAnchorBottom(_ntTimesPage, 1f);

        var host = (LayoutContainer)Background.Children.First();
        host.AddChild(_ntTimesPage);
        if (TransitionOverlay.Parent == host)
        {
            host.RemoveChild(TransitionOverlay);
            host.AddChild(TransitionOverlay);
        }

        _ntTimesScroll = new ScrollContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            HScrollEnabled = false,
        };
        _ntTimesPage.AddChild(_ntTimesScroll);

        _ntTimesContent = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 8,
            Margin = new Thickness(10, 8, 10, 14),
        };
        _ntTimesScroll.AddChild(_ntTimesContent);
    }

    private Texture? GetNTTimesImage(string imageId)
    {
        return imageId switch
        {
            "news-1" => _ntImage1,
            "news-2" => _ntImage2,
            "news-3" => _ntImage3,
            _ => null,
        };
    }

    private string LocalizeNTTimes(string? key)
    {
        if (string.IsNullOrEmpty(key))
            return string.Empty;
        if (key.StartsWith("nttimes-", StringComparison.Ordinal))
            return _localization.GetString(key);
        return key;
    }

    private string NTTimesSectionLabel(string section)
    {
        return _localization.GetString($"nttimes-section-{section}");
    }

    private string NTTimesImageLabel(string imageId)
    {
        return imageId switch
        {
            "news-1" => _localization.GetString("nttimes-image-1"),
            "news-2" => _localization.GetString("nttimes-image-2"),
            "news-3" => _localization.GetString("nttimes-image-3"),
            _ => _localization.GetString("nttimes-image-none"),
        };
    }

    private static string NTTimesDate(long unixSeconds)
    {
        if (unixSeconds <= 0)
            return string.Empty;
        var date = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime();
        return $"{date:dd.MM}.3036";
    }

    private static string NTTimesToday()
    {
        var now = DateTimeOffset.Now;
        var months = new[]
        {
            "января", "февраля", "марта", "апреля", "мая", "июня",
            "июля", "августа", "сентября", "октября", "ноября", "декабря",
        };
        return $"{now.Day} {months[now.Month - 1]} 3036";
    }

    private Button CreateNTTimesButton(string text, Action onPressed, bool primary = false, bool danger = false)
    {
        var bg = primary ? Color.FromHex(NTTimesGold) : danger ? Color.FromHex("#7A1F1F") : Color.FromHex("#102447");
        var fg = primary ? Color.FromHex("#111111") : danger ? Color.FromHex("#FFE1E1") : Color.FromHex("#FFFFFF");
        var border = primary ? Color.FromHex("#F0C24B") : danger ? Color.FromHex("#D06B6B") : Color.FromHex("#53688F");
        var button = new Button
        {
            Text = text,
            MinHeight = 26,
            MaxHeight = 26,
            TextAlign = Label.AlignMode.Center,
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = new StyleBoxFlat
            {
                BackgroundColor = bg,
                BorderColor = border,
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
            },
        };
        button.Label.FontOverride = _ntUiFont;
        button.Label.FontColorOverride = fg;
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ => onPressed();
        return button;
    }

    private Button CreateNTTimesLink(string text, Action onPressed, bool gold = false)
    {
        var button = new Button
        {
            Text = text,
            StyleBoxOverride = new StyleBoxEmpty(),
            ModulateSelfOverride = Color.White,
            MinHeight = 22,
            MaxHeight = 22,
            TextAlign = Label.AlignMode.Center,
        };
        button.Label.FontOverride = _ntUiFont;
        button.Label.FontColorOverride = Color.FromHex(gold ? NTTimesGold : "#FFFFFF");
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ => onPressed();
        return button;
    }

    private LineEdit CreateNTTimesLineEdit(string placeholder, string text, bool multiline = false)
    {
        var edit = new LineEdit
        {
            HorizontalExpand = true,
            PlaceHolder = placeholder,
            Text = text,
            Stylesheet = new Stylesheet(new[]
            {
                new StyleRule(
                    new SelectorElement(typeof(LineEdit), null, null, null),
                    new StyleProperty[]
                    {
                        new StyleProperty("font", _ntBodyFont),
                        new StyleProperty("font-color", Color.FromHex("#FFFFFF")),
                        new StyleProperty("stylebox", new StyleBoxFlat
                        {
                            BackgroundColor = Color.FromHex("#0A1730"),
                            BorderColor = Color.FromHex("#3D557D"),
                            BorderThickness = new Thickness(1),
                            ContentMarginLeftOverride = 6,
                            ContentMarginRightOverride = 6,
                            ContentMarginTopOverride = 4,
                            ContentMarginBottomOverride = 4,
                        }),
                    }),
                new StyleRule(
                    new SelectorElement(typeof(LineEdit), null, null, new[] { LineEdit.StylePseudoClassPlaceholder }),
                    new StyleProperty[]
                    {
                        new StyleProperty("font", _ntBodyFont),
                        new StyleProperty("font-color", Color.FromHex("#93A9C9")),
                    }),
            }),
        };
        return edit;
    }

    private Stylesheet CreateNTTimesTextEditStylesheet()
    {
        return new Stylesheet(new[]
        {
            new StyleRule(
                new SelectorElement(typeof(TextEdit), null, null, null),
                new StyleProperty[]
                {
                    new StyleProperty("font", _ntBodyFont),
                    new StyleProperty("font-color", Color.FromHex("#FFFFFF")),
                    new StyleProperty("cursor-color", Color.FromHex(NTTimesGold)),
                }),
        });
    }

    private void ShowNTTimesPage()
    {
        ShowNTTimesPage(NTTimesDomain);
    }

    private void ShowNTTimesPage(string url)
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
        ColdBerriesPage.Visible = false;
        _snakePage.Visible = false;
        _meBooksPage.Visible = false;
        ErrorPage.Visible = false;
        _ntTimesPage.Visible = true;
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

        _ntTimesNotice = string.Empty;
        _ntTimesDeleteConfirmId = string.Empty;
        _ntTimesView = "front";
        _ntTimesArticleId = string.Empty;

        var lower = url.Trim().ToLowerInvariant();
        if (lower.StartsWith("https://"))
            lower = lower[8..];
        else if (lower.StartsWith("http://"))
            lower = lower[7..];
        if (lower.StartsWith("nttimes.inspace"))
            lower = lower["nttimes.inspace".Length..].Trim('/');

        if (lower == "apply")
            _ntTimesView = "apply";
        else if (lower == "admin")
            _ntTimesView = "admin";
        else if (lower == "write")
            _ntTimesView = "write";
        else if (lower.StartsWith("article/"))
        {
            _ntTimesView = "article";
            _ntTimesArticleId = url.Trim().Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
        }

        UpdateNTTimesAddress();
        RequestNTTimes();
        RenderNTTimes();
    }

    private void UpdateNTTimesAddress()
    {
        var address = NTTimesDomain;
        if (_ntTimesView == "apply")
            address += "/apply";
        else if (_ntTimesView == "admin")
            address += "/admin";
        else if (_ntTimesView == "write")
            address += "/write";
        else if (_ntTimesView == "article" && !string.IsNullOrEmpty(_ntTimesArticleId))
            address += $"/article/{_ntTimesArticleId}";
        SetAddress(address);
    }

    private void RequestNTTimes()
    {
        _boundUi?.SendMessage(new CartridgeUiMessage(new NTTimesUiMessageEvent(NTTimesUiAction.Hello)));
    }

    public void OnNTTimesStateReceived(NTTimesUiState state)
    {
        if (_ntTimesPage == null)
            return;

        _ntTimesArticles = state.Articles ?? new List<NTTimesArticleInfo>();
        _ntTimesApplications = state.Applications ?? new List<NTTimesApplicationInfo>();
        _ntTimesIsEditor = state.IsEditor;
        _ntTimesIsAdmin = state.IsAdmin;
        _ntTimesViewerName = state.ViewerName ?? string.Empty;

        if (!string.IsNullOrEmpty(state.Notice))
        {
            _ntTimesNotice = state.Notice!;
            _ntTimesNoticeSuccess = state.Success;
            if (state.Success && state.Notice == "nttimes-notice-application-sent")
                _ntTimesView = "front";
        }

        if (!_ntTimesPage.Visible)
            return;

        if (_ntTimesView == "write" || _ntTimesView == "apply")
        {
            if (_ntTimesIsEditor && _ntTimesView == "apply")
                RenderNTTimes();
            return;
        }

        RenderNTTimes();
    }

    private void GoToNTTimesView(string view, string articleId = "")
    {
        _ntTimesView = view;
        _ntTimesArticleId = articleId;
        _ntTimesNotice = string.Empty;
        _ntTimesDeleteConfirmId = string.Empty;
        UpdateNTTimesAddress();
        RenderNTTimes();
        if (_ntTimesScroll != null)
            _ntTimesScroll.VScroll = 0;
    }

    private void RenderNTTimes()
    {
        if (_ntTimesContent == null)
            return;

        _ntTimesContent.RemoveAllChildren();
        AddNTTimesMasthead();
        AddNTTimesNotice();

        switch (_ntTimesView)
        {
            case "article":
                RenderNTTimesArticle();
                break;
            case "write":
                RenderNTTimesWrite();
                break;
            case "apply":
                RenderNTTimesApply();
                break;
            case "admin":
                RenderNTTimesAdmin();
                break;
            default:
                RenderNTTimesFront();
                break;
        }
    }

    private void AddNTTimesMasthead()
    {
        var header = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 3,
        };
        _ntTimesContent.AddChild(header);

        var logo = new TextureRect
        {
            Texture = _ntLogoTexture,
            MinHeight = 54,
            MaxHeight = 54,
            HorizontalExpand = true,
            Stretch = TextureRect.StretchMode.KeepAspectCentered,
        };
        header.AddChild(logo);

        header.AddChild(new PanelContainer
        {
            MinHeight = 2,
            MaxHeight = 2,
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex(NTTimesGold) },
        });
        header.AddChild(new PanelContainer
        {
            MinHeight = 1,
            MaxHeight = 1,
            Margin = new Thickness(0, 2, 0, 0),
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#FFFFFF99") },
        });

        var metaRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            Margin = new Thickness(0, 2, 0, 0),
        };
        metaRow.AddChild(new Label
        {
            Text = NTTimesToday(),
            HorizontalExpand = true,
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesMuted),
        });
        metaRow.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-tagline"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesMuted),
        });
        header.AddChild(metaRow);

        header.AddChild(new Label
        {
            Text = "NT Times",
            HorizontalAlignment = HAlignment.Center,
            FontOverride = _ntSubtitleFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });

        var nav = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        header.AddChild(nav);

        nav.AddChild(CreateNTTimesLink(_localization.GetString("googolplex-nav-back"), ShowSearchPage));
        nav.AddChild(new Label
        {
            Text = "|",
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex("#53688F"),
        });
        nav.AddChild(CreateNTTimesLink(_localization.GetString("nttimes-nav-home"), () => GoToNTTimesView("front"), _ntTimesView == "front"));
        nav.AddChild(new Label
        {
            Text = "|",
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex("#53688F"),
        });

        if (_ntTimesIsEditor)
        {
            nav.AddChild(CreateNTTimesLink(_localization.GetString("nttimes-nav-write"), () => GoToNTTimesView("write"), _ntTimesView == "write"));
        }
        else
        {
            nav.AddChild(CreateNTTimesLink(_localization.GetString("nttimes-nav-apply"), () => GoToNTTimesView("apply"), _ntTimesView == "apply"));
        }

        if (_ntTimesIsAdmin)
        {
            nav.AddChild(CreateNTTimesLink(_localization.GetString("nttimes-nav-admin"), () => GoToNTTimesView("admin"), _ntTimesView == "admin"));
        }

        nav.AddChild(new Control { HorizontalExpand = true });

        var badge = _ntTimesIsAdmin
            ? _localization.GetString("nttimes-admin-badge")
            : _ntTimesIsEditor
                ? _localization.GetString("nttimes-editor-badge")
                : _localization.GetString("nttimes-reader-badge");
        nav.AddChild(new Label
        {
            Text = badge,
            VAlign = Label.VAlignMode.Center,
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });

        header.AddChild(new PanelContainer
        {
            MinHeight = 1,
            MaxHeight = 1,
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#FFFFFF44") },
        });
    }

    private void AddNTTimesNotice()
    {
        if (string.IsNullOrEmpty(_ntTimesNotice))
            return;

        var text = LocalizeNTTimes(_ntTimesNotice);
        if (string.IsNullOrEmpty(text))
            return;

        var success = _ntTimesNoticeSuccess;
        _ntTimesContent.AddChild(new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = success ? Color.FromHex("#143D2B") : Color.FromHex("#4A1B1B"),
                BorderColor = success ? Color.FromHex("#4CAF7A") : Color.FromHex("#D06B6B"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
                ContentMarginTopOverride = 5,
                ContentMarginBottomOverride = 5,
            },
            Children =
            {
                new Label
                {
                    Text = WrapTextByWidth(text, _ntUiFont, 480f),
                    FontOverride = _ntUiFont,
                    FontColorOverride = Color.FromHex(success ? "#C9F7DE" : "#FFDADA"),
                },
            },
        });
    }

    private void RenderNTTimesFront()
    {
        var sections = new GridContainer
        {
            Columns = 4,
            HorizontalExpand = true,
            HSeparationOverride = 4,
            VSeparationOverride = 4,
        };
        _ntTimesContent.AddChild(sections);

        sections.AddChild(CreateNTTimesSectionButton(string.Empty, _localization.GetString("nttimes-section-all")));
        foreach (var section in NTTimesSections)
            sections.AddChild(CreateNTTimesSectionButton(section, NTTimesSectionLabel(section)));

        var articles = _ntTimesArticles
            .Where(a => string.IsNullOrEmpty(_ntTimesSectionFilter) || a.Section == _ntTimesSectionFilter)
            .OrderByDescending(a => a.Created)
            .ToList();

        if (articles.Count == 0)
        {
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = CreateNTTimesPanelStyle(),
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth(_localization.GetString("nttimes-empty"), _ntBodyFont, 480f),
                        FontOverride = _ntBodyFont,
                        FontColorOverride = Color.FromHex("#FFFFFF"),
                    },
                },
            });
            return;
        }

        var hero = articles[0];
        var heroPanel = new PanelContainer
        {
            PanelOverride = CreateNTTimesPanelStyle(),
        };
        var heroBox = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        heroPanel.AddChild(heroBox);
        _ntTimesContent.AddChild(heroPanel);

        heroBox.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-front-page"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });

        if (GetNTTimesImage(hero.ImageId) is { } heroImage)
        {
            heroBox.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#071226"),
                    BorderColor = Color.FromHex("#D6A40055"),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 4,
                    ContentMarginRightOverride = 4,
                    ContentMarginTopOverride = 4,
                    ContentMarginBottomOverride = 4,
                },
                Children =
                {
                    new TextureRect
                    {
                        Texture = heroImage,
                        MinHeight = 190,
                        HorizontalExpand = true,
                        Stretch = TextureRect.StretchMode.KeepAspectCentered,
                    },
                },
            });
        }

        heroBox.AddChild(new Label
        {
            Text = NTTimesSectionLabel(hero.Section).ToUpperInvariant(),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        heroBox.AddChild(new Label
        {
            Text = WrapTextByWidth(hero.Title, _ntHeadlineFont, 480f),
            FontOverride = _ntHeadlineFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });
        if (!string.IsNullOrWhiteSpace(hero.Subtitle))
        {
            heroBox.AddChild(new Label
            {
                Text = WrapTextByWidth(hero.Subtitle, _ntSubtitleFont, 480f),
                FontOverride = _ntSubtitleFont,
                FontColorOverride = Color.FromHex("#E1E8F5"),
            });
        }
        heroBox.AddChild(new Label
        {
            Text = WrapTextByWidth(_localization.GetString("nttimes-byline",
                ("author", hero.AuthorName),
                ("date", NTTimesDate(hero.Created))), _ntSmallFont, 480f),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesMuted),
        });
        var heroId = hero.Id;
        heroBox.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-read-more"), () => GoToNTTimesView("article", heroId), true));

        if (articles.Count == 1)
            return;

        _ntTimesContent.AddChild(new PanelContainer
        {
            MinHeight = 1,
            MaxHeight = 1,
            Margin = new Thickness(0, 4, 0, 0),
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#FFFFFF44") },
        });
        _ntTimesContent.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-latest"),
            FontOverride = _ntTitleFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });

        var grid = new GridContainer
        {
            Columns = 2,
            HorizontalExpand = true,
            HSeparationOverride = 6,
            VSeparationOverride = 6,
        };
        _ntTimesContent.AddChild(grid);

        foreach (var article in articles.Skip(1))
            grid.AddChild(CreateNTTimesCard(article));
    }

    private Button CreateNTTimesSectionButton(string section, string label)
    {
        var selected = _ntTimesSectionFilter == section;
        var button = new Button
        {
            Text = label,
            MinHeight = 22,
            MaxHeight = 22,
            HorizontalExpand = true,
            TextAlign = Label.AlignMode.Center,
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = new StyleBoxFlat
            {
                BackgroundColor = selected ? Color.FromHex(NTTimesGold) : Color.FromHex("#102447"),
                BorderColor = Color.FromHex(selected ? "#F0C24B" : "#3D557D"),
                BorderThickness = new Thickness(1),
            },
        };
        button.Label.FontOverride = _ntSmallFont;
        button.Label.FontColorOverride = Color.FromHex(selected ? "#111111" : "#FFFFFF");
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ =>
        {
            _ntTimesSectionFilter = section;
            _ntTimesNotice = string.Empty;
            _ntTimesView = "front";
            RenderNTTimes();
        };
        return button;
    }

    private StyleBoxFlat CreateNTTimesPanelStyle()
    {
        return new StyleBoxFlat
        {
            BackgroundColor = new Color(8 / 255f, 20 / 255f, 44 / 255f, 0.82f),
            BorderColor = Color.FromHex("#FFFFFF33"),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 10,
            ContentMarginRightOverride = 10,
            ContentMarginTopOverride = 10,
            ContentMarginBottomOverride = 10,
        };
    }

    private Button CreateNTTimesCard(NTTimesArticleInfo article)
    {
        var card = new Button
        {
            MinSize = new Vector2(245, 0),
            HorizontalExpand = true,
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = CreateNTTimesPanelStyle(),
        };
        var box = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        card.AddChild(box);

        if (GetNTTimesImage(article.ImageId) is { } image)
        {
            box.AddChild(new TextureRect
            {
                Texture = image,
                MinHeight = 128,
                HorizontalExpand = true,
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
            });
        }
        box.AddChild(new Label
        {
            Text = NTTimesSectionLabel(article.Section).ToUpperInvariant(),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        box.AddChild(new Label
        {
            Text = WrapTextByWidth(article.Title, _ntTitleFont, 224f),
            FontOverride = _ntTitleFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });
        if (!string.IsNullOrWhiteSpace(article.Subtitle))
        {
            box.AddChild(new Label
            {
                Text = WrapTextByWidth(article.Subtitle, _ntBodyFont, 224f),
                FontOverride = _ntBodyFont,
                FontColorOverride = Color.FromHex("#D6E0F0"),
            });
        }
        box.AddChild(new Label
        {
            Text = WrapTextByWidth(_localization.GetString("nttimes-byline",
                ("author", article.AuthorName),
                ("date", NTTimesDate(article.Created))), _ntSmallFont, 220f),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesMuted),
        });

        var id = article.Id;
        card.OnPressed += _ => GoToNTTimesView("article", id);
        return card;
    }

    private void RenderNTTimesArticle()
    {
        var article = _ntTimesArticles.FirstOrDefault(a => a.Id == _ntTimesArticleId);
        if (article == null)
        {
            _ntTimesContent.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = CreateNTTimesPanelStyle(),
                Children =
                {
                    new Label
                    {
                        Text = _localization.GetString("nttimes-article-not-found"),
                        FontOverride = _ntBodyFont,
                        FontColorOverride = Color.FromHex("#FFFFFF"),
                    },
                },
            });
            return;
        }

        var backRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        backRow.AddChild(CreateNTTimesLink(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
        backRow.AddChild(new Control { HorizontalExpand = true });
        if (_ntTimesIsEditor)
            backRow.AddChild(CreateNTTimesLink(_localization.GetString("nttimes-nav-write"), () => GoToNTTimesView("write"), true));
        _ntTimesContent.AddChild(backRow);

        _ntTimesContent.AddChild(new Label
        {
            Text = NTTimesSectionLabel(article.Section).ToUpperInvariant(),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        _ntTimesContent.AddChild(new Label
        {
            Text = WrapTextByWidth(article.Title, _ntHeadlineFont, 480f),
            FontOverride = _ntHeadlineFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });
        if (!string.IsNullOrWhiteSpace(article.Subtitle))
        {
            _ntTimesContent.AddChild(new Label
            {
                Text = WrapTextByWidth(article.Subtitle, _ntSubtitleFont, 480f),
                FontOverride = _ntSubtitleFont,
                FontColorOverride = Color.FromHex("#E1E8F5"),
            });
        }

        var bylineRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 8,
        };
        bylineRow.AddChild(new Label
        {
            Text = WrapTextByWidth(_localization.GetString("nttimes-byline",
                ("author", article.AuthorName),
                ("date", NTTimesDate(article.Created))), _ntSmallFont, 360f),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesMuted),
        });
        bylineRow.AddChild(new Control { HorizontalExpand = true });
        if (_ntTimesIsEditor)
        {
            var articleCopy = article;
            bylineRow.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-edit-title"), () => OpenNTTimesEditor(articleCopy)));
        }
        _ntTimesContent.AddChild(bylineRow);

        var rule = new PanelContainer
        {
            MinHeight = 1,
            MaxHeight = 1,
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#FFFFFF44") },
        };
        _ntTimesContent.AddChild(rule);

        if (GetNTTimesImage(article.ImageId) is { } image)
        {
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#071226"),
                    BorderColor = Color.FromHex("#D6A40055"),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 6,
                    ContentMarginRightOverride = 6,
                    ContentMarginTopOverride = 6,
                    ContentMarginBottomOverride = 6,
                },
                Children =
                {
                    new TextureRect
                    {
                        Texture = image,
                        MinHeight = 230,
                        HorizontalExpand = true,
                        Stretch = TextureRect.StretchMode.KeepAspectCentered,
                    },
                },
            });
        }

        var body = new RichTextLabel
        {
            HorizontalExpand = true,
        };
        body.Stylesheet = new Stylesheet(new[]
        {
            new StyleRule(
                new SelectorElement(typeof(RichTextLabel), null, null, null),
                new StyleProperty[]
                {
                    new StyleProperty("font", _ntBodyFont),
                    new StyleProperty("font-color", Color.FromHex("#F4F0E6")),
                }),
        });
        body.SetMessage(article.Body, Color.FromHex("#F4F0E6"));
        body.Margin = new Thickness(0, 4, 0, 8);
        _ntTimesContent.AddChild(body);

        var footer = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        footer.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
        footer.AddChild(new Control { HorizontalExpand = true });

        if (_ntTimesIsAdmin && article.CanDelete)
        {
            var id = article.Id;
            var confirm = _ntTimesDeleteConfirmId == id;
            var delete = CreateNTTimesButton(
                confirm ? _localization.GetString("nttimes-delete-confirm") : _localization.GetString("nttimes-delete"),
                () =>
                {
                    if (_ntTimesDeleteConfirmId != id)
                    {
                        _ntTimesDeleteConfirmId = id;
                        _ntTimesNotice = "nttimes-delete-confirm";
                        _ntTimesNoticeSuccess = false;
                        RenderNTTimes();
                        return;
                    }
                    _ntTimesDeleteConfirmId = string.Empty;
                    _boundUi?.SendMessage(new CartridgeUiMessage(new NTTimesUiMessageEvent(
                        NTTimesUiAction.DeleteArticle,
                        articleId: id)));
                    _ntTimesView = "front";
                    _ntTimesNotice = string.Empty;
                    UpdateNTTimesAddress();
                    RenderNTTimes();
                },
                danger: true);
            footer.AddChild(delete);
        }
        _ntTimesContent.AddChild(footer);
    }

    private void OpenNTTimesEditor(NTTimesArticleInfo? article)
    {
        _ntTimesView = "write";
        _ntTimesArticleId = article?.Id ?? string.Empty;
        _ntTimesNotice = string.Empty;
        _ntTimesDeleteConfirmId = string.Empty;
        UpdateNTTimesAddress();
        RenderNTTimesWrite(article);
    }

    private void RenderNTTimesWrite()
    {
        var article = string.IsNullOrEmpty(_ntTimesArticleId)
            ? null
            : _ntTimesArticles.FirstOrDefault(a => a.Id == _ntTimesArticleId);
        RenderNTTimesWrite(article);
    }

    private void RenderNTTimesWrite(NTTimesArticleInfo? article)
    {
        if (!_ntTimesIsEditor)
        {
            _ntTimesContent.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = CreateNTTimesPanelStyle(),
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth(_localization.GetString("nttimes-read-only"), _ntBodyFont, 480f),
                        FontOverride = _ntBodyFont,
                        FontColorOverride = Color.FromHex("#FFE0E0"),
                    },
                },
            });
            return;
        }

        _ntTimesContent.RemoveAllChildren();
        AddNTTimesMasthead();
        AddNTTimesNotice();

        var titleText = article == null
            ? _localization.GetString("nttimes-write-title")
            : _localization.GetString("nttimes-edit-title");
        _ntTimesContent.AddChild(new Label
        {
            Text = titleText,
            FontOverride = _ntTitleFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });

        var form = new PanelContainer
        {
            PanelOverride = CreateNTTimesPanelStyle(),
        };
        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        form.AddChild(root);
        _ntTimesContent.AddChild(form);

        root.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-field-title"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        var titleInput = CreateNTTimesLineEdit(_localization.GetString("nttimes-field-title"), article?.Title ?? string.Empty);
        root.AddChild(titleInput);

        root.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-field-subtitle"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        var subtitleInput = CreateNTTimesLineEdit(_localization.GetString("nttimes-field-subtitle"), article?.Subtitle ?? string.Empty);
        root.AddChild(subtitleInput);

        var sectionValue = article?.Section ?? "station";
        if (!NTTimesSections.Contains(sectionValue))
            sectionValue = "station";

        root.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-field-section"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        var sectionPicker = new OptionButton
        {
            HorizontalExpand = true,
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#0A1730"),
                BorderColor = Color.FromHex("#3D557D"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 6,
                ContentMarginRightOverride = 6,
            },
            Stylesheet = new Stylesheet(new[]
            {
                new StyleRule(
                    new SelectorElement(typeof(Label), null, null, null),
                    new StyleProperty[]
                    {
                        new StyleProperty("font", _ntUiFont),
                        new StyleProperty("font-color", Color.FromHex("#FFFFFF")),
                    }),
            }),
        };
        for (var i = 0; i < NTTimesSections.Length; i++)
            sectionPicker.AddItem(NTTimesSectionLabel(NTTimesSections[i]), i);
        sectionPicker.Select(Array.IndexOf(NTTimesSections, sectionValue));
        var sectionIndex = Array.IndexOf(NTTimesSections, sectionValue);
        sectionPicker.OnItemSelected += args =>
        {
            if (args.Id >= 0 && args.Id < NTTimesSections.Length)
                sectionIndex = args.Id;
        };
        root.AddChild(sectionPicker);

        var imageValue = article?.ImageId ?? string.Empty;
        if (!NTTimesImages.Contains(imageValue))
            imageValue = string.Empty;

        root.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-field-image"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });

        var imagePreviewHolder = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#071226"),
                BorderColor = Color.FromHex("#3D557D"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 4,
                ContentMarginRightOverride = 4,
                ContentMarginTopOverride = 4,
                ContentMarginBottomOverride = 4,
            },
        };
        var imagePreview = new TextureRect
        {
            MinHeight = 128,
            HorizontalExpand = true,
            Stretch = TextureRect.StretchMode.KeepAspectCentered,
        };
        imagePreviewHolder.AddChild(imagePreview);
        root.AddChild(imagePreviewHolder);

        var imageButtons = new GridContainer
        {
            Columns = 4,
            HorizontalExpand = true,
            HSeparationOverride = 4,
        };
        root.AddChild(imageButtons);
        var imageButtonsList = new List<Button>();

        void RefreshImageSelection()
        {
            imagePreview.Texture = GetNTTimesImage(imageValue);
            imagePreviewHolder.Visible = imageValue != string.Empty;
            for (var i = 0; i < NTTimesImages.Length; i++)
            {
                var selected = NTTimesImages[i] == imageValue;
                var btn = imageButtonsList[i];
                btn.StyleBoxOverride = new StyleBoxFlat
                {
                    BackgroundColor = selected ? Color.FromHex(NTTimesGold) : Color.FromHex("#102447"),
                    BorderColor = Color.FromHex(selected ? "#F0C24B" : "#3D557D"),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 3,
                    ContentMarginRightOverride = 3,
                };
                btn.Label.FontColorOverride = Color.FromHex(selected ? "#111111" : "#FFFFFF");
            }
        }

        for (var i = 0; i < NTTimesImages.Length; i++)
        {
            var captured = NTTimesImages[i];
            var label = captured == string.Empty ? "Без фото" : captured[^1].ToString();
            var imageButton = new Button
            {
                Text = label,
                MinHeight = 24,
                MaxHeight = 24,
                HorizontalExpand = true,
                TextAlign = Label.AlignMode.Center,
                ModulateSelfOverride = Color.White,
                StyleBoxOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#102447") },
            };
            imageButton.Label.FontOverride = _ntSmallFont;
            imageButton.Label.FontColorOverride = Color.FromHex("#FFFFFF");
            imageButton.Label.VAlign = Label.VAlignMode.Center;
            imageButton.OnPressed += _ =>
            {
                imageValue = captured;
                RefreshImageSelection();
            };
            imageButtonsList.Add(imageButton);
            imageButtons.AddChild(imageButton);
        }

        var selectedImageLabel = new Label
        {
            Text = NTTimesImageLabel(imageValue),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesMuted),
        };
        root.AddChild(selectedImageLabel);

        root.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-field-body"),
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex(NTTimesGold),
        });
        var bodyHost = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#0A1730"),
                BorderColor = Color.FromHex("#3D557D"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 6,
                ContentMarginRightOverride = 6,
                ContentMarginTopOverride = 4,
                ContentMarginBottomOverride = 4,
            },
        };
        var bodyInput = new TextEdit
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            MinHeight = 220,
            TextRope = new Rope.Leaf(article?.Body ?? string.Empty),
            Stylesheet = CreateNTTimesTextEditStylesheet(),
        };
        bodyHost.AddChild(bodyInput);
        root.AddChild(bodyHost);

        var statusLabel = new Label
        {
            HorizontalExpand = true,
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex("#FFB4B4"),
        };
        root.AddChild(statusLabel);

        var buttons = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        root.AddChild(buttons);

        var editId = article?.Id ?? string.Empty;
        buttons.AddChild(CreateNTTimesButton(
            article == null ? _localization.GetString("nttimes-publish") : _localization.GetString("nttimes-save-edit"),
            () =>
            {
                var title = titleInput.Text.Trim();
                var subtitle = subtitleInput.Text.Trim();
                var body = Rope.Collapse(bodyInput.TextRope).Trim();
                if (title.Length < 3)
                {
                    statusLabel.Text = WrapTextByWidth(_localization.GetString("nttimes-error-title-short"), _ntSmallFont, 470f);
                    return;
                }
                if (body.Length < 10)
                {
                    statusLabel.Text = WrapTextByWidth(_localization.GetString("nttimes-error-body-short"), _ntSmallFont, 470f);
                    return;
                }
                if (title.Length > 120 || subtitle.Length > 240 || body.Length > 16000)
                {
                    statusLabel.Text = WrapTextByWidth(_localization.GetString("nttimes-error-too-long"), _ntSmallFont, 470f);
                    return;
                }
                var section = NTTimesSections[Math.Clamp(sectionIndex, 0, NTTimesSections.Length - 1)];
                _boundUi?.SendMessage(new CartridgeUiMessage(new NTTimesUiMessageEvent(
                    NTTimesUiAction.SaveArticle,
                    articleId: editId,
                    title: title,
                    subtitle: subtitle,
                    body: body,
                    section: section,
                    imageId: imageValue)));
                _ntTimesView = "front";
                _ntTimesArticleId = string.Empty;
                _ntTimesNotice = string.Empty;
                UpdateNTTimesAddress();
                RenderNTTimes();
            },
            true));
        buttons.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-cancel"), () => GoToNTTimesView("front")));

        RefreshImageSelection();
    }

    private void RenderNTTimesApply()
    {
        if (_ntTimesIsEditor)
        {
            _ntTimesContent.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = CreateNTTimesPanelStyle(),
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth(_localization.GetString("nttimes-error-already-editor"), _ntBodyFont, 470f),
                        FontOverride = _ntBodyFont,
                        FontColorOverride = Color.FromHex("#FFFFFF"),
                    },
                },
            });
            return;
        }

        _ntTimesContent.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
        _ntTimesContent.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-apply-title"),
            FontOverride = _ntTitleFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });
        _ntTimesContent.AddChild(new Label
        {
            Text = WrapTextByWidth(_localization.GetString("nttimes-apply-intro"), _ntBodyFont, 480f),
            FontOverride = _ntBodyFont,
            FontColorOverride = Color.FromHex("#D6E0F0"),
        });

        var form = new PanelContainer
        {
            PanelOverride = CreateNTTimesPanelStyle(),
        };
        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        form.AddChild(root);
        _ntTimesContent.AddChild(form);

        LineEdit AddField(string labelKey, string placeholderKey)
        {
            root.AddChild(new Label
            {
                Text = _localization.GetString(labelKey),
                FontOverride = _ntSmallFont,
                FontColorOverride = Color.FromHex(NTTimesGold),
            });
            var edit = CreateNTTimesLineEdit(_localization.GetString(placeholderKey), string.Empty);
            root.AddChild(edit);
            return edit;
        }

        TextEdit AddTextArea(string labelKey, int minHeight)
        {
            root.AddChild(new Label
            {
                Text = _localization.GetString(labelKey),
                FontOverride = _ntSmallFont,
                FontColorOverride = Color.FromHex(NTTimesGold),
            });
            var host = new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#0A1730"),
                    BorderColor = Color.FromHex("#3D557D"),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 6,
                    ContentMarginRightOverride = 6,
                    ContentMarginTopOverride = 4,
                    ContentMarginBottomOverride = 4,
                },
            };
            var edit = new TextEdit
            {
                HorizontalExpand = true,
                MinHeight = minHeight,
                Stylesheet = CreateNTTimesTextEditStylesheet(),
            };
            host.AddChild(edit);
            root.AddChild(host);
            return edit;
        }

        var nameInput = AddField("nttimes-apply-name", "nttimes-apply-name");
        var positionInput = AddField("nttimes-apply-position", "nttimes-apply-position");
        var departmentInput = AddField("nttimes-apply-department", "nttimes-apply-department");
        var experienceInput = AddField("nttimes-apply-experience", "nttimes-apply-experience");
        var reasonInput = AddTextArea("nttimes-apply-reason", 76);
        var sampleInput = AddTextArea("nttimes-apply-sample", 90);

        var status = new Label
        {
            HorizontalExpand = true,
            FontOverride = _ntSmallFont,
            FontColorOverride = Color.FromHex("#FFB4B4"),
        };
        root.AddChild(status);

        var buttons = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        root.AddChild(buttons);

        buttons.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-apply-submit"), () =>
        {
            var name = nameInput.Text.Trim();
            var position = positionInput.Text.Trim();
            var department = departmentInput.Text.Trim();
            var experience = experienceInput.Text.Trim();
            var reason = Rope.Collapse(reasonInput.TextRope).Trim();
            var sample = Rope.Collapse(sampleInput.TextRope).Trim();
            if (name.Length < 2 || position.Length < 2 || department.Length < 2 ||
                experience.Length < 5 || reason.Length < 10 || sample.Length < 20)
            {
                status.Text = WrapTextByWidth(_localization.GetString("nttimes-error-application-short"), _ntSmallFont, 470f);
                return;
            }
            if (name.Length > 80 || position.Length > 80 || department.Length > 80 ||
                experience.Length > 300 || reason.Length > 1200 || sample.Length > 3000)
            {
                status.Text = WrapTextByWidth(_localization.GetString("nttimes-error-too-long"), _ntSmallFont, 470f);
                return;
            }

            _boundUi?.SendMessage(new CartridgeUiMessage(new NTTimesUiMessageEvent(
                NTTimesUiAction.SubmitApplication,
                applicantName: name,
                applicantPosition: position,
                applicantDepartment: department,
                applicantExperience: experience,
                applicantReason: reason,
                applicantSample: sample)));
            _ntTimesView = "front";
            _ntTimesNotice = string.Empty;
            UpdateNTTimesAddress();
            RenderNTTimes();
        }, true));
        buttons.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-cancel"), () => GoToNTTimesView("front")));
    }

    private void RenderNTTimesAdmin()
    {
        if (!_ntTimesIsAdmin)
        {
            _ntTimesContent.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = CreateNTTimesPanelStyle(),
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth(_localization.GetString("nttimes-error-not-admin"), _ntBodyFont, 470f),
                        FontOverride = _ntBodyFont,
                        FontColorOverride = Color.FromHex("#FFE0E0"),
                    },
                },
            });
            return;
        }

        _ntTimesContent.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-back"), () => GoToNTTimesView("front")));
        _ntTimesContent.AddChild(new Label
        {
            Text = _localization.GetString("nttimes-admin-title"),
            FontOverride = _ntTitleFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });

        if (_ntTimesApplications.Count == 0)
        {
            _ntTimesContent.AddChild(new PanelContainer
            {
                PanelOverride = CreateNTTimesPanelStyle(),
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth(_localization.GetString("nttimes-admin-empty"), _ntBodyFont, 470f),
                        FontOverride = _ntBodyFont,
                        FontColorOverride = Color.FromHex("#FFFFFF"),
                    },
                },
            });
            return;
        }

        foreach (var application in _ntTimesApplications)
        {
            var panel = new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = new Color(8 / 255f, 20 / 255f, 44 / 255f, 0.86f),
                    BorderColor = Color.FromHex(application.Status == "pending" ? NTTimesGold : "#FFFFFF44"),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 10,
                    ContentMarginRightOverride = 10,
                    ContentMarginTopOverride = 10,
                    ContentMarginBottomOverride = 10,
                },
            };
            var box = new BoxContainer
            {
                Orientation = LayoutOrientation.Vertical,
                HorizontalExpand = true,
                SeparationOverride = 4,
            };
            panel.AddChild(box);
            _ntTimesContent.AddChild(panel);

            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"{application.Name} — {application.Position}", _ntTitleFont, 480f),
                FontOverride = _ntTitleFont,
                FontColorOverride = Color.FromHex("#FFFFFF"),
            });
            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"Сикей: {application.CKey} · {_localization.GetString("nttimes-admin-created")}: {NTTimesDate(application.Created)}", _ntSmallFont, 480f),
                FontOverride = _ntSmallFont,
                FontColorOverride = Color.FromHex(NTTimesMuted),
            });
            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"{_localization.GetString("nttimes-admin-status")}: {_localization.GetString($"nttimes-status-{application.Status}")}", _ntSmallFont, 480f),
                FontOverride = _ntSmallFont,
                FontColorOverride = Color.FromHex(application.Status == "pending" ? NTTimesGold : "#C9F7DE"),
            });
            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"Отдел: {application.Department}", _ntBodyFont, 480f),
                FontOverride = _ntBodyFont,
                FontColorOverride = Color.FromHex("#E1E8F5"),
            });
            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"Опыт: {application.Experience}", _ntBodyFont, 480f),
                FontOverride = _ntBodyFont,
                FontColorOverride = Color.FromHex("#E1E8F5"),
            });
            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"Причина: {application.Reason}", _ntBodyFont, 480f),
                FontOverride = _ntBodyFont,
                FontColorOverride = Color.FromHex("#E1E8F5"),
            });
            box.AddChild(new Label
            {
                Text = WrapTextByWidth($"Пример: {application.Sample}", _ntBodyFont, 480f),
                FontOverride = _ntBodyFont,
                FontColorOverride = Color.FromHex("#E1E8F5"),
            });

            if (application.Status == "pending")
            {
                var actions = new BoxContainer
                {
                    Orientation = LayoutOrientation.Horizontal,
                    HorizontalExpand = true,
                    SeparationOverride = 6,
                };
                box.AddChild(actions);
                var id = application.Id;
                actions.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-admin-approve"), () =>
                {
                    _boundUi?.SendMessage(new CartridgeUiMessage(new NTTimesUiMessageEvent(
                        NTTimesUiAction.ReviewApplication,
                        applicationId: id,
                        approve: true)));
                }, true));
                actions.AddChild(CreateNTTimesButton(_localization.GetString("nttimes-admin-reject"), () =>
                {
                    _boundUi?.SendMessage(new CartridgeUiMessage(new NTTimesUiMessageEvent(
                        NTTimesUiAction.ReviewApplication,
                        applicationId: id,
                        approve: false)));
                }, danger: true));
            }
        }
    }

    private bool IsNTTimesQuery(string normalized)
    {
        return normalized.Contains("nttimes") ||
               normalized.Contains("nttimes.inspace") ||
               normalized.Contains("ньюйорктаймс") ||
               normalized.Contains("newyorktimes") ||
               normalized.Contains("новост");
    }

    private void AddNTTimesSiteEntry()
    {
        AddSiteEntry(
            _localization.GetString("nttimes-site-name"),
            "/Textures/_Daiquiri/Googolplex/nttimes/banner.png",
            _localization.GetString("nttimes-site-description"),
            ShowNTTimesPage);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client.Resources;
using Content.Shared.CartridgeLoader;
using Content.Shared.CartridgeLoader.Cartridges;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;
using Robust.Shared.Utility;
using Color = Robust.Shared.Maths.Color;

namespace Content.Client._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class GoogolplexUiFragment
{
    private PanelContainer _meBooksPage = null!;
    private BoxContainer _meBooksContent = null!;
    private BoxContainer _meBooksListHost = null!;
    private Label _meBooksStatsLabel = null!;
    private LineEdit _meBooksSearchInput = null!;
    private string _meBooksSearch = string.Empty;
    private string _meBooksGenre = string.Empty;
    private bool _meBooksOnlyMine;
    private bool _meBooksDraftsOnly;
    private string _meBooksView = "catalog";
    private string _meBooksReadId = string.Empty;
    private int _meBooksReadPage;
    private string _meBooksPendingBookId = string.Empty;
    private string _meBooksPendingEditId = string.Empty;
    private string _meBooksNotice = string.Empty;
    private List<BookWriterBookInfo> _meBooks = new();
    private long _meBooksPrintCooldown;

    private const string MeBooksDomain = "mebooks.nt";
    private const string MeBooksInk = "#1F2933";
    private const string MeBooksMuted = "#667085";
    private const string MeBooksNavy = "#14213D";
    private const string MeBooksGold = "#FFD166";
    private const string MeBooksPaper = "#F5F1E8";
    private const string MeBooksBorder = "#D8CFBC";

    private void SetupMeBooksPage()
    {
        _meBooksPage = new PanelContainer
        {
            Visible = false,
            MouseFilter = MouseFilterMode.Stop,
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex(MeBooksPaper) },
        };
        LayoutContainer.SetAnchorLeft(_meBooksPage, 0f);
        LayoutContainer.SetAnchorTop(_meBooksPage, 0f);
        LayoutContainer.SetAnchorRight(_meBooksPage, 1f);
        LayoutContainer.SetAnchorBottom(_meBooksPage, 1f);

        var host = (LayoutContainer)Background.Children.First();
        host.AddChild(_meBooksPage);
        if (TransitionOverlay.Parent == host)
        {
            host.RemoveChild(TransitionOverlay);
            host.AddChild(TransitionOverlay);
        }

        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        _meBooksPage.AddChild(root);

        var navBar = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex(MeBooksNavy),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
                ContentMarginTopOverride = 4,
                ContentMarginBottomOverride = 4,
            },
        };
        var nav = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        navBar.AddChild(nav);
        root.AddChild(navBar);

        var home = new TextureButton
        {
            TextureNormal = _resourceCache.GetTexture("/Textures/Interface/home.png"),
            Modulate = Color.FromHex(MeBooksGold),
            MinWidth = 24,
            MaxWidth = 24,
            MinHeight = 24,
            MaxHeight = 24,
            VerticalAlignment = VAlignment.Center,
        };
        home.OnPressed += _ => ShowSearchPage();
        nav.AddChild(home);

        var backLink = CreateMeBooksFlatLink(_localization.GetString("googolplex-nav-back"), ShowSearchPage);
        nav.AddChild(backLink);

        var logo = CreateMeBooksLinkButton("MeBooks", ShowMeBooksCatalog);
        logo.Label.FontOverride = _pixelFont;
        logo.Label.FontColorOverride = Color.FromHex(MeBooksGold);
        nav.AddChild(logo);

        nav.AddChild(new Control { HorizontalExpand = true });

        var catalogLink = CreateMeBooksFlatLink("Каталог", ShowMeBooksCatalog);
        nav.AddChild(catalogLink);

        var newBookLink = CreateMeBooksFlatLink("Написать", () => ShowMeBooksEditorView(null));
        newBookLink.Label.FontColorOverride = Color.FromHex(MeBooksGold);
        nav.AddChild(newBookLink);

        var scroll = new ScrollContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            HScrollEnabled = false,
        };
        root.AddChild(scroll);

        _meBooksContent = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 8,
            Margin = new Thickness(8),
        };
        scroll.AddChild(_meBooksContent);
    }

    private Button CreateMeBooksLinkButton(string text, Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            StyleBoxOverride = new StyleBoxEmpty(),
            ModulateSelfOverride = Color.White,
            MinHeight = 24,
            MaxHeight = 24,
            TextAlign = Label.AlignMode.Center,
        };
        button.Label.FontOverride = _smallPixelFont;
        button.Label.FontColorOverride = Color.FromHex(MeBooksGold);
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ => onPressed();
        return button;
    }

    private Button CreateMeBooksFlatLink(string text, Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            StyleBoxOverride = new StyleBoxEmpty(),
            ModulateSelfOverride = Color.White,
            MinHeight = 24,
            MaxHeight = 24,
            TextAlign = Label.AlignMode.Center,
        };
        button.Label.FontOverride = _smallPixelFont;
        button.Label.FontColorOverride = Color.FromHex("#FFFFFF");
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ => onPressed();
        return button;
    }

    private Button CreateMeBooksButton(string text, Action onPressed, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            MinHeight = 26,
            MaxHeight = 26,
            TextAlign = Label.AlignMode.Center,
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex(primary ? MeBooksGold : "#FFFFFF"),
                BorderColor = Color.FromHex(primary ? "#B8860B" : "#B9AE97"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
            },
        };
        button.Label.FontOverride = _smallPixelFont;
        button.Label.FontColorOverride = Color.FromHex(primary ? MeBooksNavy : MeBooksInk);
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ => onPressed();
        return button;
    }

    private Button CreateMeBooksDangerButton(string text, Action onPressed)
    {
        var button = CreateMeBooksButton(text, onPressed);
        button.Label.FontColorOverride = Color.FromHex("#B42318");
        button.StyleBoxOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#FFF5F4"),
            BorderColor = Color.FromHex("#F3B8B2"),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 8,
            ContentMarginRightOverride = 8,
        };
        return button;
    }

    private Stylesheet CreateMeBooksInputStylesheet()
    {
        return new Stylesheet(new[]
        {
            new StyleRule(
                new SelectorElement(typeof(LineEdit), null, null, null),
                new StyleProperty[]
                {
                    new StyleProperty("font", _textFont),
                    new StyleProperty("font-color", Color.FromHex(MeBooksInk)),
                    new StyleProperty("stylebox", new StyleBoxFlat
                    {
                        BackgroundColor = Color.FromHex("#FFFFFF"),
                        BorderColor = Color.FromHex(MeBooksBorder),
                        BorderThickness = new Thickness(1),
                        ContentMarginLeftOverride = 6,
                        ContentMarginRightOverride = 6,
                        ContentMarginTopOverride = 4,
                        ContentMarginBottomOverride = 4,
                    }),
                }),
        });
    }

    private void ShowMeBooksPage()
    {
        ShowMeBooksPage(MeBooksDomain);
    }

    private void ShowMeBooksPage(string url)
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
        _ntTimesPage.Visible = false;
        ErrorPage.Visible = false;
        _meBooksPage.Visible = true;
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
        _meBooksNotice = string.Empty;
        _meBooksPendingBookId = string.Empty;
        _meBooksPendingEditId = string.Empty;

        var path = url.Trim().ToLowerInvariant();
        if (path.StartsWith("https://"))
            path = path[8..];
        else if (path.StartsWith("http://"))
            path = path[7..];
        if (path.StartsWith(MeBooksDomain))
            path = path[MeBooksDomain.Length..].Trim('/');

        if (path.StartsWith("book/"))
        {
            _meBooksPendingBookId = path[5..];
        }
        else if (path.StartsWith("edit/"))
        {
            _meBooksPendingEditId = path[5..];
        }
        else if (path == "new")
        {
            ShowMeBooksEditorView(null);
            SetAddress($"{MeBooksDomain}/new");
            RequestMeBooks();
            return;
        }

        _meBooksView = "catalog";
        SetAddress(MeBooksDomain);
        RequestMeBooks();

        if (!ResolveMeBooksPending())
            RenderMeBooksCatalog();
    }

    private bool ResolveMeBooksPending()
    {
        if (!string.IsNullOrEmpty(_meBooksPendingBookId))
        {
            var id = _meBooksPendingBookId;
            var book = _meBooks.FirstOrDefault(b => b.Id == id);
            if (book != null)
            {
                _meBooksPendingBookId = string.Empty;
                OpenMeBooksReader(book);
                return true;
            }
        }

        if (!string.IsNullOrEmpty(_meBooksPendingEditId))
        {
            var id = _meBooksPendingEditId;
            var book = _meBooks.FirstOrDefault(b => b.Id == id);
            if (book != null && book.Editable)
            {
                _meBooksPendingEditId = string.Empty;
                ShowMeBooksEditorView(book);
                return true;
            }
        }

        return false;
    }

    private void RequestMeBooks()
    {
        _boundUi?.SendMessage(new CartridgeUiMessage(new BookWriterUiMessageEvent(BookWriterUiAction.Hello)));
    }

    public void OnBookWriterStateReceived(BookWriterUiState state)
    {
        if (_meBooksPage == null || !_meBooksPage.Visible)
            return;

        _meBooks = state.Books ?? new List<BookWriterBookInfo>();
        _meBooksPrintCooldown = state.PrintCooldown;

        if (_meBooksView == "editor")
            return;

        if (ResolveMeBooksPending())
            return;

        if (_meBooksView == "reader")
        {
            var book = _meBooks.FirstOrDefault(b => b.Id == _meBooksReadId);
            if (book == null)
            {
                _meBooksView = "catalog";
                RenderMeBooksCatalog();
                return;
            }

            RenderMeBooksReader(book);
            return;
        }

        if (_meBooksListHost != null)
        {
            RenderMeBooksResults();
            UpdateMeBooksStats();
        }
        else
        {
            RenderMeBooksCatalog();
        }
    }

    private void ShowMeBooksCatalog()
    {
        _meBooksView = "catalog";
        _meBooksNotice = string.Empty;
        _meBooksPendingBookId = string.Empty;
        _meBooksPendingEditId = string.Empty;
        SetAddress(MeBooksDomain);
        RenderMeBooksCatalog();
    }

    private void RenderMeBooksCatalog()
    {
        _meBooksContent.RemoveAllChildren();
        _meBooksListHost = null!;

        var hero = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex(MeBooksNavy),
                BorderColor = Color.FromHex(MeBooksGold),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 12,
                ContentMarginRightOverride = 12,
                ContentMarginTopOverride = 10,
                ContentMarginBottomOverride = 10,
            },
        };
        var heroBox = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        heroBox.AddChild(new Label
        {
            Text = "MeBooks",
            FontOverride = _bigFont,
            FontColorOverride = Color.FromHex(MeBooksGold),
        });
        heroBox.AddChild(new Label
        {
            Text = "Электронная библиотека станции",
            FontOverride = _pixelFont,
            FontColorOverride = Color.FromHex("#FFFFFF"),
        });
        heroBox.AddChild(new Label
        {
            Text = WrapTextByWidth("Читайте чужие книги, публикуйте свои и печатайте их прямо с терминала.", _smallPixelFont, 470f),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#D7DEEA"),
        });
        hero.AddChild(heroBox);
        _meBooksContent.AddChild(hero);

        var toolbar = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(MeBooksBorder),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
                ContentMarginTopOverride = 8,
                ContentMarginBottomOverride = 8,
            },
        };
        var toolbarBox = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        toolbar.AddChild(toolbarBox);
        _meBooksContent.AddChild(toolbar);

        _meBooksSearchInput = new LineEdit
        {
            HorizontalExpand = true,
            PlaceHolder = Loc.GetString("book-writer-search-placeholder"),
            Text = _meBooksSearch,
            Stylesheet = CreateMeBooksInputStylesheet(),
        };
        _meBooksSearchInput.OnTextChanged += _ =>
        {
            _meBooksSearch = _meBooksSearchInput.Text;
            RenderMeBooksResults();
            UpdateMeBooksStats();
        };
        toolbarBox.AddChild(_meBooksSearchInput);

        var filterRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        toolbarBox.AddChild(filterRow);

        var genrePick = new OptionButton
        {
            HorizontalExpand = true,
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(MeBooksBorder),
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
                        new StyleProperty("font", _smallPixelFont),
                        new StyleProperty("font-color", Color.FromHex(MeBooksInk)),
                    }),
            }),
        };
        genrePick.AddItem(Loc.GetString("book-writer-genre-all"), 0);
        for (var i = 0; i < BookWriterCovers.Genres.Length; i++)
            genrePick.AddItem(Loc.GetString(BookWriterCovers.Genres[i].Loc), i + 1);
        var selectedGenre = string.IsNullOrEmpty(_meBooksGenre)
            ? 0
            : Array.FindIndex(BookWriterCovers.Genres, g => g.Value == _meBooksGenre) + 1;
        if (selectedGenre < 0)
            selectedGenre = 0;
        genrePick.Select(selectedGenre);
        genrePick.OnItemSelected += args =>
        {
            _meBooksGenre = args.Id <= 0 ? string.Empty : BookWriterCovers.Genres[args.Id - 1].Value;
            RenderMeBooksResults();
            UpdateMeBooksStats();
        };
        filterRow.AddChild(genrePick);

        filterRow.AddChild(CreateMeBooksButton(_meBooksOnlyMine ? "Мои ✓" : "Мои", () =>
        {
            _meBooksOnlyMine = !_meBooksOnlyMine;
            RenderMeBooksCatalog();
        }, _meBooksOnlyMine));

        filterRow.AddChild(CreateMeBooksButton(_meBooksDraftsOnly ? "Черновики ✓" : "Черновики", () =>
        {
            _meBooksDraftsOnly = !_meBooksDraftsOnly;
            RenderMeBooksCatalog();
        }, _meBooksDraftsOnly));

        filterRow.AddChild(CreateMeBooksButton("Написать книгу", () => ShowMeBooksEditorView(null), true));

        _meBooksStatsLabel = new Label
        {
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        };
        _meBooksContent.AddChild(_meBooksStatsLabel);

        _meBooksListHost = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        _meBooksContent.AddChild(_meBooksListHost);

        UpdateMeBooksStats();
        RenderMeBooksResults();
    }

    private void UpdateMeBooksStats()
    {
        if (_meBooksStatsLabel == null)
            return;

        var visible = FilterMeBooks().ToList();
        var total = _meBooks.Count;
        _meBooksStatsLabel.Text = WrapTextByWidth($"В каталоге: {visible.Count} из {total} книг", _smallPixelFont, 480f);
    }

    private IEnumerable<BookWriterBookInfo> FilterMeBooks()
    {
        var query = _meBooksSearch.Trim();
        return _meBooks
            .Where(book =>
            {
                if (_meBooksOnlyMine && !book.Editable)
                    return false;
                if (_meBooksDraftsOnly && !book.Draft)
                    return false;
                if (!string.IsNullOrEmpty(_meBooksGenre) && book.Genre != _meBooksGenre)
                    return false;
                if (query.Length == 0)
                    return true;
                return book.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                       || book.Author.Contains(query, StringComparison.OrdinalIgnoreCase)
                       || book.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
                       || Loc.GetString($"book-writer-genre-{book.Genre}").Contains(query, StringComparison.OrdinalIgnoreCase);
            })
            .OrderByDescending(book => book.Draft)
            .ThenBy(book => book.Title, StringComparer.OrdinalIgnoreCase);
    }

    private void RenderMeBooksResults()
    {
        if (_meBooksListHost == null)
            return;

        _meBooksListHost.RemoveAllChildren();
        var visible = FilterMeBooks().ToList();
        if (visible.Count == 0)
        {
            _meBooksListHost.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#FFFFFF"),
                    BorderColor = Color.FromHex(MeBooksBorder),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 10,
                    ContentMarginRightOverride = 10,
                    ContentMarginTopOverride = 12,
                    ContentMarginBottomOverride = 12,
                },
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth("Книг не найдено. Попробуйте изменить фильтр или напишите свою.", _smallPixelFont, 470f),
                        FontOverride = _smallPixelFont,
                        FontColorOverride = Color.FromHex(MeBooksMuted),
                    },
                },
            });
            return;
        }

        var grid = new GridContainer
        {
            Columns = 2,
            HorizontalExpand = true,
            HSeparationOverride = 6,
            VSeparationOverride = 6,
        };
        _meBooksListHost.AddChild(grid);

        foreach (var book in visible)
            grid.AddChild(CreateMeBooksCard(book));
    }

    private PanelContainer CreateMeBooksCard(BookWriterBookInfo book)
    {
        var card = new PanelContainer
        {
            MinSize = new Vector2(248, 0),
            HorizontalExpand = true,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(book.Draft ? MeBooksGold : MeBooksBorder),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
                ContentMarginTopOverride = 8,
                ContentMarginBottomOverride = 8,
            },
        };
        var box = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        card.AddChild(box);

        var top = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        var cover = BookWriterCovers.CoverPanel(book.CoverColor, book.CoverDecor, book.CoverIcon);
        cover.MinSize = new Vector2(52, 64);
        top.AddChild(cover);

        var meta = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 2,
        };
        meta.AddChild(new Label
        {
            Text = book.Draft ? "[Черновик]" : Loc.GetString($"book-writer-genre-{book.Genre}"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(book.Draft ? "#B54708" : "#475467"),
        });
        meta.AddChild(new Label
        {
            Text = WrapTextByWidth(book.Title, _pixelFont, 170f),
            FontOverride = _pixelFont,
            FontColorOverride = Color.FromHex(MeBooksInk),
        });
        meta.AddChild(new Label
        {
            Text = WrapTextByWidth(book.Author, _smallPixelFont, 170f),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        });
        top.AddChild(meta);
        box.AddChild(top);

        box.AddChild(new Label
        {
            Text = WrapTextByWidth(book.Description, _smallPixelFont, 224f),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#475467"),
        });

        var actions = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        var id = book.Id;
        var draft = book.Draft;
        actions.AddChild(CreateMeBooksButton("Читать", () =>
        {
            if (draft)
                ShowMeBooksEditorView(book);
            else
                OpenMeBooksReader(book);
        }, true));
        box.AddChild(actions);
        return card;
    }

    private void OpenMeBooksReader(BookWriterBookInfo book)
    {
        _meBooksView = "reader";
        _meBooksReadId = book.Id;
        _meBooksReadPage = 0;
        _meBooksNotice = string.Empty;
        SetAddress($"{MeBooksDomain}/book/{book.Id}");
        RenderMeBooksReader(book);
    }

    private void RenderMeBooksReader(BookWriterBookInfo book)
    {
        _meBooksContent.RemoveAllChildren();
        _meBooksListHost = null!;
        if (book.Pages.Count == 0)
        {
            _meBooksView = "catalog";
            RenderMeBooksCatalog();
            return;
        }

        _meBooksReadPage = Math.Clamp(_meBooksReadPage, 0, book.Pages.Count - 1);

        var navRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        navRow.AddChild(CreateMeBooksButton("← В каталог", ShowMeBooksCatalog));
        navRow.AddChild(new Control { HorizontalExpand = true });
        if (book.Editable)
            navRow.AddChild(CreateMeBooksButton("Редактировать", () => ShowMeBooksEditorView(book)));
        _meBooksContent.AddChild(navRow);

        if (!string.IsNullOrEmpty(_meBooksNotice))
        {
            _meBooksContent.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = Color.FromHex("#FFF8E1"),
                    BorderColor = Color.FromHex(MeBooksGold),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 8,
                    ContentMarginRightOverride = 8,
                    ContentMarginTopOverride = 4,
                    ContentMarginBottomOverride = 4,
                },
                Children =
                {
                    new Label
                    {
                        Text = WrapTextByWidth(_meBooksNotice, _smallPixelFont, 490f),
                        FontOverride = _smallPixelFont,
                        FontColorOverride = Color.FromHex("#7A4B00"),
                    },
                },
            });
        }

        var header = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(MeBooksBorder),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 10,
                ContentMarginRightOverride = 10,
                ContentMarginTopOverride = 10,
                ContentMarginBottomOverride = 10,
            },
        };
        var headerRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 10,
        };
        var cover = BookWriterCovers.CoverPanel(book.CoverColor, book.CoverDecor, book.CoverIcon);
        cover.MinSize = new Vector2(76, 92);
        headerRow.AddChild(cover);

        var headerText = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 3,
        };
        headerText.AddChild(new Label
        {
            Text = WrapTextByWidth(book.Title, _bigFont, 360f),
            FontOverride = _bigFont,
            FontColorOverride = Color.FromHex(MeBooksInk),
        });
        headerText.AddChild(new Label
        {
            Text = WrapTextByWidth($"{book.Author} · {Loc.GetString($"book-writer-genre-{book.Genre}")}", _smallPixelFont, 390f),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        });
        headerText.AddChild(new Label
        {
            Text = WrapTextByWidth(book.Description, _smallPixelFont, 390f),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#475467"),
        });
        if (book.Draft)
        {
            headerText.AddChild(new Label
            {
                Text = WrapTextByWidth("[Черновик — виден только автору]", _smallPixelFont, 390f),
                FontOverride = _smallPixelFont,
                FontColorOverride = Color.FromHex("#B54708"),
            });
        }
        headerRow.AddChild(headerText);
        header.AddChild(headerRow);
        _meBooksContent.AddChild(header);

        var bodyPanel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(MeBooksBorder),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 14,
                ContentMarginRightOverride = 14,
                ContentMarginTopOverride = 12,
                ContentMarginBottomOverride = 12,
            },
        };
        var body = new RichTextLabel
        {
            HorizontalExpand = true,
            MinHeight = 180,
        };
        body.SetMessage(book.Pages[_meBooksReadPage]);
        bodyPanel.AddChild(body);
        _meBooksContent.AddChild(bodyPanel);

        var bar = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 8,
        };
        var prev = CreateMeBooksButton("◀ Назад", () =>
        {
            _meBooksReadPage--;
            RenderMeBooksReader(book);
        });
        prev.Disabled = _meBooksReadPage <= 0;
        var counter = new Label
        {
            Text = $"Страница {_meBooksReadPage + 1} из {book.Pages.Count}",
            HorizontalExpand = true,
            HorizontalAlignment = HAlignment.Center,
            VAlign = Label.VAlignMode.Center,
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        };
        var next = CreateMeBooksButton("Вперёд ▶", () =>
        {
            _meBooksReadPage++;
            RenderMeBooksReader(book);
        });
        next.Disabled = _meBooksReadPage >= book.Pages.Count - 1;
        bar.AddChild(prev);
        bar.AddChild(counter);
        bar.AddChild(next);
        _meBooksContent.AddChild(bar);

        var actionBar = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        var printText = _meBooksPrintCooldown > 0
            ? $"Печать через {_meBooksPrintCooldown} с"
            : "Распечатать";
        var print = CreateMeBooksButton(printText, () =>
        {
            if (_meBooksPrintCooldown > 0)
            {
                _meBooksNotice = Loc.GetString("book-writer-print-cooldown");
                RenderMeBooksReader(book);
                return;
            }
            _meBooksNotice = "Книга отправлена на печать.";
            _boundUi?.SendMessage(new CartridgeUiMessage(new BookWriterUiMessageEvent(
                BookWriterUiAction.Print,
                bookId: book.Id)));
            RenderMeBooksReader(book);
        }, true);
        print.Disabled = _meBooksPrintCooldown > 0;
        actionBar.AddChild(print);

        if (book.Editable)
        {
            actionBar.AddChild(CreateMeBooksButton("Редактировать", () => ShowMeBooksEditorView(book)));
            actionBar.AddChild(CreateMeBooksDangerButton("Удалить", () =>
            {
                _boundUi?.SendMessage(new CartridgeUiMessage(new BookWriterUiMessageEvent(
                    BookWriterUiAction.Delete,
                    bookId: book.Id)));
                ShowMeBooksCatalog();
                RequestMeBooks();
            }));
        }
        _meBooksContent.AddChild(actionBar);
    }

    private void ShowMeBooksEditorView(BookWriterBookInfo? book)
    {
        _meBooksView = "editor";
        _meBooksNotice = string.Empty;
        SetAddress(book == null ? $"{MeBooksDomain}/new" : $"{MeBooksDomain}/edit/{book.Id}");
        RenderMeBooksEditor(book);
    }

    private void RenderMeBooksEditor(BookWriterBookInfo? book)
    {
        _meBooksContent.RemoveAllChildren();
        _meBooksListHost = null!;

        var editId = book?.Id ?? string.Empty;
        var pages = book != null ? new List<string>(book.Pages) : new List<string> { string.Empty };
        if (pages.Count == 0)
            pages.Add(string.Empty);
        var page = 0;
        var variantIdx = book != null
            ? Array.FindIndex(BookWriterCovers.Variants,
                v => v.Color == book.CoverColor && v.Decor == book.CoverDecor && v.Icon == book.CoverIcon)
            : 0;
        if (variantIdx < 0)
            variantIdx = 0;
        var genreIdx = book != null
            ? Array.FindIndex(BookWriterCovers.Genres, g => g.Value == book.Genre)
            : 0;
        if (genreIdx < 0)
            genreIdx = 0;

        var navRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        if (book != null && !book.Draft)
        {
            navRow.AddChild(CreateMeBooksButton("← К книге", () =>
            {
                _meBooksView = "reader";
                OpenMeBooksReader(book);
            }));
        }
        else
        {
            navRow.AddChild(CreateMeBooksButton("← В каталог", ShowMeBooksCatalog));
        }
        navRow.AddChild(new Label
        {
            Text = book == null ? "Новая книга" : "Редактирование книги",
            HorizontalExpand = true,
            HorizontalAlignment = HAlignment.Center,
            VAlign = Label.VAlignMode.Center,
            FontOverride = _pixelFont,
            FontColorOverride = Color.FromHex(MeBooksInk),
        });
        _meBooksContent.AddChild(navRow);

        var form = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(MeBooksBorder),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 10,
                ContentMarginRightOverride = 10,
                ContentMarginTopOverride = 10,
                ContentMarginBottomOverride = 10,
            },
        };
        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        form.AddChild(root);
        _meBooksContent.AddChild(form);

        var titleInput = new LineEdit
        {
            HorizontalExpand = true,
            PlaceHolder = Loc.GetString("book-writer-title-placeholder"),
            Text = book?.Title ?? string.Empty,
            Stylesheet = CreateMeBooksInputStylesheet(),
        };
        root.AddChild(titleInput);

        var descInput = new LineEdit
        {
            HorizontalExpand = true,
            PlaceHolder = Loc.GetString("book-writer-desc-placeholder"),
            Text = book?.Description ?? string.Empty,
            Stylesheet = CreateMeBooksInputStylesheet(),
        };
        root.AddChild(descInput);

        root.AddChild(new Label
        {
            Text = Loc.GetString("book-writer-cover"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        });
        var coverRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        root.AddChild(coverRow);
        var coverHolder = new PanelContainer { VerticalAlignment = VAlignment.Center };
        var variantName = new Label
        {
            HorizontalExpand = true,
            VAlign = Label.VAlignMode.Center,
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksInk),
        };
        var coverPrev = CreateMeBooksButton("◀", () =>
        {
            variantIdx = (variantIdx - 1 + BookWriterCovers.Variants.Length) % BookWriterCovers.Variants.Length;
            RefreshEditorCover();
        });
        var coverNext = CreateMeBooksButton("▶", () =>
        {
            variantIdx = (variantIdx + 1) % BookWriterCovers.Variants.Length;
            RefreshEditorCover();
        });
        coverRow.AddChild(coverPrev);
        coverRow.AddChild(coverHolder);
        coverRow.AddChild(variantName);
        coverRow.AddChild(coverNext);

        root.AddChild(new Label
        {
            Text = Loc.GetString("book-writer-genre"),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        });
        var genreRow = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        root.AddChild(genreRow);
        var genreName = new Label
        {
            HorizontalExpand = true,
            VAlign = Label.VAlignMode.Center,
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksInk),
        };
        var genrePrev = CreateMeBooksButton("◀", () =>
        {
            genreIdx = (genreIdx - 1 + BookWriterCovers.Genres.Length) % BookWriterCovers.Genres.Length;
            RefreshEditorGenre();
        });
        var genreNext = CreateMeBooksButton("▶", () =>
        {
            genreIdx = (genreIdx + 1) % BookWriterCovers.Genres.Length;
            RefreshEditorGenre();
        });
        genreRow.AddChild(genrePrev);
        genreRow.AddChild(genreName);
        genreRow.AddChild(genreNext);

        var pageBar = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        var bodyHost = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FFFFFF"),
                BorderColor = Color.FromHex(MeBooksBorder),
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
            Stylesheet = new Stylesheet(new[]
            {
                new StyleRule(
                    new SelectorElement(typeof(TextEdit), null, null, null),
                    new StyleProperty[]
                    {
                        new StyleProperty("font", _textFont),
                        new StyleProperty("font-color", Color.FromHex(MeBooksInk)),
                        new StyleProperty("cursor-color", Color.FromHex(MeBooksInk)),
                    }),
            }),
        };
        bodyHost.AddChild(bodyInput);
        var prevPage = CreateMeBooksButton("◀", () => { });
        var counter = new Label
        {
            HorizontalExpand = true,
            HorizontalAlignment = HAlignment.Center,
            VAlign = Label.VAlignMode.Center,
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex(MeBooksMuted),
        };
        var nextPage = CreateMeBooksButton("▶", () => { });
        var addPage = CreateMeBooksButton(Loc.GetString("book-writer-add-page"), () => { });
        pageBar.AddChild(prevPage);
        pageBar.AddChild(counter);
        pageBar.AddChild(nextPage);
        pageBar.AddChild(addPage);
        root.AddChild(pageBar);
        root.AddChild(bodyHost);

        var status = new Label
        {
            HorizontalExpand = true,
            ClipText = true,
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#B42318"),
        };
        root.AddChild(status);

        var buttons = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        root.AddChild(buttons);

        buttons.AddChild(CreateMeBooksButton(Loc.GetString("book-writer-save-draft"), () => TrySaveMeBooksEditor(true), true));
        buttons.AddChild(CreateMeBooksButton(Loc.GetString("book-writer-publish"), () => TrySaveMeBooksEditor(false), true));
        buttons.AddChild(CreateMeBooksButton(Loc.GetString("book-writer-cancel"), ShowMeBooksCatalog));

        void RefreshEditorCover()
        {
            var variant = BookWriterCovers.Variants[variantIdx];
            variantName.Text = WrapTextByWidth(Loc.GetString(variant.Loc), _smallPixelFont, 220f);
            coverHolder.RemoveAllChildren();
            var preview = BookWriterCovers.CoverPanel(variant.Color, variant.Decor, variant.Icon);
            preview.MinSize = new Vector2(44, 54);
            coverHolder.AddChild(preview);
        }

        void RefreshEditorGenre()
        {
            genreName.Text = WrapTextByWidth(Loc.GetString(BookWriterCovers.Genres[genreIdx].Loc), _smallPixelFont, 260f);
        }

        void RefreshEditorPage()
        {
            counter.Text = $"{page + 1} / {pages.Count}";
            prevPage.Disabled = page <= 0;
            nextPage.Disabled = page >= pages.Count - 1;
            addPage.Disabled = pages.Count >= 12;
            bodyInput.TextRope = new Rope.Leaf(pages[page]);
        }

        void FlipEditorPage(int direction)
        {
            pages[page] = Rope.Collapse(bodyInput.TextRope);
            page = Math.Clamp(page + direction, 0, pages.Count - 1);
            RefreshEditorPage();
        }

        prevPage.OnPressed += _ => FlipEditorPage(-1);
        nextPage.OnPressed += _ => FlipEditorPage(1);
        addPage.OnPressed += _ =>
        {
            pages[page] = Rope.Collapse(bodyInput.TextRope);
            if (pages.Count >= 12)
                return;
            pages.Add(string.Empty);
            page = pages.Count - 1;
            RefreshEditorPage();
        };

        void TrySaveMeBooksEditor(bool draft)
        {
            pages[page] = Rope.Collapse(bodyInput.TextRope);
            var title = titleInput.Text.Trim();
            if (title.Length < 3)
            {
                status.Text = WrapTextByWidth(Loc.GetString("book-writer-err-title"), _smallPixelFont, 470f);
                return;
            }
            if (title.Length > 64 || descInput.Text.Trim().Length > 140)
            {
                status.Text = WrapTextByWidth(Loc.GetString("book-writer-err-long"), _smallPixelFont, 470f);
                return;
            }
            if (!pages.Any(p => p.Trim().Length > 0))
            {
                status.Text = WrapTextByWidth(Loc.GetString("book-writer-err-empty"), _smallPixelFont, 470f);
                return;
            }
            if (pages.Count > 12 || pages.Any(p => p.Length > 12000))
            {
                status.Text = WrapTextByWidth(Loc.GetString("book-writer-err-long"), _smallPixelFont, 470f);
                return;
            }

            var variant = BookWriterCovers.Variants[variantIdx];
            var genre = BookWriterCovers.Genres[genreIdx];
            _boundUi?.SendMessage(new CartridgeUiMessage(new BookWriterUiMessageEvent(
                BookWriterUiAction.Save,
                bookId: editId,
                title: title,
                description: descInput.Text.Trim(),
                coverColor: variant.Color,
                coverDecor: variant.Decor,
                coverIcon: variant.Icon,
                genre: genre.Value,
                draft: draft,
                pages: new List<string>(pages))));
            _meBooksView = "catalog";
            _meBooksNotice = "Книга сохранена.";
            SetAddress(MeBooksDomain);
            RenderMeBooksCatalog();
            RequestMeBooks();
        }

        RefreshEditorCover();
        RefreshEditorGenre();
        RefreshEditorPage();
    }

    private bool IsMeBooksQuery(string normalized)
    {
        return normalized.Contains("mebooks") ||
               normalized.Contains("mebook") ||
               normalized.Contains("книг") ||
               normalized.Contains("book") ||
               normalized.Contains("библиот") ||
               normalized.Contains("литератур");
    }

    private void AddMeBooksSiteEntry()
    {
        var entry = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalAlignment = HAlignment.Left,
            SeparationOverride = 4,
            Margin = new Thickness(0, 0, 0, 6),
        };

        var button = new Button
        {
            MinWidth = 240,
            MaxWidth = 240,
            MinHeight = 60,
            MaxHeight = 60,
            HorizontalAlignment = HAlignment.Left,
            MouseFilter = MouseFilterMode.Stop,
            TextAlign = Label.AlignMode.Center,
            Text = "MeBooks",
            ModulateSelfOverride = Color.White,
            StyleBoxOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex(MeBooksNavy),
                BorderColor = Color.FromHex(MeBooksGold),
                BorderThickness = new Thickness(2),
            },
        };
        button.Label.FontOverride = _bigFont;
        button.Label.FontColorOverride = Color.FromHex(MeBooksGold);
        button.Label.VAlign = Label.VAlignMode.Center;
        button.OnPressed += _ => ShowMeBooksPage();
        entry.AddChild(button);

        entry.AddChild(new Label
        {
            Text = WrapTextByWidth("MeBooks", _pixelFont, 460f),
            FontOverride = _pixelFont,
            FontColorOverride = Color.FromHex("#111111"),
            HorizontalAlignment = HAlignment.Left,
        });

        entry.AddChild(new Label
        {
            Text = WrapTextByWidth("mebooks.nt — электронная библиотека станции", _smallPixelFont, 460f),
            FontOverride = _smallPixelFont,
            FontColorOverride = Color.FromHex("#555555"),
            HorizontalAlignment = HAlignment.Left,
        });

        SitesContent.AddChild(entry);
    }
}

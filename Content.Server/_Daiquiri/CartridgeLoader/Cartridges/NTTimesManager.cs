using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Robust.Shared.ContentPack;
using Robust.Shared.IoC;

namespace Content.Server._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class NTTimesManager
{
    [Dependency] private IResourceManager _resources = default!;

    private const string SaveFileName = "nttimes.json";
    private const int MaxTitleLength = 120;
    private const int MaxSubtitleLength = 240;
    private const int MaxBodyLength = 16000;
    private const int MaxNameLength = 80;
    private const int MaxPositionLength = 80;
    private const int MaxDepartmentLength = 80;
    private const int MaxExperienceLength = 300;
    private const int MaxReasonLength = 1200;
    private const int MaxSampleLength = 3000;

    public static readonly string[] Sections =
    {
        "station",
        "space",
        "science",
        "politics",
        "culture",
        "incidents",
    };

    public static readonly string[] Images =
    {
        "",
        "news-1",
        "news-2",
        "news-3",
    };

    private NTTimesData? _data;

    private NTTimesData Data
    {
        get
        {
            if (_data == null)
                _data = Load();
            return _data;
        }
    }

    public IReadOnlyList<ArticleRecord> GetArticles() => Data.Articles;

    public IReadOnlyList<ApplicationRecord> GetApplications() => Data.Applications;

    public bool IsEditor(string ckey)
    {
        if (string.IsNullOrWhiteSpace(ckey))
            return false;

        return Data.Editors.Any(e => string.Equals(e, ckey, StringComparison.OrdinalIgnoreCase));
    }

    public bool HasPendingApplication(string ckey)
    {
        return Data.Applications.Any(a =>
            string.Equals(a.CKey, ckey, StringComparison.OrdinalIgnoreCase) &&
            a.Status == "pending");
    }

    public bool TrySubmitApplication(
        string ckey,
        string name,
        string position,
        string department,
        string experience,
        string reason,
        string sample,
        out string? error)
    {
        error = null;
        name = name.Trim();
        position = position.Trim();
        department = department.Trim();
        experience = experience.Trim();
        reason = reason.Trim();
        sample = sample.Trim();

        if (IsEditor(ckey))
        {
            error = "nttimes-error-already-editor";
            return false;
        }
        if (HasPendingApplication(ckey))
        {
            error = "nttimes-error-application-pending";
            return false;
        }
        if (name.Length < 2 || position.Length < 2 || department.Length < 2 ||
            experience.Length < 5 || reason.Length < 10 || sample.Length < 20)
        {
            error = "nttimes-error-application-short";
            return false;
        }
        if (name.Length > MaxNameLength || position.Length > MaxPositionLength ||
            department.Length > MaxDepartmentLength || experience.Length > MaxExperienceLength ||
            reason.Length > MaxReasonLength || sample.Length > MaxSampleLength)
        {
            error = "nttimes-error-too-long";
            return false;
        }

        Data.Applications.Add(new ApplicationRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            CKey = ckey,
            Name = name,
            Position = position,
            Department = department,
            Experience = experience,
            Reason = reason,
            Sample = sample,
            Status = "pending",
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        });
        Save();
        return true;
    }

    public bool TryReviewApplication(string applicationId, bool approve, out string? error)
    {
        error = null;
        var application = Data.Applications.FirstOrDefault(a => a.Id == applicationId);
        if (application == null)
        {
            error = "nttimes-error-application-not-found";
            return false;
        }
        if (application.Status != "pending")
        {
            error = "nttimes-error-application-reviewed";
            return false;
        }

        application.Status = approve ? "approved" : "rejected";
        if (approve && !IsEditor(application.CKey))
            Data.Editors.Add(application.CKey);
        Save();
        return true;
    }

    public bool TrySaveArticle(
        string ckey,
        string authorName,
        string? articleId,
        string title,
        string subtitle,
        string body,
        string section,
        string imageId,
        out string? error,
        out string? savedId)
    {
        error = null;
        savedId = null;
        if (!IsEditor(ckey))
        {
            error = "nttimes-error-not-editor";
            return false;
        }

        title = title.Trim();
        subtitle = subtitle.Trim();
        body = body.Trim();
        section = string.IsNullOrEmpty(section) ? "station" : section;
        imageId = imageId ?? string.Empty;

        if (title.Length < 3)
        {
            error = "nttimes-error-title-short";
            return false;
        }
        if (body.Length < 10)
        {
            error = "nttimes-error-body-short";
            return false;
        }
        if (title.Length > MaxTitleLength || subtitle.Length > MaxSubtitleLength || body.Length > MaxBodyLength)
        {
            error = "nttimes-error-too-long";
            return false;
        }
        if (!Sections.Contains(section) || !Images.Contains(imageId))
        {
            error = "nttimes-error-invalid";
            return false;
        }

        var article = articleId != null
            ? Data.Articles.FirstOrDefault(a => a.Id == articleId)
            : null;
        if (article == null)
        {
            article = new ArticleRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                AuthorName = string.IsNullOrWhiteSpace(authorName) ? ckey : authorName.Trim(),
                Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            Data.Articles.Add(article);
        }

        article.Title = title;
        article.Subtitle = subtitle;
        article.Body = body;
        article.Section = section;
        article.ImageId = imageId;
        savedId = article.Id;
        Save();
        return true;
    }

    public bool TryDeleteArticle(string articleId, bool isAdmin, out string? error)
    {
        error = null;
        if (!isAdmin)
        {
            error = "nttimes-error-not-admin";
            return false;
        }
        var article = Data.Articles.FirstOrDefault(a => a.Id == articleId);
        if (article == null)
        {
            error = "nttimes-error-article-not-found";
            return false;
        }
        Data.Articles.Remove(article);
        Save();
        return true;
    }

    private string? SavePath()
    {
        var root = _resources.UserData.RootDir;
        return root == null ? null : Path.Combine(root, SaveFileName);
    }

    private NTTimesData Load()
    {
        try
        {
            var path = SavePath();
            if (path != null && File.Exists(path))
            {
                var loaded = JsonSerializer.Deserialize<NTTimesData>(File.ReadAllText(path));
                if (loaded != null)
                {
                    loaded.Editors ??= new List<string>();
                    loaded.Applications ??= new List<ApplicationRecord>();
                    loaded.Articles ??= new List<ArticleRecord>();
                    return loaded;
                }
            }
        }
        catch
        {
        }

        var seeded = CreateSeededData();
        _data = seeded;
        Save();
        return seeded;
    }

    private void Save()
    {
        try
        {
            var path = SavePath();
            if (path != null)
                File.WriteAllText(path, JsonSerializer.Serialize(Data));
        }
        catch
        {
        }
    }

    private static NTTimesData CreateSeededData()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new NTTimesData
        {
            Editors = new List<string>(),
            Applications = new List<ApplicationRecord>(),
            Articles = new List<ArticleRecord>
            {
                new()
                {
                    Id = "seed-station-upgrade",
                    Title = "Станция переходит на новый стандарт связи",
                    Subtitle = "Инженерный отдел обещает стабильный канал для всех отделов уже к следующей смене.",
                    Body = "Центральное командование объявило о начале модернизации станционных ретрансляторов. По словам инженеров, старые каналы связи будут заменены на новую систему с повышенной пропускной способностью.\n\nВо время работ возможны короткие перебои связи в технических тоннелях. Экипажу рекомендуется сохранять спокойствие и следовать инструкциям главного инженера.\n\nОжидается, что новая сеть позволит передавать отчёты и экстренные сообщения без задержек даже во время аварийных ситуаций.",
                    Section = "station",
                    ImageId = "news-3",
                    AuthorName = "Редакция NT Times",
                    Created = now - 7200,
                },
                new()
                {
                    Id = "seed-science-discovery",
                    Title = "Учёные обнаружили аномальное завихрение в соседнем секторе",
                    Subtitle = "Спираль блюспейс-энергии видна с дальних сканеров и привлекает внимание исследовательских групп.",
                    Body = "Научный отдел сообщает о необычной пространственной аномалии, зафиксированной на границе исследованного сектора. Объект напоминает спираль и излучает слабое голубое свечение.\n\nПервичные измерения показывают, что аномалия не представляет непосредственной угрозы станции, однако её движение может изменить показания навигационных приборов.\n\nУтилизаторы и научные сотрудники, планирующие вылет в этот район, должны предварительно согласовать маршрут с командованием.",
                    Section = "science",
                    ImageId = "news-1",
                    AuthorName = "Редакция NT Times",
                    Created = now - 14400,
                },
                new()
                {
                    Id = "seed-space-colony",
                    Title = "Колония на дальней планете отметила первую годовщину",
                    Subtitle = "Поселение обеспечивает сектор ресурсами и продовольствием, несмотря на суровый климат.",
                    Body = "Колония на одной из планет дальнего рубежа отпраздновала первую годовщину основания. За это время поселенцы построили жилой модуль, гидропонный комплекс и резервный узел связи.\n\nПредставители снабжения отмечают, что поставки с колонии помогают закрывать дефицит редких материалов на станции.\n\nВ честь праздника администрация колонии объявила неделю открытых экскурсий для сотрудников исследовательских и инженерных отделов.",
                    Section = "space",
                    ImageId = "news-2",
                    AuthorName = "Редакция NT Times",
                    Created = now - 28800,
                },
            },
        };
    }

    public sealed class NTTimesData
    {
        public List<string> Editors { get; set; } = new();
        public List<ApplicationRecord> Applications { get; set; } = new();
        public List<ArticleRecord> Articles { get; set; } = new();
    }

    public sealed class ArticleRecord
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Body { get; set; } = "";
        public string Section { get; set; } = "station";
        public string ImageId { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public long Created { get; set; }
    }

    public sealed class ApplicationRecord
    {
        public string Id { get; set; } = "";
        public string CKey { get; set; } = "";
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";
        public string Department { get; set; } = "";
        public string Experience { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Sample { get; set; } = "";
        public string Status { get; set; } = "pending";
        public long Created { get; set; }
    }
}

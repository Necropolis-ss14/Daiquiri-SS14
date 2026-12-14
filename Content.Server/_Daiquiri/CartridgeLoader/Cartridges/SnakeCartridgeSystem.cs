using System.IO;
using System.Text.Json;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.CartridgeLoader;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared.CartridgeLoader;
using Content.Shared.Database;
using Robust.Server.Player;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class SnakeCartridgeSystem : EntitySystem
{
    private const int MaxNameLength = 24;

    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private IResourceManager _res = default!;

    private static readonly ISawmill Sawmill = Logger.GetSawmill("snakehub");
    private static readonly ResPath SnakeSavePath = new("/snakehub.json");

    private sealed class SnakeSaveDto
    {
        public List<SnakeScoreDto> Scores { get; set; } = new();
        public Dictionary<string, string> Names { get; set; } = new();
    }

    private sealed class SnakeScoreDto
    {
        public string CKey { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Score { get; set; }
    }

    private static readonly List<SnakeScoreEntry> Scores = new()
    {
        new("RaidGo", "RaidGo", 100),
        new("MORPHEUS", "MORPHEUS", 34),
        new("TRINITY", "TRINITY", 28),
        new("NEO", "NEO", 23),
        new("APOC", "APOC", 17),
        new("SMITH", "SMITH", 11),
    };

    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase);

    public override void Initialize()
    {
        base.Initialize();
        LoadScores();
        SubscribeLocalEvent<SnakeCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
    }

    private void OnUiMessage(EntityUid uid, SnakeCartridgeComponent component, CartridgeMessageEvent args)
    {
        if (args is not SnakeUiMessageEvent message)
            return;

        if (!_playerManager.TryGetSessionByEntity(args.Actor, out var session))
            return;

        if (!TryGetEntity(args.LoaderUid, out var loaderUid) || loaderUid is not { } loader)
            return;

        switch (message.Action)
        {
            case SnakeUiAction.Request:
                SendState(loader, session);
                break;
            case SnakeUiAction.Submit:
                Submit(loader, session, args.Actor, message.Score);
                break;
            case SnakeUiAction.SetName:
                SetName(loader, session, message.Name);
                break;
            case SnakeUiAction.Delete:
                Delete(loader, session, args.Actor, message.CKey);
                break;
        }
    }

    private void Submit(EntityUid loader, ICommonSession session, EntityUid actor, int score)
    {
        if (score > 0)
        {
            var name = GetName(session);
            var index = Scores.FindIndex(x => string.Equals(x.CKey, session.Name, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                if (score > Scores[index].Score)
                    Scores[index] = new SnakeScoreEntry(session.Name, name, score);
            }
            else
            {
                Scores.Add(new SnakeScoreEntry(session.Name, name, score));
            }

            Scores.Sort((a, b) => b.Score.CompareTo(a.Score));
            if (Scores.Count > 20)
                Scores.RemoveRange(20, Scores.Count - 20);

            _adminLogger.Add(LogType.Action, LogImpact.Low,
                $"{ToPrettyString(actor)} set SnakeHub score {score} ({session.Name}, name: {name})");
            SaveScores();
        }

        SendState(loader, session);
    }

    private void SetName(EntityUid loader, ICommonSession session, string rawName)
    {
        var name = SanitizeName(rawName, session.Name);
        Names[session.Name] = name;

        var index = Scores.FindIndex(x => string.Equals(x.CKey, session.Name, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
            Scores[index] = new SnakeScoreEntry(session.Name, name, Scores[index].Score);

        SaveScores();
        SendState(loader, session);
    }

    private void Delete(EntityUid loader, ICommonSession session, EntityUid actor, string ckey)
    {
        if (!_adminManager.IsAdmin(session))
            return;

        var index = Scores.FindIndex(x => string.Equals(x.CKey, ckey, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            SendState(loader, session);
            return;
        }

        var removed = Scores[index];
        Scores.RemoveAt(index);
        SaveScores();
        _adminLogger.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(actor)} deleted SnakeHub score {removed.CKey}: {removed.Score}");
        SendState(loader, session);
    }

    private void SendState(EntityUid loader, ICommonSession session)
    {
        _cartridgeLoader.UpdateCartridgeUiState(loader, new SnakeUiState(new List<SnakeScoreEntry>(Scores)), session);
    }

    private static string GetName(ICommonSession session)
    {
        return Names.TryGetValue(session.Name, out var name) ? name : session.Name;
    }

    private static string SanitizeName(string rawName, string fallback)
    {
        var name = rawName.Trim();
        if (name.Length == 0)
            name = fallback;
        if (name.Length > MaxNameLength)
            name = name[..MaxNameLength];
        return name;
    }

    private void LoadScores()
    {
        try
        {
            if (!_res.UserData.Exists(SnakeSavePath))
                return;

            using var stream = _res.UserData.Open(SnakeSavePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new StreamReader(stream);
            var saved = JsonSerializer.Deserialize<SnakeSaveDto>(reader.ReadToEnd());
            if (saved == null)
                return;

            Scores.Clear();
            foreach (var dto in saved.Scores)
                Scores.Add(new SnakeScoreEntry(dto.CKey, dto.Name, dto.Score));
            Scores.Sort((a, b) => b.Score.CompareTo(a.Score));

            Names.Clear();
            foreach (var (ckey, name) in saved.Names)
                Names[ckey] = name;

            Sawmill.Info($"Loaded SnakeHub scores ({Scores.Count}).");
        }
        catch (Exception e)
        {
            Sawmill.Error($"Failed to load SnakeHub scores: {e}");
        }
    }

    private void SaveScores()
    {
        try
        {
            var dto = new SnakeSaveDto();
            foreach (var entry in Scores)
                dto.Scores.Add(new SnakeScoreDto { CKey = entry.CKey, Name = entry.Name, Score = entry.Score });
            foreach (var (ckey, name) in Names)
                dto.Names[ckey] = name;

            using var stream = _res.UserData.Open(SnakeSavePath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream);
            writer.Write(JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e)
        {
            Sawmill.Error($"Failed to save SnakeHub scores: {e}");
        }
    }
}
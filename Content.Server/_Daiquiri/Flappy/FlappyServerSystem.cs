using System;
using System.Collections.Generic;
using System.Linq;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Managers;
using Content.Shared._Daiquiri.Flappy;
using Content.Shared.Database;
using Robust.Server.Player;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Flappy;

public sealed partial class FlappyServerSystem : EntitySystem
{
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;

    private sealed class ScoreEntry
    {
        public string Name = "";
        public int Score;
    }

    private int _nextGameId = 1;
    private int _activeGameId;
    private TimeSpan _endTime;
    private readonly Dictionary<string, ScoreEntry> _entries = new();
    private readonly HashSet<string> _participants = new();

    public bool IsActive => _activeGameId != 0;

    public bool CancelGame(ICommonSession? initiator = null)
    {
        if (_activeGameId == 0)
            return false;

        var gameId = _activeGameId;
        _activeGameId = 0;

        var ev = new FlappyGameEndedEvent { GameId = gameId };
        foreach (var session in _players.Sessions)
        {
            if (session.Channel == null)
                continue;
            RaiseNetworkEvent(ev, session.Channel);
        }

        _entries.Clear();
        _participants.Clear();
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{(initiator == null ? "Server" : initiator.Name)} cancelled Flappy Bird (game {gameId})");
        return true;
    }

    public override void Initialize()
    {
        base.Initialize();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_activeGameId == 0)
            return;

        if (_timing.CurTime >= _endTime)
            EndGame();
    }

    public bool TryStartGame(ICommonSession? initiator, int durationSeconds, out string error)
    {
        error = string.Empty;
        if (_activeGameId != 0)
        {
            error = "flappy-error-already-active";
            return false;
        }
        if (durationSeconds < 5 || durationSeconds > 3600)
        {
            error = "flappy-error-invalid";
            return false;
        }

        _nextGameId = _nextGameId == int.MaxValue ? 1 : _nextGameId + 1;
        _activeGameId = _nextGameId;
        _endTime = _timing.CurTime + TimeSpan.FromSeconds(5 + durationSeconds);
        _entries.Clear();
        _participants.Clear();

        var ev = new FlappyGameStartedEvent
        {
            GameId = _activeGameId,
            DurationSeconds = durationSeconds,
            StartDelaySeconds = 5f,
        };

        foreach (var session in _players.Sessions)
        {
            if (session.Channel == null)
                continue;
            RaiseNetworkEvent(ev, session.Channel);
        }

        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{(initiator == null ? "Server" : initiator.Name)} launched Flappy Bird for {durationSeconds} seconds (game {_activeGameId})");
        return true;
    }

    [SubscribeNetworkEvent]
    private void OnScore(FlappyScoreEvent ev, EntitySessionEventArgs args)
    {
        if (_activeGameId == 0 || ev.GameId != _activeGameId)
            return;

        var session = args.SenderSession;
        if (session == null)
            return;

        var key = session.Name;
        var score = Math.Clamp(ev.Score, 0, 1_000_000);
        if (!_entries.TryGetValue(key, out var entry))
        {
            entry = new ScoreEntry
            {
                Name = ResolvePlayerName(session, key),
            };
            _entries[key] = entry;
        }
        else
        {
            entry.Name = ResolvePlayerName(session, entry.Name);
        }

        if (score > entry.Score)
            entry.Score = score;

        if (ev.Joined || score > 0)
            _participants.Add(key);
    }

    private string ResolvePlayerName(ICommonSession session, string fallback)
    {
        if (session.AttachedEntity is { } uid && Exists(uid) && TryComp(uid, out MetaDataComponent? meta))
            return meta.EntityName;
        return fallback;
    }

    private void EndGame()
    {
        var gameId = _activeGameId;
        _activeGameId = 0;

        var ev = new FlappyGameEndedEvent { GameId = gameId };
        foreach (var session in _players.Sessions)
        {
            if (session.Channel == null)
                continue;
            RaiseNetworkEvent(ev, session.Channel);
        }

        var leaders = _participants
            .Select(key => _entries.TryGetValue(key, out var entry)
                ? entry
                : new ScoreEntry { Name = key })
            .OrderByDescending(e => e.Score)
            .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (leaders.Count == 0)
        {
            _chat.DispatchServerAnnouncement(Loc.GetString("flappy-leaderboard-empty"));
        }
        else
        {
            var lines = new List<string>
            {
                Loc.GetString("flappy-leaderboard-header"),
            };
            for (var i = 0; i < leaders.Count; i++)
            {
                lines.Add(Loc.GetString("flappy-leaderboard-line",
                    ("rank", i + 1),
                    ("name", leaders[i].Name),
                    ("score", leaders[i].Score)));
            }
            _chat.DispatchServerAnnouncement(string.Join("\n", lines));
        }

        _entries.Clear();
        _participants.Clear();
    }
}

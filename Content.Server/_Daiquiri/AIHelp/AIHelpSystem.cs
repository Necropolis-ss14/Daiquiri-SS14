using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Administration.Managers;
using Content.Server.Players.RateLimiting;
using Content.Shared._Daiquiri.AIHelp;
using Content.Shared._Daiquiri.CCVar;
using Content.Shared.Administration;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Content.Shared.GameTicking;
using Content.Shared.Players.RateLimiting;
using JetBrains.Annotations;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Log;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.AIHelp;

/// <summary>
///     Server side of the AI help window. Keeps the conversation history and forwards it to an
///     OpenAI-compatible chat completions API (Groq by default) configured through the aihelp.* CVars.
/// </summary>
[UsedImplicitly]
public sealed partial class AIHelpSystem : SharedAIHelpSystem
{
    private const string RateLimitKey = "AIHelp";

    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private PlayerRateLimitManager _rateLimit = default!;
    [Dependency] private IPrototypeManager _prototype = default!;

    private readonly Dictionary<NetUserId, List<AIHelpChatMessage>> _history = new();
    private ISawmill _sawmill = default!;

    private string? _chemistryNotes;

    private const int AdminLogLimit = 200;
    private const int AdminLogReplyPreview = 4000;

    private readonly List<AIHelpRequestLogEntry> _log = new();

    private readonly Dictionary<int, CancellationTokenSource> _pendingRequests = new();

    private readonly HashSet<NetUserId> _muted = new();

    private int _nextLogId = 1;

    private HttpClient? _http;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private readonly Dictionary<string, (string Token, DateTime Expires)> _accessTokens = new();

    public override void Initialize()
    {
        base.Initialize();

        _sawmill = IoCManager.Resolve<ILogManager>().GetSawmill("AIHELP");

        _rateLimit.Register(RateLimitKey,
            new RateLimitRegistration(DaiquiriCCVars.AIHelpRateLimitPeriod,
                DaiquiriCCVars.AIHelpRateLimitCount,
                PlayerRateLimitedAction));

        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _history.Clear());
        _playerManager.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    private void PlayerRateLimitedAction(ICommonSession session)
        => RaiseNetworkEvent(new AIHelpResponseMessage
        {
            Text = Loc.GetString("ai-help-rate-limited"),
            IsError = true
        }, session.Channel);

    private HttpClient GetHttpClient()
    {
        if (_http != null)
            return _http;

        var handler = new HttpClientHandler();
        if (_config.GetCVar(DaiquiriCCVars.AIHelpAllowInvalidCert))
        {
            handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
            _sawmill.Warning("[AIHelp] aihelp.allow_invalid_cert=true — проверка TLS-сертификатов API отключена.");
        }

        _http = new HttpClient(handler);
        _sawmill.Debug("[AIHelp] Создан HttpClient для запросов к API ИИ.");
        return _http;
    }

    /// <summary>Скрывает секреты в логах — видны только начало и конец строки.</summary>
    private static string Mask(string value)
        => value.Length <= 8 ? "***" : $"{value[..4]}…{value[^4..]} (длина {value.Length})";

    /// <summary>Обрезает длинные строки для логов.</summary>
    private static string Short(string value, int max)
        => value.Length <= max ? value : $"{value[..max]}…(+{value.Length - max} симв.)";

    private static string FormatUsage(AIHelpUsage? usage)
        => usage == null ? string.Empty : $" (токены: {usage.PromptTokens} промпт + {usage.CompletionTokens} ответ = {usage.TotalTokens})";

    private bool IsGigaChat()
        => _config.GetCVar(DaiquiriCCVars.AIHelpAuthType).Equals("gigachat", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     gpt-oss models spend part of max_tokens on hidden reasoning. Low effort keeps enough
    ///     budget for the visible reply, which matters for short robot responses.
    /// </summary>
    private static bool UsesLowReasoningEffort(string model)
        => model.Contains("gpt-oss", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     GigaChat uses OAuth2: the authorization key is exchanged for a short-lived access token
    ///     (30 minutes by default), which is then used as a Bearer token.
    /// </summary>
    private async Task<string?> GetAccessTokenAsync(string authKey, CancellationToken cancel)
    {
        if (_accessTokens.TryGetValue(authKey, out var cached) && DateTime.UtcNow < cached.Expires)
        {
            _sawmill.Debug($"[AIHelp] OAuth: берём кэшированный токен ({Mask(cached.Token)}, действует до {cached.Expires:HH:mm:ss} UTC).");
            return cached.Token;
        }

        await _tokenLock.WaitAsync(cancel);
        try
        {
            if (_accessTokens.TryGetValue(authKey, out cached) && DateTime.UtcNow < cached.Expires)
                return cached.Token;

            var url = _config.GetCVar(DaiquiriCCVars.AIHelpOAuthUrl);
            var scope = _config.GetCVar(DaiquiriCCVars.AIHelpOAuthScope);
            if (string.IsNullOrWhiteSpace(url))
            {
                _sawmill.Error("[AIHelp] OAuth: не задан aihelp.oauth_url (он пуст по умолчанию, задай его в server_config.toml).");
                return null;
            }

            var rquid = Guid.NewGuid().ToString();

            _sawmill.Info($"[AIHelp] OAuth: POST {url} (scope={scope}, RqUID={rquid}, Authorization=Basic {Mask(authKey)}).");

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authKey);
            request.Headers.Add("RqUID", rquid);
            request.Headers.Accept.ParseAdd("application/json");
            request.Headers.UserAgent.ParseAdd("LightLine-AIHelp/1.0");
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "scope", scope }
            });

            var watch = Stopwatch.StartNew();
            using var response = await GetHttpClient().SendAsync(request, cancel);
            var body = await response.Content.ReadAsStringAsync(cancel);
            watch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                _sawmill.Error($"[AIHelp] OAuth: HTTP {(int) response.StatusCode} {response.ReasonPhrase} за {watch.ElapsedMilliseconds} мс, тело: {Short(body, 2000)}");
                return null;
            }

            var parsed = JsonSerializer.Deserialize<GigaChatAuthResponse>(body);
            if (parsed == null || string.IsNullOrWhiteSpace(parsed.AccessToken))
            {
                _sawmill.Error($"[AIHelp] OAuth: неожиданный ответ за {watch.ElapsedMilliseconds} мс: {Short(body, 2000)}");
                return null;
            }

            var expires = parsed.ExpiresAt > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(parsed.ExpiresAt).UtcDateTime - TimeSpan.FromSeconds(60)
                : DateTime.UtcNow.AddMinutes(25);
            _accessTokens[authKey] = (parsed.AccessToken, expires);

            _sawmill.Info($"[AIHelp] OAuth: токен получен за {watch.ElapsedMilliseconds} мс ({Mask(parsed.AccessToken)}), запросы работают до {expires:HH:mm:ss} UTC.");
            return parsed.AccessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    protected override void OnAIHelpRequest(AIHelpRequestMessage message, EntitySessionEventArgs eventArgs)
    {
        var session = eventArgs.SenderSession;

        var text = message.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return;

        _sawmill.Info($"[AIHelp] {session.Name} ({session.UserId}): запрос «{Short(text, 300)}»");

        if (!_config.GetCVar(DaiquiriCCVars.AIHelpEnabled))
        {
            _sawmill.Info($"[AIHelp] {session.Name}: aihelp.enabled=false — запрос отклонён.");
            SendError(session, "ai-help-disabled");
            return;
        }

        if (BuildEndpoints().Count == 0)
        {
            SendError(session, "ai-help-not-configured");
            _sawmill.Warning($"[AIHelp] {session.Name}: не заданы основной или резервный API (aihelp.api_key/api_url/model) — настрой сервер (server_config.toml).");
            return;
        }

        var isAdmin = _adminManager.GetAdminData(session)?.HasFlag(AdminFlags.Adminhelp) ?? false;
        if (!isAdmin && _rateLimit.CountAction(session, RateLimitKey) != RateLimitStatus.Allowed)
        {
            _sawmill.Info($"[AIHelp] {session.Name}: сработал лимит запросов (aihelp.rate_limit_*) — запрос отклонён.");
            return;
        }

        var maxLength = _config.GetCVar(DaiquiriCCVars.AIHelpMaxMessageLength);
        if (maxLength > 0 && text.Length > maxLength)
        {
            _sawmill.Debug($"[AIHelp] {session.Name}: сообщение обрезано с {text.Length} до {maxLength} симв.");
            text = text[..maxLength];
        }

        if (_muted.Contains(session.UserId))
        {
            var blocked = AddLogEntry(session, text, AIHelpRequestStatus.Blocked);
            blocked.Reply = Loc.GetString("ai-help-admin-muted");
            SendError(session, "ai-help-admin-muted");
            BroadcastAdminLog();
            _sawmill.Info($"[AIHelp] {session.Name}: доступ к ИИ закрыт администратором — запрос отклонён.");
            return;
        }

        var entry = AddLogEntry(session, text, AIHelpRequestStatus.Pending);
        BroadcastAdminLog();

        _ = RespondAsync(session, text, entry);
    }

    protected override void OnAIHelpReset(AIHelpResetMessage message, EntitySessionEventArgs eventArgs)
        => _history.Remove(eventArgs.SenderSession.UserId);

    private void SendError(ICommonSession session, string locKey)
        => RaiseNetworkEvent(new AIHelpResponseMessage
        {
            Text = Loc.GetString(locKey),
            IsError = true
        }, session.Channel);

    protected override void OnAIHelpAdminLogRequest(AIHelpAdminLogRequestMessage message, EntitySessionEventArgs eventArgs)
    {
        var session = eventArgs.SenderSession;
        if (!CanOversee(session))
        {
            _sawmill.Warning($"[AIHelp] {session.Name}: запрос журнала ИИ без флага Adminhelp — отклонено.");
            return;
        }

        RaiseNetworkEvent(BuildAdminLogMessage(), session.Channel);
    }

    protected override void OnAIHelpAdminCancelRequest(AIHelpAdminCancelRequestMessage message, EntitySessionEventArgs eventArgs)
    {
        var session = eventArgs.SenderSession;
        if (!CanOversee(session))
            return;

        if (!_pendingRequests.TryGetValue(message.EntryId, out var cts))
            return;

        var entry = _log.FirstOrDefault(e => e.Id == message.EntryId);
        if (entry != null)
            entry.Status = AIHelpRequestStatus.Cancelled;

        cts.Cancel();
        _sawmill.Info($"[AIHelp] {session.Name}: прервал запрос #{message.EntryId}.");
        BroadcastAdminLog();
    }

    protected override void OnAIHelpAdminResetRequest(AIHelpAdminResetRequestMessage message, EntitySessionEventArgs eventArgs)
    {
        var session = eventArgs.SenderSession;
        if (!CanOversee(session))
            return;

        _history.Remove(message.UserId);
        _sawmill.Info($"[AIHelp] {session.Name}: сбросил контекст ИИ игрока {message.UserId}.");
    }

    protected override void OnAIHelpAdminMuteRequest(AIHelpAdminMuteRequestMessage message, EntitySessionEventArgs eventArgs)
    {
        var session = eventArgs.SenderSession;
        if (!CanOversee(session))
            return;

        if (message.Muted)
            _muted.Add(message.UserId);
        else
            _muted.Remove(message.UserId);

        foreach (var entry in _log.Where(e => e.UserId == message.UserId))
            entry.Muted = message.Muted;

        _sawmill.Info($"[AIHelp] {session.Name}: {(message.Muted ? "закрыл" : "открыл")} доступ к ИИ игроку {message.UserId}.");
        BroadcastAdminLog();
    }

    private bool CanOversee(ICommonSession session)
        => _adminManager.GetAdminData(session)?.HasFlag(AdminFlags.Adminhelp) ?? false;

    private AIHelpRequestLogEntry AddLogEntry(ICommonSession session, string text, AIHelpRequestStatus status)
    {
        var entry = new AIHelpRequestLogEntry
        {
            Id = _nextLogId++,
            UserId = session.UserId,
            PlayerName = session.Name,
            Time = DateTime.Now.ToString("HH:mm:ss"),
            Text = text,
            Status = status,
            Muted = _muted.Contains(session.UserId),
        };

        _log.Add(entry);
        if (_log.Count > AdminLogLimit)
            _log.RemoveAt(0);

        return entry;
    }

    private AIHelpAdminLogMessage BuildAdminLogMessage()
        => new()
        {
            Entries = new List<AIHelpRequestLogEntry>(_log),
            Muted = _muted.ToList(),
        };

    private void BroadcastAdminLog()
    {
        var payload = BuildAdminLogMessage();
        foreach (var session in _playerManager.Sessions)
        {
            if (!CanOversee(session))
                continue;

            RaiseNetworkEvent(payload, session.Channel);
        }
    }

    private sealed record AIHelpEndpoint(string Label, string Url, string Model, string ApiKey);

    private List<AIHelpEndpoint> BuildEndpoints()
    {
        var primaryUrl = _config.GetCVar(DaiquiriCCVars.AIHelpApiUrl).Trim();
        var primaryModel = _config.GetCVar(DaiquiriCCVars.AIHelpModel).Trim();
        var primaryKey = _config.GetCVar(DaiquiriCCVars.AIHelpApiKey).Trim();

        var endpoints = new List<AIHelpEndpoint>();
        if (primaryKey.Length > 0 && primaryUrl.Length > 0 && primaryModel.Length > 0)
            endpoints.Add(new AIHelpEndpoint("основной", primaryUrl, primaryModel, primaryKey));

        var reserveKey = _config.GetCVar(DaiquiriCCVars.AIHelpReserveApiKey).Trim();
        if (reserveKey.Length > 0)
        {
            var reserveUrl = _config.GetCVar(DaiquiriCCVars.AIHelpReserveApiUrl).Trim();
            var reserveModel = _config.GetCVar(DaiquiriCCVars.AIHelpReserveModel).Trim();
            if (reserveUrl.Length == 0)
                reserveUrl = primaryUrl;
            if (reserveModel.Length == 0)
                reserveModel = primaryModel;

            if (reserveUrl.Length > 0 && reserveModel.Length > 0)
                endpoints.Add(new AIHelpEndpoint("резервный", reserveUrl, reserveModel, reserveKey));
            else
                _sawmill.Warning("[AIHelp] резервный API-ключ задан, но reserve_api_url/reserve_model не настроены — резерв пропущен.");
        }

        return endpoints;
    }

    public async Task<AIHelpCompletion> CompleteAsync(
        IReadOnlyList<AIHelpChatMessage> history,
        string systemPrompt,
        string tag,
        CancellationToken cancel,
        int? maxTokens = null,
        float? temperature = null)
    {
        var endpoints = BuildEndpoints();
        if (endpoints.Count == 0)
        {
            _sawmill.Warning($"[AIHelp] {tag}: не заданы aihelp.api_key/api_url/model — запрос невозможен.");
            return AIHelpCompletion.Fail(AIHelpCompletionStatus.NotConfigured);
        }

        var usedMaxTokens = maxTokens ?? _config.GetCVar(DaiquiriCCVars.AIHelpMaxTokens);
        var usedTemperature = temperature ?? _config.GetCVar(DaiquiriCCVars.AIHelpTemperature);

        var messages = new List<AIHelpChatMessage>();
        if (!string.IsNullOrWhiteSpace(systemPrompt))
            messages.Add(new AIHelpChatMessage { Role = "system", Content = systemPrompt });
        messages.AddRange(history);

        if (!string.IsNullOrWhiteSpace(systemPrompt))
            _sawmill.Debug($"[AIHelp] {tag}: system ({systemPrompt.Length} симв.): {Short(systemPrompt, 300)}");
        foreach (var m in messages)
            _sawmill.Debug($"[AIHelp] {tag}: → {m.Role}: {Short(m.Content, 400)}");

        var watch = Stopwatch.StartNew();
        var lastStatus = AIHelpCompletionStatus.ApiError;

        for (var endpointIndex = 0; endpointIndex < endpoints.Count; endpointIndex++)
        {
            var endpoint = endpoints[endpointIndex];

            if (cancel.IsCancellationRequested)
            {
                lastStatus = AIHelpCompletionStatus.Timeout;
                break;
            }

            var reasoningEffort = UsesLowReasoningEffort(endpoint.Model) ? "low" : null;
            _sawmill.Info($"[AIHelp] {tag} [{endpoint.Label}]: POST {endpoint.Url} (model={endpoint.Model}, auth={(IsGigaChat() ? "gigachat" : "bearer")}, сообщений {messages.Count}, история {history.Count}, max_tokens={usedMaxTokens}, temperature={usedTemperature}{(reasoningEffort != null ? $", reasoning_effort={reasoningEffort}" : string.Empty)}).");

            try
            {
                var bearer = endpoint.ApiKey;
                if (IsGigaChat())
                {
                    var token = await GetAccessTokenAsync(endpoint.ApiKey, cancel);
                    if (string.IsNullOrWhiteSpace(token))
                    {
                        _sawmill.Error($"[AIHelp] {tag} [{endpoint.Label}]: не удалось получить токен GigaChat.");
                        lastStatus = AIHelpCompletionStatus.AuthError;
                        continue;
                    }

                    bearer = token;
                }

                var requestMaxTokens = usedMaxTokens;
                const int maxRetryMaxTokens = 2048;
                for (var attempt = 0; attempt < 2; attempt++)
                {
                    var payload = new AIHelpApiRequest
                    {
                        Model = endpoint.Model,
                        Messages = messages,
                        MaxTokens = requestMaxTokens,
                        Temperature = usedTemperature,
                        ReasoningEffort = reasoningEffort
                    };

                    using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.Url)
                    {
                        Content = JsonContent.Create(payload)
                    };
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
                    request.Headers.UserAgent.ParseAdd("LightLine-AIHelp/1.0");
                    request.Headers.Accept.ParseAdd("application/json");

                    var httpWatch = Stopwatch.StartNew();
                    using var response = await GetHttpClient().SendAsync(request, cancel);
                    var body = await response.Content.ReadAsStringAsync(cancel);
                    httpWatch.Stop();

                    _sawmill.Info($"[AIHelp] {tag} [{endpoint.Label}]: HTTP {(int) response.StatusCode} {response.ReasonPhrase} за {httpWatch.ElapsedMilliseconds} мс, получено {body.Length} байт (max_tokens={requestMaxTokens}).");
                    _sawmill.Debug($"[AIHelp] {tag} [{endpoint.Label}]: тело ответа: {Short(body, 4000)}");

                    if (!response.IsSuccessStatusCode)
                    {
                        _sawmill.Error($"[AIHelp] {tag} [{endpoint.Label}]: API вернул {(int) response.StatusCode} {response.ReasonPhrase}: {Short(body, 2000)}");
                        lastStatus = AIHelpCompletionStatus.ApiError;
                        break;
                    }

                    var parsed = JsonSerializer.Deserialize<AIHelpApiResponse>(body);
                    var choice = parsed?.Choices is { Count: > 0 } choices ? choices[0] : null;
                    var reply = choice?.Message?.Content?.Trim() ?? string.Empty;
                    var finishReason = choice?.FinishReason;

                    if (string.IsNullOrWhiteSpace(reply))
                    {
                        if (string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase) &&
                            attempt == 0 &&
                            requestMaxTokens < maxRetryMaxTokens)
                        {
                            var retryMaxTokens = Math.Min(Math.Max(requestMaxTokens * 3, requestMaxTokens + 512), maxRetryMaxTokens);
                            _sawmill.Warning($"[AIHelp] {tag} [{endpoint.Label}]: пустой ответ при finish_reason=length (max_tokens={requestMaxTokens}) — повтор с max_tokens={retryMaxTokens}.");
                            requestMaxTokens = retryMaxTokens;
                            continue;
                        }

                        _sawmill.Warning($"[AIHelp] {tag} [{endpoint.Label}]: API вернул пустой ответ (finish_reason={finishReason ?? "null"}), тело: {Short(body, 2000)}");
                        lastStatus = AIHelpCompletionStatus.Empty;
                        break;
                    }

                    var usedModel = parsed?.Model ?? endpoint.Model;
                    _sawmill.Info($"[AIHelp] {tag} [{endpoint.Label}]: ответ модели {usedModel}{FormatUsage(parsed?.Usage)}, {reply.Length} симв.: {Short(reply, 500)}");
                    return new AIHelpCompletion(AIHelpCompletionStatus.Ok, reply, parsed?.Usage?.TotalTokens ?? 0, usedModel);
                }
            }
            catch (OperationCanceledException)
            {
                _sawmill.Warning($"[AIHelp] {tag} [{endpoint.Label}]: запрос отменён или истёк таймаут через {watch.ElapsedMilliseconds} мс.");
                lastStatus = AIHelpCompletionStatus.Timeout;
                if (cancel.IsCancellationRequested)
                    break;
            }
            catch (Exception e)
            {
                _sawmill.Error($"[AIHelp] {tag} [{endpoint.Label}]: ошибка через {watch.ElapsedMilliseconds} мс: {e}");
                lastStatus = AIHelpCompletionStatus.ApiError;
            }

            if (endpointIndex + 1 < endpoints.Count)
                _sawmill.Warning($"[AIHelp] {tag}: запрос через {endpoint.Label} API не удался ({lastStatus}) — пробую резервный API.");
        }

        _sawmill.Warning($"[AIHelp] {tag}: все API-эндпоинты недоступны ({lastStatus}).");
        return AIHelpCompletion.Fail(lastStatus);
    }

    private string LocalizeFailure(AIHelpCompletionStatus status)
        => status switch
        {
            AIHelpCompletionStatus.NotConfigured => Loc.GetString("ai-help-not-configured"),
            AIHelpCompletionStatus.AuthError => Loc.GetString("ai-help-auth-error"),
            AIHelpCompletionStatus.Timeout => Loc.GetString("ai-help-timeout"),
            AIHelpCompletionStatus.Empty => Loc.GetString("ai-help-empty-response"),
            _ => Loc.GetString("ai-help-error")
        };

    private async Task RespondAsync(ICommonSession session, string userText, AIHelpRequestLogEntry entry)
    {
        var channel = session.Channel;

        var timeout = _config.GetCVar(DaiquiriCCVars.AIHelpTimeoutSeconds);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(1, timeout)));
        _pendingRequests[entry.Id] = cts;

        var history = GetHistory(session.UserId);
        history.Add(new AIHelpChatMessage { Role = "user", Content = userText });
        TrimHistory(history);

        // Let the client show the typing indicator while we wait for the API.
        RaiseNetworkEvent(new AIHelpResponseMessage
        {
            Text = string.Empty,
            Typing = true
        }, channel);

        var systemPrompt = _config.GetCVar(DaiquiriCCVars.AIHelpSystemPrompt);

        if (_config.GetCVar(DaiquiriCCVars.AIHelpKnowChemistry) &&
            GetChemistryNotes() is { Length: > 0 } chemistry)
            systemPrompt = $"{systemPrompt}\n{chemistry}";

        var watch = Stopwatch.StartNew();
        var result = await CompleteAsync(history, systemPrompt, session.Name, cts.Token);
        watch.Stop();

        var isError = !result.Success;
        var reply = result.Text;

        if (isError)
        {
            if (entry.Status == AIHelpRequestStatus.Cancelled)
            {
                reply = Loc.GetString("ai-help-admin-cancelled");
                _sawmill.Info($"[AIHelp] {session.Name}: запрос #{entry.Id} прерван администратором через {watch.ElapsedMilliseconds} мс.");
            }
            else
            {
                reply = LocalizeFailure(result.Status);
            }

            if (history.Count > 0 && history[^1].Role == "user")
            {
                history.RemoveAt(history.Count - 1);
                _sawmill.Debug($"[AIHelp] {session.Name}: неудачная реплика убрана из истории (осталось {history.Count}).");
            }
        }
        else
        {
            entry.Tokens = result.Tokens;
            history.Add(new AIHelpChatMessage { Role = "assistant", Content = reply });
            TrimHistory(history);
        }

        _sawmill.Info($"[AIHelp] {session.Name}: готово за {watch.ElapsedMilliseconds} мс — {(isError ? $"ОШИБКА: {Short(reply, 200)}" : $"ответ {reply.Length} симв.")}");

        _pendingRequests.Remove(entry.Id);
        if (entry.Status != AIHelpRequestStatus.Cancelled)
            entry.Status = isError ? AIHelpRequestStatus.Failed : AIHelpRequestStatus.Answered;
        entry.Reply = reply.Length > AdminLogReplyPreview ? reply[..AdminLogReplyPreview] : reply;
        BroadcastAdminLog();

        RaiseNetworkEvent(new AIHelpResponseMessage
        {
            Text = reply,
            IsError = isError
        }, channel);
    }

    private string GetChemistryNotes()
    {
        if (_chemistryNotes != null)
            return _chemistryNotes;

        var recipes = new List<string>();

        foreach (var reaction in _prototype.EnumeratePrototypes<ReactionPrototype>()
                     .OrderBy(r => r.ID, StringComparer.Ordinal))
        {
            if (reaction.Products.Count == 0 || reaction.Reactants.Count == 0)
                continue;

            var products = string.Join(" + ",
                reaction.Products.OrderBy(p => p.Key.Id, StringComparer.Ordinal)
                    .Select(p => FormatReagent(p.Key, p.Value)));

            var reactants = string.Join(" + ",
                reaction.Reactants.OrderBy(r => r.Key.Id, StringComparer.Ordinal)
                    .Select(r => FormatReagent(r.Key, r.Value.Amount)
                                 + (r.Value.Catalyst ? "(кат.)" : string.Empty)));

            var line = $"{products} = {reactants}";
            var notes = new List<string>();

            if (reaction.MinimumTemperature > 0f)
                notes.Add($"t≥{reaction.MinimumTemperature:0.#}");

            if (!float.IsPositiveInfinity(reaction.MaximumTemperature))
                notes.Add($"t≤{reaction.MaximumTemperature:0.#}");

            if (reaction.MixingCategories is { Count: > 0 })
                notes.Add(string.Join("/", reaction.MixingCategories.Select(c => c.Id)));

            if (reaction.Source)
                notes.Add("разложение");

            if (notes.Count > 0)
                line += $" [{string.Join(", ", notes)}]";

            recipes.Add(line);
        }

        _chemistryNotes = recipes.Count == 0
            ? string.Empty
            : "Справочник химии станции — все реакции (в скобках количество, t — температура в K): "
              + string.Join("; ", recipes) + ".";

        if (_chemistryNotes.Length > 0)
            _sawmill.Debug($"[AIHelp] Справочник химии: {recipes.Count} реакций, {_chemistryNotes.Length} символов.");

        return _chemistryNotes;
    }

    private string FormatReagent(ProtoId<ReagentPrototype> id, FixedPoint2 amount)
    {
        var name = _prototype.TryIndex(id, out var reagent) ? reagent.LocalizedName : id.Id;
        return amount == 1 ? name : $"{name}({amount})";
    }

    private List<AIHelpChatMessage> GetHistory(NetUserId userId)
    {
        if (!_history.TryGetValue(userId, out var history))
            _history[userId] = history = new List<AIHelpChatMessage>();

        return history;
    }

    private void TrimHistory(List<AIHelpChatMessage> history)
    {
        var exchanges = Math.Max(0, _config.GetCVar(DaiquiriCCVars.AIHelpHistoryLength));
        var max = exchanges * 2;
        if (max <= 0)
        {
            history.Clear();
            return;
        }

        if (history.Count > max)
            history.RemoveRange(0, history.Count - max);
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs e)
    {
        if (e.NewStatus == SessionStatus.Disconnected)
            _history.Remove(e.Session.UserId);
    }

    private sealed class AIHelpApiRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("messages")]
        public List<AIHelpChatMessage> Messages { get; set; } = new();

        [JsonPropertyName("max_tokens")]
        public int MaxTokens { get; set; }

        [JsonPropertyName("temperature")]
        public float Temperature { get; set; }

        [JsonPropertyName("reasoning_effort")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ReasoningEffort { get; set; }

        [JsonPropertyName("stream")]
        public bool Stream { get; set; }
    }

    private sealed class GigaChatAuthResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("expires_at")]
        public long ExpiresAt { get; set; }
    }

    private sealed class AIHelpApiResponse
    {
        [JsonPropertyName("choices")]
        public List<AIHelpChoice>? Choices { get; set; }

        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("usage")]
        public AIHelpUsage? Usage { get; set; }
    }

    private sealed class AIHelpUsage
    {
        [JsonPropertyName("prompt_tokens")]
        public int PromptTokens { get; set; }

        [JsonPropertyName("completion_tokens")]
        public int CompletionTokens { get; set; }

        [JsonPropertyName("total_tokens")]
        public int TotalTokens { get; set; }
    }

    private sealed class AIHelpChoice
    {
        [JsonPropertyName("message")]
        public AIHelpChatMessage? Message { get; set; }

        [JsonPropertyName("finish_reason")]
        public string? FinishReason { get; set; }
    }
}

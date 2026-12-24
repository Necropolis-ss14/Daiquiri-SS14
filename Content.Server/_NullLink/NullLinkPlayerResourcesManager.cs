using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Content.Server._NullLink.Core;
using Content.Server.Discord;
using Content.Shared._NullLink;
using Content.Shared.NullLink.CCVar;
using Content.Shared._Starlight;
using Content.Shared._Starlight.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._NullLink;

public sealed partial class NullLinkPlayerResourcesManager : SharedNullLinkPlayerResourcesManager
{
    [Dependency] private ISharedPlayersRoleManager _sharedPlayers = default!;
    [Dependency] private IActorRouter _actors = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IServerNetManager _netMgr = default!;
    [Dependency] private IEntityManager _entityManager = default!;

    private static readonly HttpClient _http = new();
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private bool _resourcesEnabled = false;
    private string _creditsWebhookUrl = string.Empty;

    public override void Initialize()
    {
        base.Initialize();

        _cfg.OnValueChanged(NullLinkCCVars.ResourcesEnabled, UpdateResources, true);
        _cfg.OnValueChanged(StarlightCCVars.DiscordCreditsWebhook, OnCreditsWebhookChanged, true);
    }

    private void OnCreditsWebhookChanged(string url)
    {
        _creditsWebhookUrl = url;
        _sawmill.Info($"Credits webhook URL {(string.IsNullOrWhiteSpace(url) ? "cleared" : "set")}");
    }

    private void UpdateResources(bool obj)
        => _resourcesEnabled = obj;

    public override bool TryUpdateResource(ICommonSession session, string id, double value, bool skipNullLink = false, string source = "")
    {

        if (_sharedPlayers.GetPlayerData(session) is not { } data
            || value == 0) // If we don't have any difference - we don't need to call null link.
            return false;

        double oldValue = 0;
        if (data.Resources.TryGetValue(id, out var current))
        {
            data.Resources[id] = current + value;
            oldValue = current + value;
        }
        else
            data.Resources[id] = value;

        SendResourcesToClient(session, data.Resources);
        SendCreditsWebhook(session, id, value, data.Resources[id], source);

        if (!_resourcesEnabled
            || skipNullLink
            || !_actors.Enabled
            || !_actors.TryGetServerGrain(out var serverGrain))
            return true;

        serverGrain.UpdateResource(session.UserId, "credits", value);
        _sawmill.Debug($"Updated balance OLD: {oldValue} NEW: {data.Resources[id]} DIFF: {value}");

        return true;
    }

    public override bool TrySetResource(ICommonSession session, string id, double value, bool skipNullLink = false)
    {
        if (_sharedPlayers.GetPlayerData(session) is not { } data)
            return false;

        var oldValue = data.Resources[id];

        var diff = value - oldValue;

        if (diff == 0) // If we don't have any difference - we don't need to call null link.
            return false;

        data.Resources[id] = value;

        SendResourcesToClient(session, data.Resources);

        if (!_resourcesEnabled
            || skipNullLink
            || !_actors.Enabled
            || !_actors.TryGetServerGrain(out var serverGrain) )
            return true;

        serverGrain.UpdateResource(session.UserId, "credits", diff);
        _sawmill.Debug($"Updated balance OLD: {oldValue} NEW: {data.Resources[id]} DIFF: {diff}");

        return true;
    }

    private void SendResourcesToClient(ICommonSession session, Dictionary<string, double> resources)
    {
        _netMgr.ServerSendMessage(new MsgUpdatePlayerResources
        {
            Resources = new Dictionary<string, double>(resources),
        }, session.Channel);
    }

    private async void SendCreditsWebhook(ICommonSession session, string id, double delta, double balance, string source)
    {
        _sawmill.Info($"Credits change: player={session.Name} id={id} delta={delta} balance={balance} source='{source}' urlSet={!string.IsNullOrWhiteSpace(_creditsWebhookUrl)}");

        if (id != "credits" || string.IsNullOrWhiteSpace(_creditsWebhookUrl))
            return;

        try
        {            var isSalary = source == "Зарплата";
            var color = isSalary ? 0xF1C40F : delta >= 0 ? 0x2ECC71 : 0xE74C3C;

            var character = string.Empty;
            if (session.AttachedEntity is { } attached
                && _entityManager.TryGetComponent<MetaDataComponent>(attached, out var meta)
                && !string.IsNullOrWhiteSpace(meta.EntityName))
                character = meta.EntityName;

            var title = isSalary
                ? "💰 Зарплата"
                : delta >= 0
                    ? "💰 Пополнение баланса"
                    : "💸 Списание баланса";

            var payload = new WebhookPayload
            {
                Username = "Экономика",
                Embeds = new List<WebhookEmbed>
                {
                    new()
                    {
                        Title = title,
                        Description = string.IsNullOrEmpty(character)
                            ? $"**{session.Name}**"
                            : $"**{session.Name}** ({character})",
                        Color = color,
                        Timestamp = DateTimeOffset.UtcNow,
                        Fields = new List<WebhookEmbedField>
                        {
                            new() { Name = "Операция", Value = string.IsNullOrWhiteSpace(source) ? "—" : source, Inline = true },
                            new() { Name = "Изменение", Value = $"{(delta >= 0 ? "+" : "")}{delta:0.##} cr.", Inline = true },
                            new() { Name = "Текущий баланс", Value = $"{balance:0.##} cr.", Inline = true },
                        },
                    },
                },
            };

            var response = await _http.PostAsJsonAsync(_creditsWebhookUrl, payload, _jsonOptions);
            if (!response.IsSuccessStatusCode)
                _sawmill.Error($"Credits webhook failed: {response.StatusCode}");
            else
                _sawmill.Info("Credits webhook sent");
        }
        catch (Exception e)
        {
            _sawmill.Error($"Failed to send credits webhook: {e}");
        }
    }
}

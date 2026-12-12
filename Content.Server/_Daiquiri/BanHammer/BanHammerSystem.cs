using Content.Server.Administration.Managers;
using Content.Server.Chat.Managers;
using Content.Server.Database;
using Content.Shared._Daiquiri.BanHammer;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Content.Shared.Weapons.Melee.Events;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.BanHammer;

public sealed partial class BanHammerSystem : EntitySystem
{
    [Dependency] private IBanManager _bans = default!;
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private ILocalizationManager _localization = default!;

    private bool _permitNextSpawn;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BanHammerComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<BanHammerComponent, MeleeHitEvent>(OnMeleeHit);
    }

    public EntityUid SpawnBanHammer(string prototype, EntityCoordinates coordinates)
    {
        _permitNextSpawn = true;
        try
        {
            return SpawnAttachedTo(prototype, coordinates);
        }
        finally
        {
            _permitNextSpawn = false;
        }
    }

    private void OnStartup(Entity<BanHammerComponent> ent, ref ComponentStartup args)
    {
        if (_permitNextSpawn)
            return;

        QueueDel(ent);
        _chat.SendAdminAlert("Банхаммер нельзя получить через spawn — используйте команду banhummer <1|2|3>.");
    }

    private void OnMeleeHit(Entity<BanHammerComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit)
            return;

        foreach (var hit in args.HitEntities)
        {
            if (!_playerManager.TryGetSessionByEntity(hit, out var session))
                continue;

            Ban(session, args.User, ent.Comp);
        }
    }

    private void Ban(ICommonSession victim, EntityUid attacker, BanHammerComponent hammer)
    {
        var duration = hammer.BanDuration;
        NetUserId? attackerId = _playerManager.TryGetSessionByEntity(attacker, out var attackerSession)
            ? attackerSession.UserId
            : null;

        var reason = duration > TimeSpan.Zero
            ? $"Банхаммер ({FormatDuration(duration)})"
            : "Банхаммер (навсегда)";

        var severity = NoteSeverity.High;
        if (Enum.TryParse(_cfg.GetCVar(CCVars.ServerBanDefaultSeverity), out NoteSeverity parsed))
            severity = parsed;

        if (duration > TimeSpan.Zero && duration < TimeSpan.FromMinutes(1))
        {
            CreateShortBan(victim, attackerId, duration, severity, reason);
            return;
        }

        uint? minutes = 0;
        if (duration > TimeSpan.Zero)
            minutes = (uint) Math.Max(1, Math.Ceiling(duration.TotalMinutes));

        _ = _bans.CreateServerBan(
            victim.UserId,
            victim.Name,
            attackerId,
            null,
            null,
            minutes,
            severity,
            reason);
    }

    private async void CreateShortBan(ICommonSession victim, NetUserId? attackerId, TimeSpan duration, NoteSeverity severity, string reason)
    {
        var ban = new ServerBanDef(
            null,
            victim.UserId,
            null,
            null,
            DateTimeOffset.Now,
            DateTimeOffset.Now + duration,
            null,
            TimeSpan.Zero,
            reason,
            severity,
            attackerId,
            null);

        await _db.AddServerBanAsync(ban);

        _chat.SendAdminAlert(
            $"{victim.Name} ({victim.UserId}) забанен банхаммером на {FormatDuration(duration)}. Причина: {reason}");

        victim.Channel.Disconnect(ban.FormatBanMessage(_cfg, _localization));
    }

    private static string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalSeconds < 60)
            return $"{(int) duration.TotalSeconds} сек.";

        if (duration.TotalHours < 1)
            return $"{(int) duration.TotalMinutes} мин.";

        return $"{(int) duration.TotalHours} ч.";
    }
}
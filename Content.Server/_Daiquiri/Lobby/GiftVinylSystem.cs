using System;
using Content.Server._Starlight.Achievement;
using Content.Server.Holiday.Christmas;
using Content.Shared._Daiquiri.Lobby;
using Content.Shared.Mind;
using Robust.Server.Player;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.Lobby;

public sealed partial class GiftVinylSystem : EntitySystem
{
    public const string AchievementId = "new_year_gift";

    [Dependency] private AchievementSystem _achievements = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private SharedMindSystem _mind = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GiftUnwrappedEvent>(OnGiftUnwrapped);
    }

    private void OnGiftUnwrapped(GiftUnwrappedEvent args)
    {
        var isPresent = HasComp<RandomGiftComponent>(args.Used);
        if (!isPresent &&
            TryComp<MetaDataComponent>(args.Used, out var meta) &&
            meta.EntityPrototype is { } proto)
            isPresent = proto.ID.StartsWith("Present", StringComparison.Ordinal);

        if (!isPresent)
            return;

        var session = GetSession(args.User);
        if (session == null)
        {
            Log.Warning($"Could not find a session for {ToPrettyString(args.User)} after unwrapping {ToPrettyString(args.Used)}");
            return;
        }

        _achievements.QueueUnlockAchievement(session, AchievementId);
        Log.Info($"Queued achievement {AchievementId} for {session.Name} for unwrapping {ToPrettyString(args.Used)}");
    }

    private ICommonSession? GetSession(EntityUid user)
    {
        if (_players.TryGetSessionByEntity(user, out var session))
            return session;

        if (_mind.TryGetMind(user, out _, out var mind) &&
            mind.UserId is { } userId &&
            _players.TryGetSessionById(userId, out var fromMind))
            return fromMind;

        return null;
    }
}

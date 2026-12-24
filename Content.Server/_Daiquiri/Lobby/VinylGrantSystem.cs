using System.Collections.Generic;
using Content.Shared.CartridgeLoader;
using Content.Shared._Daiquiri.Lobby;
using Robust.Server.Player;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.Lobby;

/// <summary>
/// Daiquiri
/// Рассылает игрокам список выданных им пластинок.
/// </summary>
public sealed partial class VinylGrantSystem : EntitySystem
{
    public const string NyanVinylId = "Nyan";
    public const string GoogolplexPrototypeId = "GoogolplexCartridge";

    [Dependency] private IVinylGrants _grants = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IServerNetManager _netMgr = default!;
    [Dependency] private SharedContainerSystem _container = default!;

    public override void Initialize()
    {
        base.Initialize();

        _netMgr.RegisterNetMessage<MsgVinylGrants>();
        _players.PlayerStatusChanged += OnPlayerStatusChanged;
        SubscribeLocalEvent<CartridgeComponent, CartridgeActivatedEvent>(OnCartridgeActivated);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _players.PlayerStatusChanged -= OnPlayerStatusChanged;
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs e)
    {
        if (e.NewStatus == SessionStatus.Connected)
            SendGrants(e.Session);
    }

    private void OnCartridgeActivated(EntityUid uid, CartridgeComponent component, CartridgeActivatedEvent args)
    {
        if (Prototype(uid)?.ID != GoogolplexPrototypeId)
            return;

        var session = GetSession(args.Loader);
        if (session == null || _grants.HasGrant(session.UserId, NyanVinylId))
            return;

        Grant(session, NyanVinylId);
    }

    private ICommonSession? GetSession(EntityUid uid)
    {
        var current = uid;
        while (true)
        {
            if (_players.TryGetSessionByEntity(current, out var session))
                return session;

            if (!_container.TryGetContainingContainer(current, out var container))
                return null;

            if (container.Owner == current)
                return null;

            current = container.Owner;
        }
    }

    public void Grant(ICommonSession session, string vinylId)
    {
        _grants.Grant(session.UserId, vinylId);
        SendGrants(session);
    }

    public int GrantAll(IEnumerable<ICommonSession> sessions, string vinylId)
    {
        var list = new List<ICommonSession>(sessions);
        var userIds = new List<Guid>(list.Count);
        foreach (var session in list)
            userIds.Add(session.UserId);

        _grants.GrantMany(userIds, vinylId);
        foreach (var session in list)
            SendGrants(session);

        return list.Count;
    }

    private void SendGrants(ICommonSession session)
    {
        var msg = new MsgVinylGrants
        {
            Vinyls = _grants.GetGrants(session.UserId),
        };

        _netMgr.ServerSendMessage(msg, session.Channel);
    }
}

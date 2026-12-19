using System.Collections.Generic;
using Lidgren.Network;
using Robust.Server.Player;
using Robust.Shared.Enums;
using Robust.Shared.Player;

namespace Content.Server.Connection;

public sealed partial class NetworkBackpressureSystem : EntitySystem
{
    private const float DisconnectAfterSeconds = 2.5f;

    [Dependency] private IPlayerManager _players = default!;

    private readonly Dictionary<ICommonSession, float> _blockedFor = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        List<ICommonSession>? toDisconnect = null;

        foreach (var session in _players.Sessions)
        {
            if (session.Status != SessionStatus.InGame)
            {
                _blockedFor.Remove(session);
                continue;
            }

            var channel = session.Channel;
            if (!channel.IsConnected)
            {
                _blockedFor.Remove(session);
                continue;
            }

            var blocked = !channel.CanSendImmediately(NetDeliveryMethod.Unreliable, 0) ||
                          !channel.CanSendImmediately(NetDeliveryMethod.ReliableUnordered, 0);

            if (!blocked)
            {
                _blockedFor.Remove(session);
                continue;
            }

            _blockedFor.TryGetValue(session, out var blockedFor);
            blockedFor += frameTime;
            if (blockedFor >= DisconnectAfterSeconds)
                (toDisconnect ??= new()).Add(session);
            else
                _blockedFor[session] = blockedFor;
        }

        if (toDisconnect == null)
            return;

        foreach (var session in toDisconnect)
        {
            _blockedFor.Remove(session);
            Log.Warning($"Disconnecting {session.Name} ({session.UserId}) because its network send queue stayed full for {DisconnectAfterSeconds:0.0}s.");
            session.Channel.Disconnect("Network send queue overflow");
        }
    }
}

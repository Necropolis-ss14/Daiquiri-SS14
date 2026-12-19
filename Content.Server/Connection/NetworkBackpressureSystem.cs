using System.Collections.Generic;
using Lidgren.Network;
using Robust.Server.Player;
using Robust.Shared.Enums;
using Robust.Shared.Player;

namespace Content.Server.Connection;

public sealed partial class NetworkBackpressureSystem : EntitySystem
{
    private const float DisconnectAfterSeconds = 4f;
    private const float RecoverySeconds = 6f;

    [Dependency] private IPlayerManager _players = default!;

    private readonly Dictionary<ICommonSession, (float Blocked, float Clear)> _pressure = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        List<ICommonSession>? toDisconnect = null;

        foreach (var session in _players.Sessions)
        {
            if (session.Status != SessionStatus.InGame || !session.Channel.IsConnected)
            {
                _pressure.Remove(session);
                continue;
            }

            var channel = session.Channel;
            var blocked = !channel.CanSendImmediately(NetDeliveryMethod.Unreliable, 0) ||
                          !channel.CanSendImmediately(NetDeliveryMethod.ReliableUnordered, 0) ||
                          !channel.CanSendImmediately(NetDeliveryMethod.ReliableOrdered, 0);

            _pressure.TryGetValue(session, out var state);
            if (blocked)
            {
                state.Blocked += frameTime;
                state.Clear = 0f;
                if (state.Blocked >= DisconnectAfterSeconds)
                    (toDisconnect ??= new()).Add(session);
                else
                    _pressure[session] = state;
                continue;
            }

            state.Clear += frameTime;
            if (state.Clear >= RecoverySeconds)
                _pressure.Remove(session);
            else
                _pressure[session] = state;
        }

        if (toDisconnect == null)
            return;

        foreach (var session in toDisconnect)
        {
            _pressure.Remove(session);
            Log.Warning($"Disconnecting {session.Name} ({session.UserId}) because its network send queue stayed full for {DisconnectAfterSeconds:0.0}s.");
            session.Channel.Disconnect("Network send queue overflow");
        }
    }
}

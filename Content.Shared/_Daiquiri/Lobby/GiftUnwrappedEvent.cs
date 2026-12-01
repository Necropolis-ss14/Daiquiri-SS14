using Robust.Shared.GameObjects;

namespace Content.Shared._Daiquiri.Lobby;

public sealed class GiftUnwrappedEvent : EntityEventArgs
{
    public EntityUid User;
    public EntityUid Used;
}

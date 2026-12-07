using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Periscope;

[Serializable, NetSerializable]
public enum PeriscopeUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class PeriscopeBoundUserInterfaceState : BoundUserInterfaceState
{
    public NetEntity? Camera;

    public PeriscopeBoundUserInterfaceState(NetEntity? camera)
    {
        Camera = camera;
    }
}
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Submarine;

[Serializable, NetSerializable]
public sealed class SubmarineSetSpeedMessage : BoundUserInterfaceMessage
{
    public float Speed;
}
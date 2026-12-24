using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Sonar;

[Serializable, NetSerializable]
public enum SonarConsoleUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum SonarContactKind : byte
{
    Object,
    Mob,
    Grid,
}

[Serializable, NetSerializable]
public sealed class SonarContactData
{
    public NetCoordinates Coordinates;
    public string Name;
    public string Label;
    public Color Color;
    public float Scale;
    public SonarContactKind Kind;
    public Vector2 Size;

    public SonarContactData(NetCoordinates coordinates, string name, string label, Color color, float scale, SonarContactKind kind = SonarContactKind.Object, Vector2? size = null)
    {
        Coordinates = coordinates;
        Name = name;
        Label = label;
        Color = color;
        Scale = scale;
        Kind = kind;
        Size = size ?? Vector2.Zero;
    }
}

[Serializable, NetSerializable]
public sealed class SonarInterfaceState
{
    public float MaxRange;
    public NetCoordinates? Coordinates;
    public Angle? Angle;
    public List<SonarContactData> Contacts = new();

    public SonarInterfaceState(float maxRange, NetCoordinates? coordinates, Angle? angle)
    {
        MaxRange = maxRange;
        Coordinates = coordinates;
        Angle = angle;
    }
}

[Serializable, NetSerializable]
public sealed class SonarBoundUserInterfaceState : BoundUserInterfaceState
{
    public SonarInterfaceState State;

    public SonarBoundUserInterfaceState(SonarInterfaceState state)
    {
        State = state;
    }
}

using Robust.Shared.GameStates;
using Robust.Shared.Maths;

namespace Content.Shared._Daiquiri.Sonar;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SonarTrackableComponent : Component
{
    [DataField, AutoNetworkedField]
    public Color Color = Color.FromHex("#4DA6FF");

    [DataField, AutoNetworkedField]
    public float Scale = 1f;

    [DataField, AutoNetworkedField]
    public string Label = string.Empty;
}

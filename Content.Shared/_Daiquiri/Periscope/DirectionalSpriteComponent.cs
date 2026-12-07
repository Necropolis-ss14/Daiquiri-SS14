using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Periscope;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DirectionalSpriteComponent : Component
{
    [DataField, AutoNetworkedField]
    public string North = "north";

    [DataField, AutoNetworkedField]
    public string East = "east";

    [DataField, AutoNetworkedField]
    public string South = "south";

    [DataField, AutoNetworkedField]
    public string West = "west";
}
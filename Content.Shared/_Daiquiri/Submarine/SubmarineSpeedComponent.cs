using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Submarine;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SubmarineSpeedComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Speed;
}
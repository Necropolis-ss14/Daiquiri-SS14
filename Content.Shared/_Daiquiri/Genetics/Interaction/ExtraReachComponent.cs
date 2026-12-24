using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Genetics.Interaction;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ExtraReachComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Bonus;
}

using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Sonar;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class SonarConsoleComponent : Component
{
    [DataField, AutoNetworkedField]
    public float MaxRange = 1024f;

    [DataField]
    public bool FollowEntity;

    [AutoPausedField]
    public TimeSpan LastInterfaceUpdateTime;
}

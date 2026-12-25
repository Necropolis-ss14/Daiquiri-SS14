using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent]
public sealed partial class TideKnightBashComponent : Component
{
    public TimeSpan NextUseTime;
    public TimeSpan Cooldown = TimeSpan.FromSeconds(9.0);
}

[RegisterComponent, NetworkedComponent]
public sealed partial class TideChemistGasComponent : Component
{
    public TimeSpan NextUseTime;
    public TimeSpan Cooldown = TimeSpan.FromSeconds(12.0);
}

[RegisterComponent, NetworkedComponent]
public sealed partial class TideChemistStimBuffComponent : Component
{
    public TimeSpan EndTime;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class TidePyroFrenzyComponent : Component
{
    public bool IsBurning;
    public TimeSpan NextCryTime;
}
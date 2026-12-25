using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent]
public sealed partial class TideJediThrowBladeComponent : Component
{
    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromSeconds(12);

    [ViewVariables]
    public TimeSpan NextUseTime;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class TideThrownSaberComponent : Component
{
    [ViewVariables]
    public EntityUid Thrower;

    [ViewVariables]
    public EntityUid? OriginalWeapon;

    [ViewVariables]
    public Vector2 Velocity;

    [ViewVariables]
    public Vector2 TurnAccel;

    [ViewVariables]
    public TimeSpan ReturnTime;

    [ViewVariables]
    public TimeSpan ExpireTime;

    [ViewVariables]
    public HashSet<EntityUid> HitTargets = new();
}

[RegisterComponent, NetworkedComponent]
public sealed partial class TideBerserkerSpinComponent : Component
{
    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromSeconds(11);

    [ViewVariables]
    public TimeSpan NextUseTime;

    [ViewVariables]
    public bool IsSpinning;

    [ViewVariables]
    public TimeSpan SpinEndTime;

    [ViewVariables]
    public TimeSpan NextTickTime;
}
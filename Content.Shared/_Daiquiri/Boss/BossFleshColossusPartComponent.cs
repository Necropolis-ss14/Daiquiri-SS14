using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Physics;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BossFleshColossusPartComponent : Component
{
    [AutoNetworkedField]
    public NetEntity Boss;

    [AutoNetworkedField]
    public int Slot;

    [AutoNetworkedField]
    public bool Attached;

    [ViewVariables]
    public Vector2 PullStart;

    [ViewVariables]
    public Angle PullStartRotation;

    [ViewVariables]
    public TimeSpan PullStartTime;

    [ViewVariables]
    public Vector2 LastLocal;

    [ViewVariables]
    public bool HasLastLocal;

    [ViewVariables]
    public bool TouchedPhysics;

    [ViewVariables]
    public BodyType OriginalBodyType = BodyType.Dynamic;

    [ViewVariables]
    public bool OriginalCanCollide = true;

    [ViewVariables]
    public bool RestoreHorizontal;

    [ViewVariables]
    public bool WasKnockedDown;
}


using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent]
public sealed partial class BossFlyingSpearComponent : Component
{
    [ViewVariables]
    public EntityUid Boss;

    [ViewVariables]
    public EntityUid? OriginalWeapon;

    [ViewVariables]
    public EntityUid? CurrentTarget;

    [ViewVariables]
    public EntityUid? ImpaledTarget;

    [ViewVariables]
    public Vector2 CurrentDir = Vector2.UnitY;

    [ViewVariables]
    public float CurrentSpeed = 4f;

    [ViewVariables]
    public TimeSpan NextBloodTrailTime;

    [ViewVariables]
    public HashSet<EntityUid> HitTargets = new();

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Speed = 11.5f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float TurnSpeed = 9.5f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float SearchRadius = 10f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public int MaxHits = 5;

    [ViewVariables]
    public bool Returning;

    [ViewVariables]
    public TimeSpan ExpireTime;
}
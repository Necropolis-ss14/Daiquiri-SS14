using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent]
public sealed partial class BossTideAltarComponent : Component
{
    [DataField]
    public float DamageMultiplier = 0.6f;

    [DataField]
    public float RadioIllusionRadius = 0f;

    [DataField]
    public float WireChaosRadius = 0f;

    [DataField]
    public float MinionBuffRadius = 0f;

    [DataField]
    public float BossDamageRedirectRatio = 0f;

    [DataField]
    public float GazeRadius = 0f;
}
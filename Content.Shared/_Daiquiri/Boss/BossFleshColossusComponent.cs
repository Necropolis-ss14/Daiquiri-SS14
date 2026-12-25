using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BossFleshColossusComponent : Component
{
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public bool Active;

    [ViewVariables]
    public bool Pulling;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Radius = 8f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public int MaxParts = 4;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Duration = 20f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float PullDuration = 0.35f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float BossScale = 2.2f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float BonusBlunt = 35f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float BonusStructural = 15f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float HitPushbackSpeed = 10f;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float ScatterSpeed = 7f;

    [ViewVariables]
    public TimeSpan ExpireTime;

    [ViewVariables]
    public Vector2 OriginalScale = Vector2.One;

    [ViewVariables]
    public List<EntityUid> Parts = new();

    // ---  (South) ---
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 SouthSlot0Offset = new(-0.4f, -0.2f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 SouthSlot1Offset = new(0.4f, -0.2f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 SouthSlot2Offset = new(-0.2f, -1f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 SouthSlot3Offset = new(0.2f, -1f);

    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int SouthSlot0Depth = 6;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int SouthSlot1Depth = 6;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int SouthSlot2Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int SouthSlot3Depth = 5;

    // --- С (North) ---
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 NorthSlot0Offset = new(-0.45f, 0.05f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 NorthSlot1Offset = new(0.45f, 0.05f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 NorthSlot2Offset = new(-0.2f, -1f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 NorthSlot3Offset = new(0.2f, -1f);

    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int NorthSlot0Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int NorthSlot1Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int NorthSlot2Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int NorthSlot3Depth = 5;

    // ---  (West) ---
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 WestSlot0Offset = new(0.06f, -0.1f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 WestSlot1Offset = new(0.18f, 0.12f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 WestSlot2Offset = new(0.06f, -0.9f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 WestSlot3Offset = new(0.18f, -0.75f);

    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int WestSlot0Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int WestSlot1Depth = -5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int WestSlot2Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int WestSlot3Depth = -5;

    // --- СТ (East) ---
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 EastSlot0Offset = new(0.1f, -0.2f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 EastSlot1Offset = new(-0.06f, -0.1f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 EastSlot2Offset = new(-0.01f, -0.75f);
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public Vector2 EastSlot3Offset = new(0.06f, -0.9f);

    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int EastSlot0Depth = -5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int EastSlot1Depth = 5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int EastSlot2Depth = -5;
    [DataField, ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int EastSlot3Depth = 5;
}

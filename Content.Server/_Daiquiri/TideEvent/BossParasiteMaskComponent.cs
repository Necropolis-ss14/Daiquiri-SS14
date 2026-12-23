using Content.Shared.NPC.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server._Daiquiri.Masks;

[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class BossParasiteMaskComponent : Component
{
    [DataField("duration")]
    public TimeSpan Duration = TimeSpan.FromSeconds(5);

    [DataField("cooldownDuration")]
    public TimeSpan CooldownDuration = TimeSpan.FromSeconds(10);

    [DataField("angerChance")]
    public float AngerChance = 1.0f;

    [DataField("hostileFaction")]
    public ProtoId<NpcFactionPrototype> HostileFaction = "SimpleHostile";

    [DataField("endTime", customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan? EndTime;

    [DataField("cooldownEndTime", customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan? CooldownEndTime;

    [ViewVariables]
    public EntityUid? Wearer;

    [ViewVariables]
    public EntityUid? PendingTarget;

    [ViewVariables]
    public EntityUid? PendingReturnTo;

    [ViewVariables]
    public EntityUid? StolenMind;

    [ViewVariables]
    public EntityUid? BossOwner;

    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> OldFactions = new();

    [ViewVariables]
    public bool HadHtn;
}

[RegisterComponent]
public sealed partial class BossMaskOwnerComponent : Component;

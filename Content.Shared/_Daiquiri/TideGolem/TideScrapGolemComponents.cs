using System.Collections.Generic;
using Content.Shared.Actions;
using Content.Shared.Damage.Prototypes;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.TideGolem;

public enum GolemBodyPart : byte
{
    Torso,
    Shoulders,
    Head,
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg,
}

public static class GolemBodyPartInfo
{
    public const int Count = 7;
}

[RegisterComponent]
public sealed partial class TideScrapGolemComponent : Component
{
    [DataField]
    public float AbsorbRange = 6f;

    [DataField]
    public int MaxScrap;

    [DataField]
    public TimeSpan AbsorbInterval = TimeSpan.FromSeconds(0.6);

    [DataField]
    public float PullSpeed = 9f;

    [DataField]
    public float BonusDamagePerItem = 1.2f;

    [DataField]
    public float BonusMaxHealthPerItem = 15f;

    [DataField]
    public float MaxBonusDamage = 30f;

    [DataField]
    public float MaxBonusHealth = 300f;

    [DataField]
    public TimeSpan FireInterval = TimeSpan.FromSeconds(2);

    [DataField]
    public float FireRange = 12f;

    [DataField]
    public int MaxVolleyGuns = 3;

    [DataField]
    public float VolleySpread = 0.35f;

    /// <summary>
    /// Legacy prototype field retained for compatibility; unused by the current logic.
    /// </summary>
    [DataField("chunkHurlSpeed")]
    public float ChunkHurlSpeed = 22f;

    [DataField]
    public float ChunkThrowSpeed = 6f;

    [DataField]
    public bool SynthesizeAmmo = true;

    [DataField]
    public EntProtoId SynthesizedAmmo = "CartridgePistolSP";

    [DataField]
    public int GunsTier2At = 15;

    [DataField]
    public int GunsTier3At = 35;

    [DataField]
    public float ArmorAbsorbFactor = 0.5f;

    [DataField]
    public float MinResistance = 0.2f;

    [DataField]
    public float EnvironmentalResistance;

    [DataField]
    public float ChunkLossPerDamage = 12f;

    [DataField]
    public TimeSpan ChunkLossCooldown = TimeSpan.FromSeconds(0.5);

    [DataField]
    public TimeSpan ChunkReabsorbDelay = TimeSpan.FromSeconds(4);

    [DataField]
    public TimeSpan RepairInterval = TimeSpan.FromSeconds(1.5);

    [DataField]
    public float RepairHealPerScrap = 50f;

    [DataField]
    public float EnvelopRange = 3.5f;

    [DataField]
    public TimeSpan EnvelopInterval = TimeSpan.FromSeconds(12);

    [DataField]
    public int EnvelopScrapCost = 6;

    [DataField]
    public TimeSpan EnvelopDuration = TimeSpan.FromSeconds(6);

    [DataField]
    public TimeSpan EnvelopStun = TimeSpan.FromSeconds(3);

    [DataField]
    public TimeSpan EnvelopStripInterval = TimeSpan.FromSeconds(1);

    [DataField]
    public int MassAbsorbThreshold = 20;

    [DataField]
    public bool AbsorbStructures;

    [DataField]
    public float CrushDamage = 8f;

    [DataField]
    public TimeSpan CrushInterval = TimeSpan.FromSeconds(1);

    [DataField]
    public int NovaScrapCost = 6;

    [DataField]
    public float NovaRadius = 3.2f;

    [DataField]
    public float NovaDamage = 25f;

    [DataField]
    public float NovaThrowSpeed = 9f;

    [DataField]
    public TimeSpan NovaStun = TimeSpan.FromSeconds(3);

    [DataField]
    public TimeSpan NovaCooldown = TimeSpan.FromSeconds(15);

    [DataField]
    public int NovaScrapVisualCount = 40;

    [DataField]
    public float NovaVisualDuration = 0.8f;

    [ViewVariables]
    public TimeSpan NextAbsorb;

    [ViewVariables]
    public TimeSpan NextFire;

    [ViewVariables]
    public TimeSpan NextRepair;

    [ViewVariables]
    public TimeSpan NextCrush;

    [ViewVariables]
    public TimeSpan NextChunkLoss;

    [ViewVariables]
    public TimeSpan NextEnvelop;

    [ViewVariables]
    public TimeSpan NextNova;

    [ViewVariables]
    public float BaseDeadThreshold;

    [ViewVariables]
    public bool BaseThresholdCached;

    [ViewVariables]
    public List<NetEntity> AbsorbedEntities = new();

    [ViewVariables]
    public List<GolemBodyPart> BodyParts = new();

    [ViewVariables]
    public HashSet<NetEntity> SelectedGuns = new();

    [ViewVariables]
    public Dictionary<ProtoId<DamageTypePrototype>, float> Resistances = new();

    [ViewVariables]
    public Dictionary<ProtoId<DamageTypePrototype>, float> FlatReductions = new();

    public int GetMaxSimultaneousGuns()
    {
        var cap = Math.Max(1, MaxVolleyGuns);
        var count = AbsorbedEntities.Count;
        var tier = count >= GunsTier3At ? 3 : count >= GunsTier2At ? 2 : 1;
        return Math.Clamp(tier, 1, cap);
    }
}

[RegisterComponent]
public sealed partial class TideScrapEnvelopComponent : Component
{
    [ViewVariables]
    public List<NetEntity> Scrap = new();

    [ViewVariables]
    public EntityUid Golem;

    [ViewVariables]
    public List<EntityUid> PendingClothing = new();

    [ViewVariables]
    public TimeSpan StripInterval = TimeSpan.FromSeconds(1);

    [ViewVariables]
    public TimeSpan Until;

    [ViewVariables]
    public TimeSpan NextStrip;
}

[RegisterComponent]
public sealed partial class TideScrapNovaComponent : Component
{
    [ViewVariables]
    public List<NetEntity> Scrap = new();

    [ViewVariables]
    public float Radius;

    [ViewVariables]
    public float DurationSeconds;

    [ViewVariables]
    public TimeSpan Until;
}

public sealed partial class TideScrapEnvelopActionEvent : InstantActionEvent
{
}

public sealed partial class TideScrapNovaActionEvent : InstantActionEvent
{
}

public sealed partial class TideScrapGolemSelectWeaponsActionEvent : InstantActionEvent
{
}

[Serializable, NetSerializable]
public enum TideScrapGolemWeaponSelectUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class TideScrapGolemWeaponData
{
    public NetEntity Gun;
    public string Name = string.Empty;
    public bool Selected;
}

[Serializable, NetSerializable]
public sealed class TideScrapGolemWeaponSelectState : BoundUserInterfaceState
{
    public int MaxGuns;
    public List<TideScrapGolemWeaponData> Guns = new();
}

[Serializable, NetSerializable]
public sealed class TideScrapGolemSelectWeaponsMessage : BoundUserInterfaceMessage
{
    public List<NetEntity> Selected = new();
}

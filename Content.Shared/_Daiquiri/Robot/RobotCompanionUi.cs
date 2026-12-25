using System.Collections.Generic;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Robot;

[Serializable, NetSerializable]
public enum RobotCompanionUiKey : byte
{
    Key,
}

/// <summary>
/// Client-visible snapshot of a robot companion's configuration and state.
/// </summary>
[Serializable, NetSerializable]
public sealed class RobotCompanionModeData
{
    public string Id = string.Empty;
    public string Name = string.Empty;
    public string Description = string.Empty;
    public string OwnerRole = string.Empty;
    public string AddressName = string.Empty;
}

[Serializable, NetSerializable]
public sealed class RobotCompanionConfigState : BoundUserInterfaceState
{
    public string EntityName = string.Empty;
    public string AddressName = string.Empty;
    public string CustomPrompt = string.Empty;
    public string Mode = "companion";
    public string Sex = "female";
    public string OwnerName = string.Empty;

    public List<RobotCompanionModeData> AvailableModes = new();

    public bool RespondToSpeech = true;
    public bool AllowFollowOrders = true;
    public bool AllowDrinks = true;
    public bool AllowFood = true;
    public bool AllowEmotes = true;
    public bool FleeFromHostiles = true;
    public bool ReportBattery = true;
    public bool ReportDamage = true;

    public float ReplyCooldown = 10f;
    public float HearingRange = 3f;

    public bool HasBattery = true;
    public float BatteryPercent = 100f;
    public string DamageSummary = string.Empty;
    public string HeldItems = string.Empty;
}

[Serializable, NetSerializable]
public sealed class RobotCompanionConfigUpdateMessage : BoundUserInterfaceMessage
{
    public string EntityName = string.Empty;
    public string AddressName = string.Empty;
    public string CustomPrompt = string.Empty;
    public string Mode = "companion";
    public string Sex = "female";

    public bool RespondToSpeech;
    public bool AllowFollowOrders;
    public bool AllowDrinks;
    public bool AllowFood;
    public bool AllowEmotes;
    public bool FleeFromHostiles;
    public bool ReportBattery;
    public bool ReportDamage;

    public float ReplyCooldown;
    public float HearingRange;
}

[Serializable, NetSerializable]
public sealed class RobotCompanionOwnerMessage : BoundUserInterfaceMessage
{
    public bool Unbind;
}

[Serializable, NetSerializable]
public sealed class RobotCompanionBatteryMessage : BoundUserInterfaceMessage
{
    public bool Eject;
}

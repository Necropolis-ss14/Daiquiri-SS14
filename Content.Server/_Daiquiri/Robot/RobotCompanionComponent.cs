namespace Content.Server._Daiquiri.Robot;

[RegisterComponent]
public sealed partial class RobotCompanionComponent : Component
{
    [DataField]
    public float HearingRange = 3f;

    [DataField]
    public bool RespondToSpeech = true;

    [DataField]
    public bool AllowFollowOrders = true;

    /// <summary>
    /// Legacy field kept for prototypes; synchronized with <see cref="AllowDrinks"/>.
    /// </summary>
    [DataField]
    public bool AllowServeTea;

    [DataField]
    public float MaxFollowDistance = 30f;

    [DataField]
    public string SystemPrompt = string.Empty;

    [DataField]
    public string PersonaPrompt = string.Empty;

    [DataField]
    public bool AlwaysFemale;

    [DataField]
    public bool ReportBattery = true;

    [DataField]
    public float ChargeSearchRange = 10f;

    [DataField]
    public float ChargeEnterDistance = 1.5f;

    [DataField]
    public float MaxStepTiles = 5f;

    /// <summary>
    /// Extra name/word people can use to address this robot (besides its entity name and generic keywords).
    /// </summary>
    [DataField]
    public string AddressName = string.Empty;

    /// <summary>
    /// Editable personality prompt from the configuration UI. Always wrapped in server-side safety rules.
    /// </summary>
    [DataField]
    public string CustomPrompt = string.Empty;

    /// <summary>
    /// Persona preset id: companion, maid, wife, butler, medic, guard.
    /// </summary>
    [DataField]
    public string Mode = "companion";

    [DataField]
    public string OwnerName = string.Empty;

    [DataField]
    public EntityUid? OwnerIdCard;

    [DataField]
    public bool AllowDrinks = true;

    [DataField]
    public bool AllowFood = true;

    [DataField]
    public bool AllowEmotes = true;

    [DataField]
    public bool FleeFromHostiles = true;

    [DataField]
    public bool ReportDamage = true;

    /// <summary>
    /// Per-robot reply cooldown override in seconds. Negative means use the global CVar.
    /// </summary>
    [DataField]
    public float ReplyCooldown = -1f;

    /// <summary>
    /// Cooldown in seconds between spawning drinks/food into the robot's hands.
    /// </summary>
    [DataField]
    public float SpawnCooldown = 30f;

    [DataField]
    public float FleeDetectionRange = 6f;

    [DataField]
    public float FleeDistance = 8f;

    /// <summary>
    /// Distance in tiles within which the robot hands an item directly to a person.
    /// </summary>
    [DataField]
    public float GiveRange = 1.5f;
}

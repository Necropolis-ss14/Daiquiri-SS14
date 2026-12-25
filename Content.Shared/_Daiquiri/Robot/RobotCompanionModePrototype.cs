using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Robot;

/// <summary>
/// A selectable personality mode for robot companions. Modes are data-driven through YAML prototypes
/// so new personas can be added without changing code.
/// </summary>
[Prototype]
public sealed partial class RobotCompanionModePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Display name shown in the robot configuration UI.
    /// </summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// Short description shown in the robot configuration UI.
    /// </summary>
    [DataField(required: true)]
    public LocId Description;

    /// <summary>
    /// Persona instructions injected into the robot's system prompt.
    /// </summary>
    [DataField(required: true)]
    public string Prompt = string.Empty;

    /// <summary>
    /// How the robot refers to its bound owner in this mode (e.g. husband for robo-wife, master for maid).
    /// </summary>
    [DataField]
    public LocId? OwnerRole;

    /// <summary>
    /// Default word people can use to address a robot in this mode.
    /// </summary>
    [DataField]
    public string AddressName = string.Empty;

    /// <summary>
    /// Ordering in the mode selector. Lower values appear first.
    /// </summary>
    [DataField]
    public int Order;
}

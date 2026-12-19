using Content.Shared.Actions;
using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Genetics.Interaction;

[RegisterComponent, NetworkedComponent]
public sealed partial class TelekinesisComponent : Component;

public sealed partial class TelekinesisActionEvent : EntityTargetActionEvent;

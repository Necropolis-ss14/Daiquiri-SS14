using Content.Shared.FixedPoint;

namespace Content.Shared._Daiquiri.Xeno.Heart;

[RegisterComponent]
public sealed partial class XenoHeartComponent : Component
{
    [DataField]
    public string PlasmaAction = "ActionXenoBuildResinNest";

    [DataField]
    public FixedPoint2 Plasma = 150f;

    [DataField]
    public FixedPoint2 MaxPlasma = 250f;

    [ViewVariables]
    public EntityUid? ActionEntity;
}

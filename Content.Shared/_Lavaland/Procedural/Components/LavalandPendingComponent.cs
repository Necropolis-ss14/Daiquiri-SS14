using Content.Shared._Lavaland.Procedural.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Lavaland.Procedural.Components;

[RegisterComponent]
public sealed partial class LavalandPendingComponent : Component
{
    [ViewVariables]
    public ProtoId<LavalandMapPrototype> Proto;

    [ViewVariables]
    public bool Generated;
}

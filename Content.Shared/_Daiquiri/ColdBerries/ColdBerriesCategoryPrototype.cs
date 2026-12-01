using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.ColdBerries;

[Prototype]
public sealed partial class ColdBerriesCategoryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public string Color = "#8B5CF6";

    [DataField]
    public int Order;
}

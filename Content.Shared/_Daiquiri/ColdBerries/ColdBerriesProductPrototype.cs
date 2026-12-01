using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.ColdBerries;

[Prototype]
public sealed partial class ColdBerriesProductPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public EntProtoId Product;

    [DataField(required: true)]
    public ProtoId<ColdBerriesCategoryPrototype> Category = "misc";

    [DataField]
    public int Price = 100;

    [DataField]
    public int OldPrice = 500;

    [DataField]
    public int Order;
}

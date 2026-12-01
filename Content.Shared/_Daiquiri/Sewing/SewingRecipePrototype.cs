using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Sewing;

[Prototype]
public sealed partial class SewingRecipePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public EntProtoId Result;

    [DataField]
    public int Cloth = 4;

    [DataField]
    public float Time = 8f;

    [DataField]
    public string Category = "general";
}

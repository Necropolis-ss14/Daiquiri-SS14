using Content.Shared.Stacks;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Sewing;

[RegisterComponent]
public sealed partial class SewingMachineComponent : Component
{
    [DataField]
    public List<ProtoId<SewingRecipePrototype>> Recipes = new();

    [DataField]
    public float Speed = 1f;

    [DataField]
    public SoundSpecifier? StartSound = new SoundPathSpecifier("/Audio/_Starlight/Items/Handling/cloth_pickup1.ogg");

    [DataField]
    public SoundSpecifier? FinishSound = new SoundPathSpecifier("/Audio/_Starlight/Items/Handling/cloth_drop1.ogg");

    [ViewVariables]
    public string? ActiveRecipe;

    [ViewVariables]
    public TimeSpan JobStart;

    [ViewVariables]
    public TimeSpan JobEnd;

    [ViewVariables]
    public EntityUid? Crafter;

    public static readonly ProtoId<StackPrototype> ClothStack = "Cloth";
}

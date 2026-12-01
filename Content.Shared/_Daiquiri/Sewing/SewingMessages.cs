using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Sewing;

[Serializable, NetSerializable]
public enum SewingUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class SewingRecipeEntry
{
    public string Id = string.Empty;
    public string Result = string.Empty;
    public string Name = string.Empty;
    public string Description = string.Empty;
    public string Category = string.Empty;
    public int Cloth;
    public float Time;
}

[Serializable, NetSerializable]
public sealed class SewingState : BoundUserInterfaceState
{
    public List<SewingRecipeEntry> Recipes = new();
    public string? ActiveRecipe;
    public TimeSpan JobStart;
    public TimeSpan JobEnd;
    public TimeSpan ServerTime;
}

[Serializable, NetSerializable]
public sealed class SewingCraftMessage : BoundUserInterfaceMessage
{
    public string RecipeId = string.Empty;

    public SewingCraftMessage()
    {
    }

    public SewingCraftMessage(string recipeId)
    {
        RecipeId = recipeId;
    }
}

[Serializable, NetSerializable]
public sealed partial class SewingDoAfterEvent : SimpleDoAfterEvent
{
    [DataField("recipe", required: true)]
    public string RecipeId = string.Empty;

    public override DoAfterEvent Clone() => new SewingDoAfterEvent { RecipeId = RecipeId };
}

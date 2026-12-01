using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class ColdBerriesUiMessageEvent : CartridgeMessageEvent
{
    public readonly ColdBerriesUiAction Action;
    public readonly string ProductId;

    public ColdBerriesUiMessageEvent(ColdBerriesUiAction action, string productId = "")
    {
        Action = action;
        ProductId = productId;
    }
}

[Serializable, NetSerializable]
public enum ColdBerriesUiAction
{
    RequestBalance,
    Buy,
}

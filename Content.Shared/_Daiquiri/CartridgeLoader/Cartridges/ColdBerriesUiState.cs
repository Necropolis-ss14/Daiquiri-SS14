using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class ColdBerriesUiState : BoundUserInterfaceState
{
    public readonly int Balance;
    public readonly bool Success;
    public readonly string Message;
    public readonly string ProductId;

    public ColdBerriesUiState(int balance, bool success, string message, string productId = "")
    {
        Balance = balance;
        Success = success;
        Message = message;
        ProductId = productId;
    }
}

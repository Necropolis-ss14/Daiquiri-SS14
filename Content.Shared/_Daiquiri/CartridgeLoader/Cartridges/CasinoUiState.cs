using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class CasinoUiState : BoundUserInterfaceState
{
    public readonly int Balance;
    public readonly int Credits;
    public readonly bool Success;
    public readonly string Message;
    public readonly string Game;
    public readonly string Result;
    public readonly int Bet;
    public readonly int Payout;
    public readonly string Combinations;

    public CasinoUiState(
        int balance,
        int credits,
        bool success,
        string message,
        string game = "",
        string result = "",
        int bet = 0,
        int payout = 0,
        string combinations = "")
    {
        Balance = balance;
        Credits = credits;
        Success = success;
        Message = message;
        Game = game;
        Result = result;
        Bet = bet;
        Payout = payout;
        Combinations = combinations;
    }
}

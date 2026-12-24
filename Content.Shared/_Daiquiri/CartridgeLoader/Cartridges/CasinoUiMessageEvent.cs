using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public sealed class CasinoUiMessageEvent : CartridgeMessageEvent
{
    public readonly CasinoUiAction Action;
    public readonly int Bet;
    public readonly string Choice;

    public CasinoUiMessageEvent(CasinoUiAction action, int bet = 0, string choice = "")
    {
        Action = action;
        Bet = bet;
        Choice = choice;
    }
}

[Serializable, NetSerializable]
public enum CasinoUiAction
{
    RequestState,
    Deposit,
    Withdraw,
    SpinSlots,
    PlayRoulette,
    PlayCoinflip,
    PlayDice,
}

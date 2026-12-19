using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Content.Server.CartridgeLoader;
using Content.Shared._Daiquiri.CartridgeLoader.Cartridges;
using Content.Shared._NullLink;
using Content.Shared.CartridgeLoader;
using Robust.Server.Player;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.ContentPack;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._Daiquiri.CartridgeLoader.Cartridges;

public sealed partial class CasinoCartridgeSystem : EntitySystem
{
    private const string CreditsResource = "credits";
    private const string BalancesFile = "casino_balances.json";
    private const int MinBet = 10;
    private const int MaxBet = 10000;
    private const int MaxTransfer = 1000000;

    private static readonly string[] SlotSymbols = { "seven", "bar", "bell", "grape", "lemon", "cherry", "blank" };
    private static readonly int[] SlotWeights = { 1, 3, 5, 8, 12, 16, 25 };
    private static readonly int[] SlotTriplePayouts = { 300, 120, 60, 30, 15, 8, 0 };

    private static readonly HashSet<int> RedNumbers = new()
    {
        1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36,
    };

    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private ISharedNullLinkPlayerResourcesManager _playerResources = default!;
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    private Dictionary<Guid, int>? _balances;

    private void PlaySound(EntityUid loader, string sound, float volume = -6f)
    {
        _audio.PlayPvs(
            new SoundPathSpecifier($"/Audio/_Daiquiri/Casino/{sound}.ogg"),
            loader,
            AudioParams.Default.WithVolume(volume));
    }

    private Dictionary<Guid, int> Balances => _balances ??= LoadBalances();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CasinoCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
    }

    private void OnUiMessage(EntityUid uid, CasinoCartridgeComponent component, CartridgeMessageEvent args)
    {
        if (args is not CasinoUiMessageEvent message)
            return;

        if (!_playerManager.TryGetSessionByEntity(args.Actor, out var session))
            return;

        if (!TryGetEntity(args.LoaderUid, out var loaderUid) || loaderUid is not { } loader)
            return;

        switch (message.Action)
        {
            case CasinoUiAction.RequestState:
                SendState(loader, session, true, string.Empty);
                break;
            case CasinoUiAction.Deposit:
                Deposit(loader, session, message.Bet);
                break;
            case CasinoUiAction.Withdraw:
                Withdraw(loader, session, message.Bet);
                break;
            case CasinoUiAction.SpinSlots:
                SpinSlots(loader, session, message.Bet);
                break;
            case CasinoUiAction.PlayRoulette:
                PlayRoulette(loader, session, message.Bet, message.Choice);
                break;
            case CasinoUiAction.PlayCoinflip:
                PlayCoinflip(loader, session, message.Bet, message.Choice);
                break;
            case CasinoUiAction.PlayDice:
                PlayDice(loader, session, message.Bet, message.Choice);
                break;
        }
    }

    private int GetBalance(ICommonSession session)
    {
        return Balances.TryGetValue(session.UserId, out var balance) ? balance : 0;
    }

    private void SetBalance(ICommonSession session, int balance)
    {
        Balances[session.UserId] = Math.Max(0, balance);
        SaveBalances();
    }

    private int GetCredits(ICommonSession session)
    {
        if (_playerResources.TryGetResource(session, CreditsResource, out var value) && value is { } credits)
            return (int) Math.Floor(credits);

        return 0;
    }

    private void Deposit(EntityUid loader, ICommonSession session, int amount)
    {
        if (amount <= 0 || amount > MaxTransfer)
        {
            SendState(loader, session, false, "casino-error-invalid-amount");
            return;
        }

        if (GetCredits(session) < amount ||
            !_playerResources.TryUpdateResource(session, CreditsResource, -amount, source: "Казино: пополнение"))
        {
            SendState(loader, session, false, "casino-error-insufficient-credits");
            return;
        }

        SetBalance(session, GetBalance(session) + amount);
        PlaySound(loader, "deposit", -6f);
        SendState(loader, session, true, "casino-deposit-success", bet: amount);
    }

    private void Withdraw(EntityUid loader, ICommonSession session, int amount)
    {
        if (amount <= 0 || amount > MaxTransfer)
        {
            SendState(loader, session, false, "casino-error-invalid-amount");
            return;
        }

        if (GetBalance(session) < amount)
        {
            SendState(loader, session, false, "casino-error-insufficient-balance");
            return;
        }

        SetBalance(session, GetBalance(session) - amount);
        _playerResources.TryUpdateResource(session, CreditsResource, amount, source: "Казино: вывод");
        PlaySound(loader, "withdraw", -6f);
        SendState(loader, session, true, "casino-withdraw-success", bet: amount);
    }

    private bool TryTakeBet(EntityUid loader, ICommonSession session, int bet, string game)
    {
        if (bet < MinBet || bet > MaxBet)
        {
            SendState(loader, session, false, "casino-error-invalid-bet", game);
            return false;
        }

        var balance = GetBalance(session);
        if (balance < bet)
        {
            SendState(loader, session, false, "casino-error-insufficient-balance", game);
            return false;
        }

        SetBalance(session, balance - bet);
        return true;
    }

    private void SpinSlots(EntityUid loader, ICommonSession session, int bet)
    {
        if (!TryTakeBet(loader, session, bet, "slots"))
            return;

        var reels = new int[3];
        for (var i = 0; i < 3; i++)
            reels[i] = PickSlotSymbol();

        var multiplier = 0;
        if (reels[0] == reels[1] && reels[1] == reels[2])
        {
            multiplier = SlotTriplePayouts[reels[0]];
        }
        else
        {
            var cherries = 0;
            foreach (var reel in reels)
            {
                if (reel == 5)
                    cherries++;
            }

            if (cherries == 2)
                multiplier = 2;
            else if (cherries == 1)
                multiplier = 1;
        }

        var payout = bet * multiplier;
        SetBalance(session, GetBalance(session) + payout);

        var message = payout > bet
            ? multiplier >= 20 ? "casino-slots-jackpot" : "casino-slots-win"
            : payout == bet ? "casino-slots-push" : "casino-slots-lose";

        PlaySound(loader, "slot_spin", -11f);
        if (payout > bet && multiplier >= 20)
            PlaySound(loader, "win_big", -3f);
        else if (payout > bet)
            PlaySound(loader, "win_small", -5f);
        else if (payout == bet)
            PlaySound(loader, "slot_stop", -7f);
        else
            PlaySound(loader, "lose", -9f);

        var result = $"{SlotSymbols[reels[0]]}|{SlotSymbols[reels[1]]}|{SlotSymbols[reels[2]]}";
        SendState(loader, session, true, message, "slots", result, bet, payout);
    }

    private int PickSlotSymbol()
    {
        var total = 0;
        foreach (var weight in SlotWeights)
            total += weight;

        var roll = _random.Next(total);
        for (var i = 0; i < SlotWeights.Length; i++)
        {
            roll -= SlotWeights[i];
            if (roll < 0)
                return i;
        }

        return SlotWeights.Length - 1;
    }

    private static string RouletteColor(int number)
    {
        if (number == 0)
            return "green";

        return RedNumbers.Contains(number) ? "red" : "black";
    }

    private void PlayRoulette(EntityUid loader, ICommonSession session, int bet, string choice)
    {
        var normalized = choice.ToLowerInvariant();
        if (normalized != "red" && normalized != "black" && normalized != "green")
        {
            SendState(loader, session, false, "casino-error-invalid-choice", "roulette");
            return;
        }

        if (!TryTakeBet(loader, session, bet, "roulette"))
            return;

        var number = _random.Next(0, 37);
        var color = RouletteColor(number);
        var multiplier = normalized == "green" ? color == "green" ? 36 : 0
            : normalized == color ? 2 : 0;

        var payout = bet * multiplier;
        SetBalance(session, GetBalance(session) + payout);
        PlaySound(loader, "roulette_spin", -10f);
        PlaySound(loader, payout > 0 ? "win_small" : "lose", payout > 0 ? -5f : -9f);
        var message = payout > 0 ? "casino-roulette-win" : "casino-roulette-lose";
        SendState(loader, session, true, message, "roulette", $"{number}|{color}", bet, payout);
    }

    private void PlayCoinflip(EntityUid loader, ICommonSession session, int bet, string choice)
    {
        var normalized = choice.ToLowerInvariant();
        if (normalized != "heads" && normalized != "tails")
        {
            SendState(loader, session, false, "casino-error-invalid-choice", "coinflip");
            return;
        }

        if (!TryTakeBet(loader, session, bet, "coinflip"))
            return;

        var result = _random.Prob(0.5f) ? "heads" : "tails";
        var payout = normalized == result ? (int) Math.Floor(bet * 1.9) : 0;
        SetBalance(session, GetBalance(session) + payout);
        PlaySound(loader, "coinflip", -8f);
        PlaySound(loader, payout > 0 ? "win_small" : "lose", payout > 0 ? -5f : -9f);
        var message = payout > 0 ? "casino-coinflip-win" : "casino-coinflip-lose";
        SendState(loader, session, true, message, "coinflip", result, bet, payout);
    }

    private void PlayDice(EntityUid loader, ICommonSession session, int bet, string choice)
    {
        if (!int.TryParse(choice, out var pick) || pick < 1 || pick > 6)
        {
            SendState(loader, session, false, "casino-error-invalid-choice", "dice");
            return;
        }

        if (!TryTakeBet(loader, session, bet, "dice"))
            return;

        var result = _random.Next(1, 7);
        var payout = pick == result ? bet * 5 : 0;
        SetBalance(session, GetBalance(session) + payout);
        PlaySound(loader, "dice", -8f);
        PlaySound(loader, payout > 0 ? "win_small" : "lose", payout > 0 ? -5f : -9f);
        var message = payout > 0 ? "casino-dice-win" : "casino-dice-lose";
        SendState(loader, session, true, message, "dice", result.ToString(), bet, payout);
    }

    private void SendState(
        EntityUid loader,
        ICommonSession session,
        bool success,
        string message,
        string game = "",
        string result = "",
        int bet = 0,
        int payout = 0)
    {
        _cartridgeLoader.UpdateCartridgeUiState(
            loader,
            new CasinoUiState(GetBalance(session), GetCredits(session), success, message, game, result, bet, payout));
    }

    private string? BalancesPath()
    {
        var root = _resources.UserData.RootDir;
        return root == null ? null : Path.Combine(root, BalancesFile);
    }

    private Dictionary<Guid, int> LoadBalances()
    {
        var path = BalancesPath();
        if (path == null || !File.Exists(path))
            return new Dictionary<Guid, int>();

        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<Guid, int>>(File.ReadAllText(path));
            if (data != null)
                return data;
        }
        catch (Exception e)
        {
            Log.Error($"Failed to read casino balances from '{path}': {e}");
        }

        return new Dictionary<Guid, int>();
    }

    private void SaveBalances()
    {
        var path = BalancesPath();
        if (path == null || _balances == null)
            return;

        string? tempPath = null;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            tempPath = $"{path}.tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(_balances));
            File.Move(tempPath, path, overwrite: true);
            tempPath = null;
        }
        catch (Exception e)
        {
            Log.Error($"Failed to save casino balances to '{path}': {e}");
            if (tempPath != null && File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                }
            }
        }
    }
}

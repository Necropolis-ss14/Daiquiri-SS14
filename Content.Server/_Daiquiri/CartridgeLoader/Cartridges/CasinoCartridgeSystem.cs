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
    private const int MaxBet = 100000;
    private const int MaxTransfer = 100000000;

    private const int SlotColumns = 5;
    private const int SlotRows = 3;

    private static readonly string[] SlotSymbols = { "clover", "bar", "bell", "grape", "lemon", "cherry" };
    private static readonly int[] SlotWeights = { 2, 4, 7, 11, 17, 24 };
    private static readonly float[] SlotValues = { 3f, 2f, 1.5f, 1.5f, 0.5f, 0.5f };
    private static readonly (string Name, int Multiplier, int Mask)[] SlotPatterns = BuildSlotPatterns();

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

    private static (string Name, int Multiplier, int Mask)[] BuildSlotPatterns()
    {
        var patterns = new List<(string Name, int Multiplier, int Mask)>();

        for (var r = 0; r < SlotRows; r++)
        {
            for (var c0 = 0; c0 < SlotColumns - 2; c0++)
            {
                var mask = 0;
                for (var k = 0; k < 3; k++)
                    mask |= 1 << ((c0 + k) * SlotRows + r);
                patterns.Add(("HOR", 1, mask));
            }

            for (var c0 = 0; c0 < SlotColumns - 3; c0++)
            {
                var mask = 0;
                for (var k = 0; k < 4; k++)
                    mask |= 1 << ((c0 + k) * SlotRows + r);
                patterns.Add(("HOR-L", 2, mask));
            }

            var fullRow = 0;
            for (var c = 0; c < SlotColumns; c++)
                fullRow |= 1 << (c * SlotRows + r);
            patterns.Add(("HOR-XL", 3, fullRow));
        }

        for (var c = 0; c < SlotColumns; c++)
        {
            var mask = 0;
            for (var r = 0; r < SlotRows; r++)
                mask |= 1 << (c * SlotRows + r);
            patterns.Add(("VER", 1, mask));
        }

        for (var c0 = 0; c0 < SlotColumns - 2; c0++)
        {
            var downRight = 0;
            var downLeft = 0;
            for (var k = 0; k < 3; k++)
            {
                downRight |= 1 << ((c0 + k) * SlotRows + k);
                downLeft |= 1 << ((c0 + 2 - k) * SlotRows + k);
            }
            patterns.Add(("DIAG", 1, downRight));
            patterns.Add(("DIAG", 1, downLeft));
        }

        var zig = 0;
        var zag = 0;
        var zigRows = new[] { 2, 1, 0, 1, 2 };
        var zagRows = new[] { 0, 1, 2, 1, 0 };
        for (var c = 0; c < SlotColumns; c++)
        {
            zig |= 1 << (c * SlotRows + zigRows[c]);
            zag |= 1 << (c * SlotRows + zagRows[c]);
        }
        patterns.Add(("ZIG", 4, zig));
        patterns.Add(("ZAG", 4, zag));

        var above = (1 << (2 * SlotRows)) | (1 << (1 * SlotRows + 1)) | (1 << (3 * SlotRows + 1));
        var below = (1 << (1 * SlotRows + 1)) | (1 << (3 * SlotRows + 1)) | (1 << (2 * SlotRows + 2));
        for (var c = 0; c < SlotColumns; c++)
        {
            above |= 1 << (c * SlotRows + 2);
            below |= 1 << (c * SlotRows);
        }
        patterns.Add(("ABOVE", 7, above));
        patterns.Add(("BELOW", 7, below));

        var eye = 0;
        for (var c = 1; c <= 3; c++)
        {
            eye |= 1 << (c * SlotRows);
            eye |= 1 << (c * SlotRows + 2);
        }
        eye |= 1 << (0 * SlotRows + 1) | 1 << (1 * SlotRows + 1);
        eye |= 1 << (3 * SlotRows + 1) | 1 << (4 * SlotRows + 1);
        patterns.Add(("EYE", 8, eye));

        patterns.Add(("JACKPOT", 10, (1 << (SlotColumns * SlotRows)) - 1));
        return patterns.ToArray();
    }

    private void SpinSlots(EntityUid loader, ICommonSession session, int bet)
    {
        if (!TryTakeBet(loader, session, bet, "slots"))
            return;

        var grid = new int[SlotColumns, SlotRows];
        for (var c = 0; c < SlotColumns; c++)
        {
            for (var r = 0; r < SlotRows; r++)
                grid[c, r] = PickSlotSymbol();
        }

        Span<int> matchedIndex = stackalloc int[SlotPatterns.Length];
        Span<int> matchedSymbol = stackalloc int[SlotPatterns.Length];
        var matchedCount = 0;

        for (var i = 0; i < SlotPatterns.Length; i++)
        {
            var pattern = SlotPatterns[i];
            var first = true;
            var symbol = -1;
            var match = true;

            for (var c = 0; c < SlotColumns && match; c++)
            {
                for (var r = 0; r < SlotRows; r++)
                {
                    var bit = 1 << (c * SlotRows + r);
                    if ((pattern.Mask & bit) == 0)
                        continue;

                    if (first)
                    {
                        symbol = grid[c, r];
                        first = false;
                    }
                    else if (grid[c, r] != symbol)
                    {
                        match = false;
                        break;
                    }
                }
            }

            if (!match || first)
                continue;

            matchedIndex[matchedCount] = i;
            matchedSymbol[matchedCount] = symbol;
            matchedCount++;
        }

        var totalScore = 0f;
        var jackpot = false;
        var combinations = new List<string>();

        for (var i = 0; i < matchedCount; i++)
        {
            var pattern = SlotPatterns[matchedIndex[i]];
            var suppressed = false;

            for (var j = 0; j < matchedCount; j++)
            {
                if (i == j)
                    continue;

                var other = SlotPatterns[matchedIndex[j]];
                if (other.Name == "JACKPOT")
                    continue;

                if (other.Mask != pattern.Mask && (pattern.Mask & other.Mask) == pattern.Mask)
                {
                    suppressed = true;
                    break;
                }
            }

            if (suppressed)
                continue;

            totalScore += pattern.Multiplier * SlotValues[matchedSymbol[i]];
            if (pattern.Name == "JACKPOT")
                jackpot = true;
            combinations.Add($"{SlotPatternIcon(pattern.Name)}:{pattern.Mask}");
        }

        var comboString = jackpot
            ? $"10:{(1 << (SlotColumns * SlotRows)) - 1}"
            : string.Join(";", combinations);

        var payout = (int) Math.Floor(bet * totalScore + 0.0001f);
        SetBalance(session, GetBalance(session) + payout);

        var message = payout == 0
            ? "casino-slots-lose"
            : jackpot || totalScore >= 10f
                ? "casino-slots-jackpot"
                : payout == bet
                    ? "casino-slots-push"
                    : "casino-slots-win";

        PlaySound(loader, "slot_spin", -10f);

        var columns = new string[SlotColumns];
        for (var c = 0; c < SlotColumns; c++)
        {
            columns[c] =
                $"{SlotSymbols[grid[c, 0]]},{SlotSymbols[grid[c, 1]]},{SlotSymbols[grid[c, 2]]}";
        }
        var result = string.Join("|", columns);
        SendState(loader, session, true, message, "slots", result, bet, payout, comboString);
    }

    private static int SlotPatternIcon(string name)
    {
        return name switch
        {
            "HOR" => 0,
            "VER" => 1,
            "DIAG" => 2,
            "HOR-L" => 3,
            "HOR-XL" => 4,
            "ZIG" => 5,
            "ZAG" => 6,
            "ABOVE" => 7,
            "BELOW" => 8,
            "EYE" => 9,
            _ => 10,
        };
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
        int payout = 0,
        string combinations = "")
    {
        _cartridgeLoader.UpdateCartridgeUiState(
            loader,
            new CasinoUiState(GetBalance(session), GetCredits(session), success, message, game, result, bet, payout, combinations));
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

using Content.Server.Chat.Systems;
using Content.Server.Power.SMES;
using Content.Server.Station.Systems;
using Content.Shared.Database;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Power.Components;
using Content.Shared.Power.EntitySystems;
using Robust.Shared.Maths;
using Robust.Shared.Player;

namespace Content.Server.Voting.Managers;

public sealed partial class VoteManager
{
    private const int MaxSmesVoteLivingPlayers = 5;

    private bool CanCallSmesVote()
    {
        return CountLivingPlayersOnStation() <= MaxSmesVoteLivingPlayers;
    }

    private int CountLivingPlayersOnStation()
    {
        var station = _entityManager.System<StationSystem>();
        var mobStateSystem = _entityManager.System<MobStateSystem>();
        var count = 0;
        foreach (var session in _playerManager.Sessions)
        {
            if (session.AttachedEntity is not { Valid: true } entity)
                continue;

            if (!_entityManager.TryGetComponent<MobStateComponent>(entity, out var mobState) || !mobStateSystem.IsAlive(entity, mobState))
                continue;

            if (!station.IsOnStation(entity))
                continue;

            count++;
        }

        return count;
    }

    private void CreateSmesVote(ICommonSession? initiator)
    {
        if (!CanCallSmesVote())
        {
            _adminLogger.Add(LogType.Vote, LogImpact.Low, $"Smes vote attempted by {initiator}, but too many living players are on station.");
            DirtyCanCallVoteAll();
            return;
        }

        var alone = _playerManager.PlayerCount == 1 && initiator != null;
        var options = new VoteOptions
        {
            Title = Loc.GetString("ui-vote-smes-title"),
            Options =
            {
                (Loc.GetString("ui-vote-smes-yes"), "yes"),
                (Loc.GetString("ui-vote-smes-no"), "no"),
                (Loc.GetString("ui-vote-smes-abstain"), "abstain"),
            },
            Duration = alone
                ? TimeSpan.FromSeconds(_cfg.GetCVar(Content.Shared.CCVar.CCVars.VoteTimerAlone))
                : TimeSpan.FromSeconds(_cfg.GetCVar(Content.Shared.CCVar.CCVars.VoteTimerRestart)),
            InitiatorTimeout = TimeSpan.FromMinutes(5),
        };

        if (alone)
            options.InitiatorTimeout = TimeSpan.FromSeconds(10);

        WirePresetVoteInitiator(options, initiator);

        var vote = CreateVote(options);
        vote.OnFinished += (_, _) =>
        {
            var votesYes = vote.VotesPerOption["yes"];
            var votesNo = vote.VotesPerOption["no"];
            var total = votesYes + votesNo;
            var ratioRequired = _cfg.GetCVar(Content.Shared.CCVar.CCVars.VoteRestartRequiredRatio);

            if (total > 0 && votesYes / (float) total >= ratioRequired)
            {
                _adminLogger.Add(LogType.Vote, LogImpact.Medium, $"Smes vote succeeded: {votesYes}/{votesNo}");
                ApplySmesDebug();
            }
            else
            {
                _adminLogger.Add(LogType.Vote, LogImpact.Medium, $"Smes vote failed: {votesYes}/{votesNo}");
                _chatManager.DispatchServerAnnouncement(
                    Loc.GetString("ui-vote-smes-failed", ("ratio", ratioRequired)));
            }
        };

        if (initiator != null)
            vote.CastVote(initiator, 0);
    }

    private void ApplySmesDebug()
    {
        var station = _entityManager.System<StationSystem>();
        var batterySystem = _entityManager.System<SharedBatterySystem>();
        var query = _entityManager.EntityQueryEnumerator<SmesComponent, BatteryComponent>();
        while (query.MoveNext(out var uid, out _, out var battery))
        {
            if (!station.IsOnStation(uid))
                continue;

            var recharger = _entityManager.EnsureComponent<BatterySelfRechargerComponent>(uid);
            recharger.AutoRechargeRate = battery.MaxCharge;
            recharger.AutoRechargePauseTime = TimeSpan.Zero;
            recharger.NextAutoRecharge = null;
            _entityManager.Dirty(uid, recharger);

            batterySystem.SetCharge((uid, battery), battery.MaxCharge);
            batterySystem.RefreshChargeRate((uid, battery));
        }

        var chat = _entityManager.System<ChatSystem>();
        chat.DispatchGlobalAnnouncement(
            Loc.GetString("ui-vote-smes-success"),
            sender: Loc.GetString("central-command-sender"),
            colorOverride: Color.Blue);
    }
}

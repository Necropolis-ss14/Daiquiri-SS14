using System;
using System.Collections.Generic;
using Content.Shared._Starlight.Playtime;
using Content.Shared.Preferences;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Starlight.Abstract.Conditions;

public sealed partial class ServerPlaytimeRequirement : BaseRequirement
{
    [Dependency] public IServerPlaytimeManager _playtime = default!;

    [DataField(required: true)]
    public TimeSpan Time = TimeSpan.Zero;

    public override bool Check(IEntityManager entManager, ICommonSession? player, IPrototypeManager protoManager,
        HumanoidCharacterProfile? profile, IReadOnlyDictionary<string, TimeSpan>? playTimes, out FormattedMessage reason)
    {
        var hours = (int) Time.TotalHours;
        var lastTwo = hours % 100;
        var lastOne = hours % 10;
        var form = lastOne == 1 && lastTwo != 11
            ? "час"
            : lastOne >= 2 && lastOne <= 4 && (lastTwo < 12 || lastTwo > 14)
                ? "часа"
                : "часов";

        reason = FormattedMessage.FromUnformatted(
            Loc.GetString("requirements-server-playtime", ("hours", hours), ("form", form)));

        if (_playtime is null)
        {
            IoCManager.InjectDependencies(this);
            if (_playtime is null)
                return false;
        }

        return player != null && _playtime.GetOverallPlaytime(player) >= Time;
    }
}
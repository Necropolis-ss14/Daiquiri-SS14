using System;
using System.Collections.Generic;
using Content.Shared._Starlight.Admin;
using Content.Shared.Administration;
using Content.Shared.Preferences;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Starlight.Abstract.Conditions;

public sealed partial class AdminFlagRequirement : BaseRequirement
{
    [Dependency] public IServerAdminManager _admins = default!;

    [DataField(required: true)]
    public AdminFlags Flag;

    public override bool Check(IEntityManager entManager, ICommonSession? player, IPrototypeManager protoManager,
        HumanoidCharacterProfile? profile, IReadOnlyDictionary<string, TimeSpan>? playTimes, out FormattedMessage reason)
    {
        reason = FormattedMessage.FromUnformatted(Loc.GetString("requirements-admin-flag"));

        if (_admins is null)
        {
            IoCManager.InjectDependencies(this);
            if (_admins is null)
                return false;
        }

        return player != null && _admins.HasFlag(player, Flag);
    }
}
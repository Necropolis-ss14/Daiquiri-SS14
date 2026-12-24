using System;
using System.Collections.Generic;
using Content.Shared._NullLink;
using Content.Shared._Starlight.Admin;
using Content.Shared.Administration;
using Content.Shared.Preferences;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Starlight.Abstract.Conditions;

public sealed partial class MentorRequirement : BaseRequirement
{
    [Dependency] public ISharedNullLinkPlayerRolesReqManager _roles = default!;
    [Dependency] public IServerAdminManager _admins = default!;

    public override bool Check(IEntityManager entManager, ICommonSession? player, IPrototypeManager protoManager,
        HumanoidCharacterProfile? profile, IReadOnlyDictionary<string, TimeSpan>? playTimes, out FormattedMessage reason)
    {
        reason = FormattedMessage.FromUnformatted(Loc.GetString("requirements-mentor"));

        if (_roles is null || _admins is null)
        {
            IoCManager.InjectDependencies(this);
            if (_roles is null || _admins is null)
                return false;
        }

        // Daiquiri
        return player != null && (_roles.IsMentor(player) || _admins.HasFlag(player, AdminFlags.Adminhelp));
    }
}
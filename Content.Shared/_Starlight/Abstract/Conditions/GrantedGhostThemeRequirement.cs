using System;
using System.Collections.Generic;
using Content.Shared._Starlight.GhostTheme;
using Content.Shared.Preferences;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Starlight.Abstract.Conditions;

public sealed partial class GrantedGhostThemeRequirement : BaseRequirement
{
    [Dependency] public IGhostThemeGrantManager _grants = default!;

    [DataField(required: true)]
    public string Theme = string.Empty;

    public override bool Check(IEntityManager entManager, ICommonSession? player, IPrototypeManager protoManager,
        HumanoidCharacterProfile? profile, IReadOnlyDictionary<string, TimeSpan>? playTimes, out FormattedMessage reason)
    {
        reason = FormattedMessage.FromUnformatted(Loc.GetString("requirements-granted-ghost-theme"));

        if (_grants is null)
        {
            IoCManager.InjectDependencies(this);
            if (_grants is null)
                return false;
        }

        return player != null && _grants.HasGrant(player.UserId, Theme);
    }
}
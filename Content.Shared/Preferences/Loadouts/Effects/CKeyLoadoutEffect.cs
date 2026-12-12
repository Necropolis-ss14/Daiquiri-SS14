using System;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Shared.Preferences.Loadouts.Effects;

public sealed partial class CKeyLoadoutEffect : LoadoutEffect
{
    [DataField("ckey", required: true)]
    public string CKey = string.Empty;

    public bool Matches(ICommonSession? session)
    {
        return session != null && string.Equals(session.Name, CKey, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Validate(HumanoidCharacterProfile profile, RoleLoadout loadout, ICommonSession? session,
        IDependencyCollection collection, out FormattedMessage reason)
    {
        reason = FormattedMessage.FromUnformatted(Loc.GetString("loadout-ckey-exclusive"));
        return Matches(session);
    }

    public static bool IsVisibleFor(LoadoutPrototype prototype, ICommonSession? session)
    {
        foreach (var effect in prototype.Effects)
        {
            if (effect is CKeyLoadoutEffect ckey && !ckey.Matches(session))
                return false;
        }

        return true;
    }
}
using System.Collections.Generic;
using System.Linq;
using Content.Shared.NullLink.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Shared._NullLink;

public abstract partial class SharedPlayerRolesReqManager : ISharedNullLinkPlayerRolesReqManager
{
    [Dependency] protected IPrototypeManager _proto = default!;
    [Dependency] protected IConfigurationManager _cfg = default!;

    public void Initialize()
    {
        _cfg.OnValueChanged(NullLinkCCVars.RoleReqWithAccessToAllRoles, UpdateAllRoles, true);
        _cfg.OnValueChanged(NullLinkCCVars.RoleReqMentors, UpdateMentors, true);
        _cfg.OnValueChanged(NullLinkCCVars.RoleReqPeacefulBypass, UpdateRoleReqPeacefulBypass, true);
        _cfg.OnValueChanged(NullLinkCCVars.DonationTier1, _ => UpdateDonationAllAccess(), true);
        _cfg.OnValueChanged(NullLinkCCVars.DonationTier2, _ => UpdateDonationAllAccess(), true);
    }

    private void UpdateAllRoles(string obj)
    {
        if (_proto.TryIndex<RoleRequirementPrototype>(obj, out var allRoles))
            AllRoles = allRoles;
    }

    private void UpdateMentors(string obj)
    {
        if (!_proto.TryIndex<RoleRequirementPrototype>(obj, out var mentorReq))
            return;
        _mentorReq = mentorReq;
    }

    private void UpdateRoleReqPeacefulBypass(string obj)
    {
        if (!_proto.TryIndex<RoleRequirementPrototype>(obj, out var peacefulBypass))
            return;
        _peacefulBypass = peacefulBypass;
    }

    protected ulong[] DonationAllAccessRoles = [];

    private void UpdateDonationAllAccess()
    {
        var roles = new List<ulong>();
        AddDonationRole(NullLinkCCVars.DonationTier1, roles);
        AddDonationRole(NullLinkCCVars.DonationTier2, roles);
        DonationAllAccessRoles = [.. roles];
    }

    private void AddDonationRole(CVarDef<string> cvar, List<ulong> roles)
    {
        var value = _cfg.GetCVar(cvar);
        if (string.IsNullOrWhiteSpace(value))
            return;

        var parts = value.Split('|');
        if (parts.Length < 2 || !ulong.TryParse(parts[1].Trim(), out var role))
            return;

        roles.Add(role);
    }

    // --- ---

    protected RoleRequirementPrototype? _peacefulBypass;
    public abstract bool IsPeacefulBypass(EntityUid uid);

    // --- ---

    protected RoleRequirementPrototype? _mentorReq;
    public abstract bool IsMentor(EntityUid uid);
    public abstract bool IsMentor(ICommonSession session);

    // --- ---

    protected RoleRequirementPrototype? AllRoles;
    public abstract bool IsAllRolesAvailable(EntityUid uid);

    public abstract bool IsAllRolesAvailable(ICommonSession session);

    // --- ---

    public abstract bool IsAnyRole(ICommonSession session, ulong[] roles);
}

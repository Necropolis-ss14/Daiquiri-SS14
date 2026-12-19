using Robust.Shared.Configuration;

namespace Content.Shared._Starlight.CCVar;

public sealed partial class StarlightCCVars
{
    public static readonly CVarDef<bool> ConnRateLimitEnabled =
        CVarDef.Create("starlight.conn_ratelimit.enabled", true, CVar.SERVERONLY);

    public static readonly CVarDef<int> ConnRateLimitPerIpCount =
        CVarDef.Create("starlight.conn_ratelimit.per_ip_count", 8, CVar.SERVERONLY);

    public static readonly CVarDef<int> ConnRateLimitPerIpSeconds =
        CVarDef.Create("starlight.conn_ratelimit.per_ip_seconds", 60, CVar.SERVERONLY);

    public static readonly CVarDef<int> ConnRateLimitPerUserCount =
        CVarDef.Create("starlight.conn_ratelimit.per_user_count", 10, CVar.SERVERONLY);

    public static readonly CVarDef<int> ConnRateLimitPerUserSeconds =
        CVarDef.Create("starlight.conn_ratelimit.per_user_seconds", 60, CVar.SERVERONLY);

    public static readonly CVarDef<int> ConnRateLimitGlobalCount =
        CVarDef.Create("starlight.conn_ratelimit.global_count", 120, CVar.SERVERONLY);

    public static readonly CVarDef<int> ConnRateLimitGlobalSeconds =
        CVarDef.Create("starlight.conn_ratelimit.global_seconds", 10, CVar.SERVERONLY);
}

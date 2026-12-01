using Content.Shared._Starlight.Glass;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.Glass;

/// <summary>
/// Sends the liquid glass prompt event to players (see glassshow command).
/// </summary>
public sealed partial class GlassPromptServerSystem : EntitySystem
{
    public void ShowPromptTo(ICommonSession session)
    {
        RaiseNetworkEvent(new GlassPromptShowEvent(), session.Channel);
    }
}

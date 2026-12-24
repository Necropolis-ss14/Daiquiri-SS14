using Robust.Shared.GameObjects;

namespace Content.Shared._Daiquiri.BanHammer;

[RegisterComponent]
public sealed partial class BanHammerComponent : Component
{
    [DataField]
    public TimeSpan BanDuration = TimeSpan.Zero;

    [DataField]
    public int Level = 1;
}
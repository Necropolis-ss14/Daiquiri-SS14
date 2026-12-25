using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

// метка босса: его шмот не снять, система вешает Unremoveable на всё надетое
// (кроме маски-паразита — её кидают)
[RegisterComponent, NetworkedComponent]
public sealed partial class BossUnremovableGearComponent : Component
{
    // уже прошлись по шмоту. надо т.к. лоадаут набивает слоты после MapInit
    [ViewVariables]
    public bool Applied;
}

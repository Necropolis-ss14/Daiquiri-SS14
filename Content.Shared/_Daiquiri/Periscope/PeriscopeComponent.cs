namespace Content.Shared._Daiquiri.Periscope;

[RegisterComponent]
public sealed partial class PeriscopeComponent : Component
{
    [ViewVariables]
    public Dictionary<EntityUid, EntityUid?> Viewers = new();
}
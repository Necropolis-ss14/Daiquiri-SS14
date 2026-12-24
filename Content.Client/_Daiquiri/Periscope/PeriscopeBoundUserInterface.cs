using Content.Client._Daiquiri.Periscope.UI;
using Content.Client._Starlight.UserInterface;
using Content.Shared._Daiquiri.Periscope;
using JetBrains.Annotations;

namespace Content.Client._Daiquiri.Periscope;

[UsedImplicitly]
public sealed partial class PeriscopeBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private PeriscopeWindow? _window;

    public PeriscopeBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();
        _window = this.CreatePopOutableWindow<PeriscopeWindow>(EntMan);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not PeriscopeBoundUserInterfaceState cState)
            return;

        _window?.SetCamera(cState.Camera);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _window?.DisposePopOut();
    }
}
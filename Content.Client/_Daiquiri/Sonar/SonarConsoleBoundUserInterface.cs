using Content.Client._Daiquiri.Sonar.UI;
using Content.Client._Starlight.UserInterface;
using Content.Shared._Daiquiri.Sonar;
using JetBrains.Annotations;

namespace Content.Client._Daiquiri.Sonar;

[UsedImplicitly]
public sealed partial class SonarConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private SonarConsoleWindow? _window;

    public SonarConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();
        _window = this.CreatePopOutableWindow<SonarConsoleWindow>(EntMan);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is not SonarBoundUserInterfaceState cState)
            return;

        _window?.UpdateState(cState.State);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _window?.DisposePopOut();
    }
}

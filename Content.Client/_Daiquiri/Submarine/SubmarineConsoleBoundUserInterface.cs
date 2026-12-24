using Content.Client._Daiquiri.Submarine.UI;
using Content.Client._Starlight.UserInterface;
using Content.Shared._Daiquiri.Submarine;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Events;
using JetBrains.Annotations;

namespace Content.Client._Daiquiri.Submarine;

[UsedImplicitly]
public sealed partial class SubmarineConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private SubmarineConsoleWindow? _window;

    public SubmarineConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();
        _window = this.CreatePopOutableWindow<SubmarineConsoleWindow>(EntMan);
        _window.DockRequest += OnDockRequest;
        _window.UndockRequest += OnUndockRequest;
        _window.SpeedChanged += OnSpeedChanged;
    }

    private void OnSpeedChanged(float speed)
    {
        SendMessage(new SubmarineSetSpeedMessage
        {
            Speed = speed,
        });
    }

    private void OnUndockRequest(NetEntity entity)
    {
        SendMessage(new UndockRequestMessage
        {
            DockEntity = entity,
        });
    }

    private void OnDockRequest(NetEntity entity, NetEntity target)
    {
        SendMessage(new DockRequestMessage
        {
            DockEntity = entity,
            TargetDockEntity = target,
        });
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is not ShuttleBoundUserInterfaceState cState)
            return;

        _window?.UpdateState(Owner, cState);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _window?.DisposePopOut();
    }
}

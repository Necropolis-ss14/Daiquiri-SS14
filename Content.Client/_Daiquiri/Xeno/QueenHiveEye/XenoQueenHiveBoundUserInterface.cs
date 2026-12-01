using Content.Client._Starlight;
using Content.Client._Starlight.Computers.RemoteEye;
using Content.Shared._Daiquiri.Xeno.QueenHiveEye.UI;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Shared.Localization;

namespace Content.Client._Daiquiri.Xeno.QueenHiveEye;

[UsedImplicitly]
public sealed class XenoQueenHiveBoundUserInterface : BoundUserInterface
{
    private RemoteEyeConsoleWindow? _window;

    public XenoQueenHiveBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = new RemoteEyeConsoleWindow();
        _window.OnClose += Close;
        _window.Title = Loc.GetString("xeno-queen-hive-window-title");
        _window.StationsButton.Visible = false;
        _window.BeaconsButton.Visible = false;
        _window.Stations.Visible = false;
        _window.Beacons.Visible = true;

        Update(State);
        _window.OpenCentered();
    }

    protected override void UpdateState(BoundUserInterfaceState? state)
    {
        Update(state);
    }

    private void Update(BoundUserInterfaceState? state)
    {
        if (_window == null)
            return;

        _window.Beacons.DisposeAllChildren();

        if (state is not XenoQueenHiveBuiState hiveState)
            return;

        foreach (var entry in hiveState.Entries)
        {
            var control = new ChoiceControl();
            control.Set(entry.Name, null);

            var target = entry.Entity;
            control.Button.OnPressed += _ =>
            {
                SendMessage(new XenoQueenHiveChosenBuiMsg { Target = target });
                Close();
            };

            _window.Beacons.AddChild(control);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _window?.Dispose();
    }
}
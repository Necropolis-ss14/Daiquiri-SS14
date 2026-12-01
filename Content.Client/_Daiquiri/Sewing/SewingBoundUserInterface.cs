using Content.Client._Daiquiri.Sewing.UI;
using Content.Shared._Daiquiri.Sewing;
using Robust.Client.UserInterface;

namespace Content.Client._Daiquiri.Sewing;

public sealed class SewingBoundUserInterface : BoundUserInterface
{
    private SewingWindow? _window;

    public SewingBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<SewingWindow>();
        _window.OnCraft += recipeId => SendMessage(new SewingCraftMessage(recipeId));
        _window.OpenCentered();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is SewingState sewing)
            _window?.UpdateState(sewing);
    }
}

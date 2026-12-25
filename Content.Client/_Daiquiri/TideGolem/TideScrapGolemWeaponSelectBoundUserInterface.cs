using System.Collections.Generic;
using Content.Shared._Daiquiri.TideGolem;
using Robust.Client.UserInterface;

namespace Content.Client._Daiquiri.TideGolem;

public sealed class TideScrapGolemWeaponSelectBoundUserInterface : BoundUserInterface
{
    private TideScrapGolemWeaponSelectWindow? _window;

    public TideScrapGolemWeaponSelectBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<TideScrapGolemWeaponSelectWindow>();
        _window.OnSelectionChanged += selected =>
        {
            SendMessage(new TideScrapGolemSelectWeaponsMessage { Selected = selected });
        };
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is TideScrapGolemWeaponSelectState weaponState)
            _window?.UpdateState(weaponState);
    }
}

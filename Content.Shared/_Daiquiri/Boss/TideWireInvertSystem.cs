using Content.Shared.Movement.Systems;

namespace Content.Shared._Daiquiri.Boss;

public sealed partial class TideWireInvertSystem : EntitySystem
{
    [Dependency] private MovementSpeedModifierSystem _moveSpeed = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TideWireInvertComponent, ComponentStartup>(OnRefresh);
        SubscribeLocalEvent<TideWireInvertComponent, ComponentShutdown>(OnRefresh);
    }

    private void OnRefresh<T>(Entity<TideWireInvertComponent> ent, ref T args)
    {
        _moveSpeed.RefreshMovementSpeedModifiers(ent.Owner);
    }
}
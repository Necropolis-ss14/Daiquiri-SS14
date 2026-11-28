using Content.Shared._Daiquiri.Xeno.Heart;
using Content.Shared._Daiquiri.Xeno.Plasma;
using Content.Shared._Starlight.Medical.Body.Events;
using Content.Shared.Actions;

namespace Content.Server._Daiquiri.Xeno.Heart;

public sealed partial class XenoHeartSystem : EntitySystem
{
    [Dependency] private readonly SharedActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<XenoHeartComponent, OrganAddedToBodyEvent>(OnAddedToBody);
        SubscribeLocalEvent<XenoHeartComponent, OrganRemovedFromBodyEvent>(OnRemovedFromBody);
    }

    private void OnAddedToBody(Entity<XenoHeartComponent> heart, ref OrganAddedToBodyEvent args)
    {
        var vessel = EnsureComp<PlasmaVesselComponent>(args.Body);
        vessel.Plasma = heart.Comp.Plasma;
        vessel.MaxPlasma = heart.Comp.MaxPlasma;

        heart.Comp.ActionEntity ??= _actions.AddAction(args.Body, heart.Comp.PlasmaAction);
    }

    private void OnRemovedFromBody(Entity<XenoHeartComponent> heart, ref OrganRemovedFromBodyEvent args)
    {
        if (heart.Comp.ActionEntity is { } action)
        {
            _actions.RemoveAction((args.OldBody, null), action);
            heart.Comp.ActionEntity = null;
        }

        RemComp<PlasmaVesselComponent>(args.OldBody);
    }
}

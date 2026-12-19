// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.GameObjects;
using Content.Shared._Daiquiri.Harpy.Flight;
using Content.Shared._Daiquiri.Harpy.Flight.Events;
using Content.Client._Daiquiri.Harpy.Flight.Components;

namespace Content.Client._Daiquiri.Harpy.Flight;
public sealed class FlightSystem : SharedFlightSystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ToggleFlightVisualsEvent>(OnToggleFlightVisuals); // We need this crap because standingsys only raises shit on server lmao
        SubscribeLocalEvent<FlightComponent, FlightEvent>(OnFlight);
    }

    private void OnToggleFlightVisuals(ToggleFlightVisualsEvent args)
    {
        if (!TryGetEntity(args.Uid, out var uid)
            || !TryComp<FlightComponent>(uid, out var flight))
            return;

        HandleFlightToggle(uid.Value, flight, args.IsFlying, args.IsAnimated);
    }

    private void OnFlight(EntityUid uid, FlightComponent component, FlightEvent args) =>
        HandleFlightToggle(uid, component, args.IsFlying, component.IsAnimated);

    private void HandleFlightToggle(EntityUid uid,
        FlightComponent component,
        bool isFlying,
        bool isAnimated)
    {
        if (!isFlying)
        {
            if (HasComp<FlightVisualsComponent>(uid))
                RemComp<FlightVisualsComponent>(uid);
            return;
        }

        if (!isAnimated
            || !TryComp<SpriteComponent>(uid, out _)
            || component.AnimationKey == "default"
            || HasComp<FlightVisualsComponent>(uid))
            return;

        var comp = new FlightVisualsComponent
        {
            AnimateLayer = component.IsLayerAnimated,
            AnimationKey = component.AnimationKey,
            Multiplier = component.ShaderMultiplier,
            Offset = component.ShaderOffset,
            Speed = component.ShaderSpeed,
            TargetLayer = component.Layer,
        };
        AddComp(uid, comp);
    }
}

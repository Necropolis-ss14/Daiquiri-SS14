using System.Linq;
using Content.Server.DeviceLinking.Systems;
using Content.Shared._Daiquiri.Periscope;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.Periscope;

public sealed partial class PeriscopeSystem : EntitySystem
{
    [Dependency] private DeviceLinkSystem _deviceLink = default!;
    [Dependency] private ViewSubscriberSystem _viewSubscribers = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PeriscopeComponent, BoundUIOpenedEvent>(OnOpened);
        SubscribeLocalEvent<PeriscopeComponent, BoundUIClosedEvent>(OnClosed);
        SubscribeLocalEvent<PeriscopeComponent, NewLinkEvent>(OnNewLink);
        SubscribeLocalEvent<PeriscopeComponent, PortDisconnectedEvent>(OnDisconnected);
        SubscribeLocalEvent<PeriscopeComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnOpened(Entity<PeriscopeComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (args.UiKey is not PeriscopeUiKey.Key)
            return;

        var camera = FindCamera(ent.Owner);
        ent.Comp.Viewers[args.Actor] = camera;

        if (camera is { } cam && _playerManager.TryGetSessionByEntity(args.Actor, out var session))
            _viewSubscribers.AddViewSubscriber(cam, session);

        SendState(ent.Owner, camera);
    }

    private void OnClosed(Entity<PeriscopeComponent> ent, ref BoundUIClosedEvent args)
    {
        if (args.UiKey is not PeriscopeUiKey.Key)
            return;

        if (!ent.Comp.Viewers.Remove(args.Actor, out var camera))
            return;

        if (camera is { } cam && _playerManager.TryGetSessionByEntity(args.Actor, out var session))
            _viewSubscribers.RemoveViewSubscriber(cam, session);
    }

    private void OnNewLink(Entity<PeriscopeComponent> ent, ref NewLinkEvent args)
    {
        if (args.Sink != ent.Owner)
            return;

        Refresh(ent);
    }

    private void OnDisconnected(Entity<PeriscopeComponent> ent, ref PortDisconnectedEvent args)
    {
        if (args.Sink != ent.Owner)
            return;

        Refresh(ent);
    }

    private void OnShutdown(Entity<PeriscopeComponent> ent, ref ComponentShutdown args)
    {
        foreach (var (actor, camera) in ent.Comp.Viewers)
        {
            if (camera is { } cam && _playerManager.TryGetSessionByEntity(actor, out var session))
                _viewSubscribers.RemoveViewSubscriber(cam, session);
        }

        ent.Comp.Viewers.Clear();
    }

    private void Refresh(Entity<PeriscopeComponent> ent)
    {
        var camera = FindCamera(ent.Owner);
        var actors = ent.Comp.Viewers.Keys.ToArray();

        foreach (var actor in actors)
        {
            if (!_playerManager.TryGetSessionByEntity(actor, out var session))
                continue;

            if (ent.Comp.Viewers[actor] is { } oldCamera)
                _viewSubscribers.RemoveViewSubscriber(oldCamera, session);

            if (camera is { } newCamera)
                _viewSubscribers.AddViewSubscriber(newCamera, session);

            ent.Comp.Viewers[actor] = camera;
        }

        SendState(ent.Owner, camera);
    }

    private EntityUid? FindCamera(EntityUid periscope)
    {
        var query = AllEntityQuery<DeviceLinkSourceComponent, UnderwaterCameraComponent>();

        while (query.MoveNext(out var sourceUid, out var source, out _))
        {
            if (_deviceLink.GetLinks(sourceUid, periscope, source).Count > 0)
                return sourceUid;
        }

        return null;
    }

    private void SendState(EntityUid periscope, EntityUid? camera)
    {
        if (!_ui.HasUi(periscope, PeriscopeUiKey.Key))
            return;

        _ui.SetUiState(periscope,
            PeriscopeUiKey.Key,
            new PeriscopeBoundUserInterfaceState(camera is { } cam ? GetNetEntity(cam) : null));
    }
}
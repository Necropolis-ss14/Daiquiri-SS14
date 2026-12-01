using Content.Shared._Daiquiri.Xeno.QueenHiveEye;
using Content.Shared._Daiquiri.Xeno.QueenHiveEye.UI;
using Content.Shared._Starlight.Antags.Xeno.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Silicons.StationAi;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;

namespace Content.Server._Daiquiri.Xeno.QueenHiveEye;

public sealed partial class XenoQueenHiveVisionSystem : EntitySystem
{
    [Dependency] private SharedEyeSystem _eye = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedMoverController _mover = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<XenoQueenHiveVisionEvent>(OnVisionAction);
        SubscribeLocalEvent<XenoQueenHiveVisionComponent, GetVisMaskEvent>(OnGetVisMask);
        Subs.BuiEvents<XenoQueenHiveVisionComponent>(XenoQueenHiveUiKey.Key,
            subs => subs.Event<XenoQueenHiveChosenBuiMsg>(OnXenoChosen));
    }

    private void OnVisionAction(XenoQueenHiveVisionEvent args)
    {
        var queen = args.Performer;

        TryComp<ActorComponent>(queen, out var actor);

        if (TryComp<XenoQueenHiveVisionComponent>(queen, out var vision))
        {
            Stop(queen, vision, actor?.PlayerSession);
            args.Handled = true;
            return;
        }

        vision = EnsureComp<XenoQueenHiveVisionComponent>(queen);
        vision.Eye = SpawnAtPosition("XenoQueenEye", Transform(queen).Coordinates);

        SetupRemoteView(queen, vision);

        if (actor != null)
            _ui.OpenUi(queen, XenoQueenHiveUiKey.Key, actor.PlayerSession);

        UpdateUi(queen, vision);
        args.Handled = true;
    }

    private void OnXenoChosen(Entity<XenoQueenHiveVisionComponent> queen, ref XenoQueenHiveChosenBuiMsg args)
    {
        var target = GetEntity(args.Target);
        var coordinates = target.IsValid()
            ? Transform(target).Coordinates
            : Transform(queen).Coordinates;

        var oldEye = queen.Comp.Eye;
        var eye = SpawnAtPosition("XenoQueenEye", coordinates);
        queen.Comp.Eye = eye;

        SetupRemoteView(queen, queen.Comp);

        if (oldEye is { } old)
            QueueDel(old);
    }

    private void SetupRemoteView(EntityUid queen, XenoQueenHiveVisionComponent vision)
    {
        if (vision.Eye is not { } eye)
            return;

        _eye.RefreshVisibilityMask(queen);
        _eye.SetTarget(queen, eye);
        _eye.SetDrawFov(queen, false);

        if (TryComp<StationAiOverlayComponent>(eye, out var eyeOverlay))
        {
            var overlay = EnsureComp<StationAiOverlayComponent>(queen);
            overlay.AllowCrossGrid = eyeOverlay.AllowCrossGrid;
            overlay.Alfa = eyeOverlay.Alfa;
            Dirty(queen, overlay);
        }

        _mover.SetRelay(queen, eye);
        _mover.ResetCamera(queen);

        if (TryComp<InputMoverComponent>(queen, out var mover))
        {
            mover.CanMove = true;
            Dirty(queen, mover);
        }
    }

    private void OnGetVisMask(Entity<XenoQueenHiveVisionComponent> queen, ref GetVisMaskEvent args)
    {
        if (queen.Comp.Eye is not { } eye || !TryComp<VisibilityComponent>(eye, out var visibility))
            return;

        args.VisibilityMask |= visibility.Layer;
    }

    private void UpdateUi(EntityUid queen, XenoQueenHiveVisionComponent vision)
    {
        var entries = new List<XenoCameraEntry>();
        var queenMap = Transform(queen).MapID;

        var query = EntityQueryEnumerator<XenoComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out _, out var mobState))
        {
            if (uid == queen || !_mobState.IsAlive(uid, mobState))
                continue;

            if (Transform(uid).MapID != queenMap)
                continue;

            entries.Add(new XenoCameraEntry(GetNetEntity(uid), Name(uid)));
        }

        _ui.SetUiState(queen, XenoQueenHiveUiKey.Key, new XenoQueenHiveBuiState { Entries = entries });
    }

    private void Stop(EntityUid queen, XenoQueenHiveVisionComponent vision, ICommonSession? session)
    {
        var eye = vision.Eye;
        vision.Eye = null;

        _eye.SetTarget(queen, null);
        _eye.SetDrawFov(queen, true);
        _eye.RefreshVisibilityMask(queen);

        RemComp<StationAiOverlayComponent>(queen);
        RemComp<RelayInputMoverComponent>(queen);

        if (eye is { } eyeUid)
            QueueDel(eyeUid);

        _mover.ResetCamera(queen);

        if (session != null)
            _ui.CloseUi(queen, XenoQueenHiveUiKey.Key, session);

        RemCompDeferred<XenoQueenHiveVisionComponent>(queen);
    }
}
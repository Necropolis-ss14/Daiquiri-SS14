using System.Numerics;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Projectiles;
using Content.Shared.Throwing;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Shared._Daiquiri.Boss;

// обрабатывает «эпичный возврат» метательного оружия босса (ReturnableProjectileComponent):
// как только оружие во что-то воткнулось или упало, оно срывается с места, проходит сквозь
// стены и мчит через всю карту прямо в руки владельца
public sealed partial class ReturnableProjectileSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private INetManager _net = default!;

    // эпичный «вжух» при старте возврата и звонкий перехват в руку
    private static readonly SoundSpecifier ReturnStartSound =
        new SoundPathSpecifier("/Audio/Misc/woosh.ogg");

    private static readonly SoundSpecifier ReturnCatchSound =
        new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ReturnableProjectileComponent, ThrownEvent>(OnThrown);
        SubscribeLocalEvent<ReturnableProjectileComponent, ThrowDoHitEvent>(OnHit);
        SubscribeLocalEvent<ReturnableProjectileComponent, StopThrowEvent>(OnStopThrow);
    }

    private void OnThrown(Entity<ReturnableProjectileComponent> ent, ref ThrownEvent args)
    {
        // запоминаем кто бросил — к нему оружие и вернётся. сбрасываем состояние броска
        if (args.User is { } user)
        {
            ent.Comp.ReturnTo = user;
            Dirty(ent.Owner, ent.Comp);
        }

        ent.Comp.Hits = 0;
        ent.Comp.Returning = false;
    }

    private void OnHit(Entity<ReturnableProjectileComponent> ent, ref ThrowDoHitEvent args)
    {
        if (ent.Comp.Returning)
            return;

        // считаем ток попадания по живым — воткнуться в стену не считается
        if (!_mobState.IsAlive(args.Target))
            return;

        ent.Comp.Hits++;
    }

    private void OnStopThrow(Entity<ReturnableProjectileComponent> ent, ref StopThrowEvent args)
    {
        // бросок завершён (втыкание/падение) — возвращаем. запуск откладываем на кадр,
        // чтоб система втыкания успела завершиться и не передёрнула родителя предмета
        if (!ent.Comp.Returning)
            ent.Comp.Hits = Math.Max(ent.Comp.Hits, ent.Comp.HitsToReturn);
    }

    private void StartReturning(Entity<ReturnableProjectileComponent> ent)
    {
        if (ent.Comp.ReturnTo is not { } owner || !Exists(owner) || TerminatingOrDeleted(owner))
            return;

        ent.Comp.Returning = true;
        ent.Comp.Hits = 0;
        Dirty(ent.Owner, ent.Comp);

        var xform = Transform(ent.Owner);

        // выдираем оружие из того, в кого оно воткнулось
        DetachFromEmbed(ent.Owner);

        // отвязываем от цели и переносим в мировые координаты, чтоб полётом рулить напрямую
        _transform.AttachToGridOrMap(ent.Owner, xform);

        // сквозь стены: выключаем коллайдер, чтоб ничто не тормозило бросок
        _physics.SetCanCollide(ent.Owner, false);
        _physics.SetBodyType(ent.Owner, BodyType.Dynamic);

        _audio.PlayPvs(ReturnStartSound, ent.Owner);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // возвратом рулит только сервер — он авторитетен по физике
        if (!_net.IsServer)
            return;

        var query = EntityQueryEnumerator<ReturnableProjectileComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            // запуск возврата (по попаданию или концу броска) откладываем на кадр,
            // чтоб отработала система втыкания — тогда выдёргивание пройдёт корректно
            if (!comp.Returning)
            {
                if (comp.Hits >= comp.HitsToReturn)
                    StartReturning((uid, comp));

                continue;
            }

            if (comp.ReturnTo is not { } owner || !Exists(owner) || TerminatingOrDeleted(owner))
            {
                comp.Returning = false;
                _physics.SetCanCollide(uid, true);
                continue;
            }

            var entMap = _transform.GetMapCoordinates(uid, xform);
            var ownerMap = _transform.GetMapCoordinates(owner);

            // владелец на другой карте — вернуть не можем, «оживляем» предмет и выходим
            if (ownerMap.MapId != entMap.MapId)
            {
                comp.Returning = false;
                _physics.SetCanCollide(uid, true);
                continue;
            }

            var toOwner = ownerMap.Position - entMap.Position;

            // долетели — в руки владельцу
            if (toOwner.Length() <= comp.PickupRange)
            {
                _hands.TryPickupAnyHand(owner, uid, checkActionBlocker: false);
                comp.Returning = false;
                comp.Hits = 0;
                _physics.SetCanCollide(uid, true);
                _audio.PlayPvs(ReturnCatchSound, uid);
                continue;
            }

            // сквозь стену к владельцу: каждый кадр гоним предмет строго на него
            DetachFromEmbed(uid);
            _physics.SetCanCollide(uid, false);
            _physics.SetBodyType(uid, BodyType.Dynamic);
            var dir = Vector2.Normalize(toOwner);
            _physics.SetLinearVelocity(uid, dir * comp.ReturnSpeed);
            _physics.SetAngularVelocity(uid, 0f);
        }
    }

    private void DetachFromEmbed(EntityUid uid)
    {
        if (!TryComp<EmbeddableProjectileComponent>(uid, out var embed) || embed.EmbeddedIntoUid is not { } embedTarget)
            return;

        if (TryComp<EmbeddedContainerComponent>(embedTarget, out var container))
        {
            container.EmbeddedObjects.Remove(uid);
            Dirty(embedTarget, container);
        }

        embed.EmbeddedIntoUid = null;
        Dirty(uid, embed);
    }
}

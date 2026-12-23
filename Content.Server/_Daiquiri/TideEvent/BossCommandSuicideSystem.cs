using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Chat;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Daiquiri.Boss;

// скилл босса «приказ»: босс тычет в гуманоида, и тот должен сам с собой покончить.
// смерть не сразу, а через полоску действия: пока идёт — жертва «поднимает» оружие.
// в конце убивает себя — из пушки выстрелом, холодным ударом, без оружия насмерть голыми.
// на время полоски жертва обездвижена и сама не сорвёт; сбить могут только другие — уроном.
// на союзников (сам босс, миньоны) приказ не действует
public sealed partial class BossCommandSuicideSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedSuicideSystem _sharedSuicide = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private IRobustRandom _random = default!;

    // скок идёт полоска, прежде чем жертва себя убьёт
    private static readonly TimeSpan CommandDelay = TimeSpan.FromSeconds(2.5);

    // урон для «удара насмерть» без оружия
    private static readonly ProtoId<DamageTypePrototype>[] BareHandedDamageTypes = { "Blunt", "Bloodloss" };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, BossCommandSuicideActionEvent>(OnCommand);
        SubscribeLocalEvent<BossCommandSuicideDoAfterEvent>(OnCommandDoAfter);
    }

    private void OnCommand(Entity<BossMaskOwnerComponent> ent, ref BossCommandSuicideActionEvent args)
    {
        if (args.Handled)
            return;

        var boss = ent.Owner;
        var victim = args.Target;

        // приказывать можно только живому
        if (victim == boss
            || !TryComp<MobStateComponent>(victim, out var mobState)
            || _mobState.IsDead(victim, mobState))
        {
            return;
        }

        // нельзя приказать союзнику: самому боссу или его миньонам
        if (HasComp<BossMaskOwnerComponent>(victim)
            || _faction.IsEntityFriendly((boss, null), (victim, null)))
        {
            _popup.PopupEntity("Босс не станет приказывать своим.", boss, boss, PopupType.SmallCaution);
            return;
        }

        // жертва поднимает своё оружие. нет — и голыми справится
        var weapon = FindWeapon(victim);
        var hasWeapon = weapon != null;

        _popup.PopupEntity("Приказ! Ты умрёшь за меня.", victim, victim, PopupType.LargeCaution);
        _popup.PopupEntity($"Босс приказывает {Name(victim)} покончить с собой!", boss, PopupType.Medium);

        // обездвиживаем жертву на время полоски, чтоб сама не сорвала.
        // drop: false — оружие остаётся в руках и идёт на «казнь»
        _stun.TryKnockdown(victim, CommandDelay + TimeSpan.FromSeconds(0.5), drop: false);

        // полоска идёт у жертвы: она сама себя убивает
        EnsureComp<DoAfterComponent>(victim);

        var doAfter = new DoAfterArgs(EntityManager, victim, CommandDelay, new BossCommandSuicideDoAfterEvent(),
            eventTarget: victim, target: victim, used: weapon)
        {
            // важно: событие конца do-after должно быть широковещательным, иначе
            // не дойдёт до бескомпонентной подписки и смерть не сработает
            Broadcast = true,
            // жертва обездвижена и сама не сорвёт: движение, смена руки, выброс предмета
            // и невозможность взаимодействия полоску НЕ сбивают.
            // сорвать приказ могут только другие — уроном
            BreakOnMove = false,
            BreakOnDamage = true,
            NeedHand = hasWeapon,
            BreakOnHandChange = false,
            BreakOnDropItem = false,
            RequireCanInteract = false,
        };

        args.Handled = true;
        _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnCommandDoAfter(BossCommandSuicideDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        var victim = args.User;

        if (!TryComp<MobStateComponent>(victim, out var mobState) || _mobState.IsDead(victim, mobState))
            return;

        if (!TryComp<DamageableComponent>(victim, out var damageable))
            return;

        args.Handled = true;

        // юзаем оружие в руке, иначе «разбиваемся насмерть» голыми
        if (args.Used is { } weapon)
        {
            // огнестрел: выстрел себе в голову. проверяем ДО холодного, т.к. у большинства
            // пушек тоже есть MeleeWeaponComponent (удар прикладом), иначе огнестрел
            // считался бы холодным и не давал «выстрела»
            if (TryComp<GunComponent>(weapon, out var gun))
            {
                if (gun.SoundGunshot != null)
                    _audio.PlayPvs(gun.SoundGunshot, victim);

                _sharedSuicide.ApplyLethalDamage((victim, damageable), new ProtoId<DamageTypePrototype>("Piercing"));
                return;
            }

            // холодное: бьём себя его собственным уроном
            if (TryComp<MeleeWeaponComponent>(weapon, out var melee))
            {
                _sharedSuicide.ApplyLethalDamage((victim, damageable), melee.Damage);
                return;
            }
        }

        // без оружия: насмерть «голыми руками»
        var fallback = _random.Pick(BareHandedDamageTypes);
        _sharedSuicide.ApplyLethalDamage((victim, damageable), fallback);
    }

    // ищет огнестрел или холодное в руках жертвы. сперва активная рука, потом любая
    private EntityUid? FindWeapon(EntityUid victim)
    {
        if (_hands.TryGetActiveItem(victim, out var active) && IsWeapon(active.Value))
            return active;

        foreach (var held in _hands.EnumerateHeld(victim))
        {
            if (IsWeapon(held))
                return held;
        }

        return null;
    }

    private bool IsWeapon(EntityUid uid)
    {
        return HasComp<GunComponent>(uid) || HasComp<MeleeWeaponComponent>(uid);
    }
}

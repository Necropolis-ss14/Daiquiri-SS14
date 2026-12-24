using Content.Server._Daiquiri.Masks;
using Content.Shared._Daiquiri.Boss;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;

namespace Content.Server._Daiquiri.Boss;

// это чтоб шмот с босса не снять. лоадаут набивает слоты после MapInit, поэтому в Update,
// а на выданное позже ловим GotEquipped. маску-паразита не трогаем — её кидать надо
public sealed partial class BossUnremovableGearSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossUnremovableGearComponent, GotEquippedEvent>(OnEquipped);
    }

    private void OnEquipped(Entity<BossUnremovableGearComponent> ent, ref GotEquippedEvent args)
    {
        MakeUnremovable(args.Equipment);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<BossUnremovableGearComponent, InventoryComponent>();
        while (query.MoveNext(out var uid, out var gear, out var inventory))
        {
            if (gear.Applied)
                continue;

            // ждём пока лоадаут хоть один слот набьёт
            var any = false;
            var slots = _inventory.GetSlotEnumerator((uid, inventory));
            while (slots.NextItem(out var item))
            {
                any = true;
                MakeUnremovable(item);
            }

            if (any)
                gear.Applied = true;
        }
    }

    private void MakeUnremovable(EntityUid item)
    {
        // маску-паразита не трогаем: её фишка — кидок и захват носителя
        if (HasComp<BossParasiteMaskComponent>(item))
            return;

        EnsureComp<UnremoveableComponent>(item);
    }
}

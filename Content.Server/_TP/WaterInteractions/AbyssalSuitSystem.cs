using Content.Shared._TP.WaterInteractions;
using Content.Shared.Inventory.Events;

namespace Content.Server._TP.WaterInteractions;

public sealed partial class AbyssalSuitSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<AbyssalSuitComponent, GotEquippedEvent>(OnEquipped);
        SubscribeLocalEvent<AbyssalSuitComponent, GotUnequippedEvent>(OnUnequipped);
    }

    private void OnEquipped(Entity<AbyssalSuitComponent> ent, ref GotEquippedEvent args)
    {
        EnsureComp<AbyssalProtectedComponent>(args.EquipTarget);
    }

    private void OnUnequipped(Entity<AbyssalSuitComponent> ent, ref GotUnequippedEvent args)
    {
        RemComp<AbyssalProtectedComponent>(args.EquipTarget);
    }
}

using Content.Shared._Daiquiri.Genetics.Mutations;
using Content.Shared._Starlight.Reptilian.Components;
using Content.Shared.Actions;
using Robust.Shared.Serialization.Manager;

namespace Content.Shared._Starlight.Reptilian.Systems;

/// <summary>
/// Grants and removes the fire breath action. The breath itself is handled on the server.
/// </summary>
public sealed partial class FireBreathActionSystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private ISerializationManager _serialization = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MutatableComponent, MutationRemovedEvent>(OnMutationRemoved);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<FireBreathComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent, ref ent.Comp.ActionEntity, ent.Comp.Action);
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<FireBreathComponent> ent, ref ComponentShutdown args)
        => _actions.RemoveAction(ent.Owner, ent.Comp.ActionEntity);

    private void OnMutationRemoved(Entity<MutatableComponent> ent, ref MutationRemovedEvent args)
    {
        if (HasComp<FireBreathComponent>(ent))
            return;

        if (MetaData(ent).EntityPrototype is not { } prototype
            || !prototype.TryComp<FireBreathComponent>(out var innate, Factory))
            return;

        var restored = _serialization.CreateCopy(innate, notNullableOverride: true);
        AddComp(ent.Owner, restored);
    }
}

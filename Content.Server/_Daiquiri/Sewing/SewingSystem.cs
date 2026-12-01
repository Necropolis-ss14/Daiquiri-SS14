using System.Linq;
using Content.Server.Popups;
using Content.Shared._Daiquiri.Sewing;
using Content.Shared.DoAfter;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Daiquiri.Sewing;

public sealed partial class SewingSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<SewingMachineComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<SewingMachineComponent, SewingCraftMessage>(OnCraft);
        SubscribeLocalEvent<SewingMachineComponent, SewingDoAfterEvent>(OnSewingFinished);
        SubscribeLocalEvent<SewingMachineComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnUiOpened(Entity<SewingMachineComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUi(ent);
    }

    private void OnShutdown(Entity<SewingMachineComponent> ent, ref ComponentShutdown args)
    {
        ent.Comp.ActiveRecipe = null;
        ent.Comp.Crafter = null;
    }

    private void OnCraft(Entity<SewingMachineComponent> ent, ref SewingCraftMessage args)
    {
        var user = args.Actor;
        if (!user.Valid)
            return;

        if (ent.Comp.ActiveRecipe != null)
        {
            _popup.PopupEntity(Loc.GetString("sewing-machine-busy"), ent, user, PopupType.SmallCaution);
            return;
        }

        var requestedId = args.RecipeId;
        var recipe = GetAvailableRecipes(ent.Comp).FirstOrDefault(r => r.ID == requestedId);
        if (recipe == null)
            return;

        if (CountCloth(user) < recipe.Cloth)
        {
            _popup.PopupEntity(Loc.GetString("sewing-machine-no-cloth", ("amount", recipe.Cloth)), ent, user, PopupType.SmallCaution);
            return;
        }

        var duration = TimeSpan.FromSeconds(recipe.Time / Math.Max(ent.Comp.Speed, 0.01f));

        if (!_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, duration,
                new SewingDoAfterEvent { RecipeId = recipe.ID }, ent.Owner, target: user)
            {
                NeedHand = false,
                BreakOnMove = false,
                BreakOnDamage = false,
                RequireCanInteract = true,
            }))
        {
            return;
        }

        ConsumeCloth(user, recipe.Cloth);

        ent.Comp.ActiveRecipe = recipe.ID;
        ent.Comp.Crafter = user;
        ent.Comp.JobStart = _timing.CurTime;
        ent.Comp.JobEnd = _timing.CurTime + duration;

        if (ent.Comp.StartSound != null)
            _audio.PlayPvs(ent.Comp.StartSound, ent);

        UpdateUi(ent);
    }

    private void OnSewingFinished(Entity<SewingMachineComponent> ent, ref SewingDoAfterEvent args)
    {
        if (ent.Comp.ActiveRecipe != args.RecipeId)
            return;

        ent.Comp.ActiveRecipe = null;
        ent.Comp.Crafter = null;

        if (args.Cancelled)
        {
            if (_proto.TryIndex(args.RecipeId, out SewingRecipePrototype? recipe))
                RefundCloth(args.User, recipe.Cloth);

            UpdateUi(ent);
            return;
        }

        Complete(ent.Owner, ent.Comp, args.RecipeId);
    }

    private void RefundCloth(EntityUid user, int amount)
    {
        if (!user.Valid || amount <= 0)
            return;

        var stack = Spawn("MaterialCloth1", _transform.GetMoverCoordinates(user));
        _stack.SetCount(stack, amount);
    }

    private void Complete(EntityUid uid, SewingMachineComponent comp, string recipeId)
    {
        comp.ActiveRecipe = null;
        comp.Crafter = null;

        if (_proto.TryIndex<SewingRecipePrototype>(recipeId, out var recipe))
        {
            Spawn(recipe.Result, _transform.GetMoverCoordinates(uid));

            if (comp.FinishSound != null)
                _audio.PlayPvs(comp.FinishSound, uid);
        }

        if (TryComp<SewingMachineComponent>(uid, out var component))
            UpdateUi((uid, component));
    }

    private List<SewingRecipePrototype> GetAvailableRecipes(SewingMachineComponent comp)
    {
        if (comp.Recipes.Count == 0)
            return _proto.EnumeratePrototypes<SewingRecipePrototype>().ToList();

        var result = new List<SewingRecipePrototype>(comp.Recipes.Count);

        foreach (var id in comp.Recipes)
        {
            if (_proto.TryIndex(id, out SewingRecipePrototype? recipe))
                result.Add(recipe);
        }

        return result;
    }

    private void UpdateUi(Entity<SewingMachineComponent> ent)
    {
        var recipes = GetAvailableRecipes(ent.Comp);
        var entries = new List<SewingRecipeEntry>(recipes.Count);

        foreach (var recipe in recipes)
        {
            var result = _proto.Index(recipe.Result);

            entries.Add(new SewingRecipeEntry
            {
                Id = recipe.ID,
                Result = recipe.Result.Id,
                Name = result.Name,
                Description = result.Description,
                Category = recipe.Category,
                Cloth = recipe.Cloth,
                Time = recipe.Time,
            });
        }

        _ui.SetUiState(ent.Owner, SewingUiKey.Key, new SewingState
        {
            Recipes = entries,
            ActiveRecipe = ent.Comp.ActiveRecipe,
            JobStart = ent.Comp.JobStart,
            JobEnd = ent.Comp.JobEnd,
            ServerTime = _timing.CurTime,
        });
    }

    private int CountCloth(EntityUid user)
    {
        var total = 0;

        foreach (var (uid, _) in GetClothStacks(user))
        {
            if (TryComp<StackComponent>(uid, out var stack))
                total += stack.Unlimited ? 1000 : stack.Count;
        }

        return total;
    }

    private void ConsumeCloth(EntityUid user, int amount)
    {
        foreach (var (uid, count) in GetClothStacks(user))
        {
            if (amount <= 0)
                break;

            if (!TryComp<StackComponent>(uid, out var stack) || stack.Unlimited)
                continue;

            var take = Math.Min(count, amount);
            _stack.SetCount(uid, stack.Count - take, stack);
            amount -= take;
        }
    }

    private List<(EntityUid Uid, int Count)> GetClothStacks(EntityUid user)
    {
        var result = new List<(EntityUid, int)>();
        var visited = new HashSet<EntityUid> { user };
        var queue = new Queue<EntityUid>();
        queue.Enqueue(user);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (!TryComp<ContainerManagerComponent>(current, out var manager))
                continue;

            foreach (var container in _container.GetAllContainers(current, manager))
            {
                foreach (var contained in container.ContainedEntities)
                {
                    if (!visited.Add(contained))
                        continue;

                    if (TryComp<StackComponent>(contained, out var stack) &&
                        stack.StackTypeId == SewingMachineComponent.ClothStack)
                    {
                        result.Add((contained, stack.Count));
                    }
                    else
                    {
                        queue.Enqueue(contained);
                    }
                }
            }
        }

        return result;
    }
}

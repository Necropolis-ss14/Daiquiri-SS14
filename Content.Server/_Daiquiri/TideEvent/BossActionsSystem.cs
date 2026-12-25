using Content.Server._Daiquiri.Masks;
using Content.Shared.Actions;
using Robust.Shared.Prototypes;

namespace Content.Server._Daiquiri.Boss;

// выдаёт боссу (у кого есть BossMaskOwnerComponent) все его скиллы на MapInit.
// это единственное место подписки на MapInitEvent для этого компонента:
// движок запрещает дублировать одну подписку (comp + event) в разных системах
public sealed partial class BossActionsSystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;

    // весь набор скиллов босса. маска тоже юзает его, чтоб выдать их одержимому
    public static readonly EntProtoId[] BossActions =
    {
        "ActionBossThrowJunk",     // шрапнель из техтоннелей
        "ActionBossHomingBolas",   // путы техтоннелей
        "ActionBossMagnetVortex",  // магнит-вихрь
        "ActionBossSummonTiders",  // призвать грейтайдеров
        "ActionBossCommandSuicide",// приказ
        "ActionBossRaiseCorpses",  // восстание в противогазах
        "ActionBossFleshColossus", // колосс из плоти и железа
		"ActionBossFlyingSpear", // танец копья Йонду
    };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BossMaskOwnerComponent, MapInitEvent>(OnBossInit);
    }

    private void OnBossInit(Entity<BossMaskOwnerComponent> ent, ref MapInitEvent args)
    {
        foreach (var actionProto in BossActions)
        {
            EntityUid? actionId = null;
            _actions.AddAction(ent, ref actionId, actionProto);
        }
    }
}

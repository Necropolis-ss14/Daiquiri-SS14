using Content.Shared.NPC.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Daiquiri.Boss;

// метка трупа, поднятого скиллом «восстание в противогазах».
// сама метка живёт на трупе-марионетке, а таймер и вся логика — в BossRaiseCorpsesSystem
[RegisterComponent]
public sealed partial class BossCorpsePuppetComponent : Component
{
    // когда марионетка снова падает замертво
    [ViewVariables]
    public TimeSpan ExpireTime;

    // был ли у трупа HTNComponent до поднятия (чтоб потом не сломать сущность игрока)
    [ViewVariables]
    public bool HadHtn;

    // исходные фракции, которые вернём после падения
    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> OldFactions = new();

    // мы подменяли фракцию (чтоб знать, надо ли её возвращать)
    [ViewVariables]
    public bool ChangedFaction;
}

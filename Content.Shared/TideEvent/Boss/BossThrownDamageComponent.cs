using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

// вешается на любой хлам босса (магнит-вихрь, «ура, мусор!»).
// пока предмет с этим — наносит указанный урон при попадании броском
[RegisterComponent, NetworkedComponent]
public sealed partial class BossThrownDamageComponent : Component
{
    // урон при попадании
    [DataField]
    public DamageSpecifier Damage = new();
}

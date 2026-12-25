using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

// метит метательное оружие босса, которое нельзя потерять: оно неуязвимо (не ломается)
// и после броска само возвращается в руки владельцу — через всю карту, сквозь стены
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ReturnableProjectileComponent : Component
{
    // к кому возвращается оружие. обновляется в момент броска
    [DataField, AutoNetworkedField]
    public EntityUid? ReturnTo;

    // скорость возврата в тайлах/сек
    [DataField]
    public float ReturnSpeed = 20f;

    // дистанция, с которой оружие подхватывается в руки
    [DataField]
    public float PickupRange = 1.5f;

    // после скольких попаданий (в живое) запускать возврат
    [DataField]
    public int HitsToReturn = 1;

    // скок попаданий уже нанесено с текущего броска
    public int Hits;

    // активен ли сейчас возврат (чисто серверное, не сериализуется)
    public bool Returning;
}

namespace Content.Shared._Daiquiri.Boss;

// крутит параметры скилла «магнит-вихрь». вешается на босса в прототипе,
// чтоб крутить без пересборки
[RegisterComponent]
public sealed partial class BossMagnetVortexComponent : Component
{
    // вихрь активен прямо сейчас (чисто серверное)
    [ViewVariables]
    public bool Active;

    // когда вихрь даст финальный залп
    [ViewVariables]
    public TimeSpan? EndTime;

    // предметы, что вихрь держит прямо сейчас
    [ViewVariables]
    public List<EntityUid> HeldItems = new();

    // радиус, в котором вихрь хапает свободный хлам
    [DataField]
    public float Radius = 8f;

    // скок секунд хлам крутится до залпа
    [DataField]
    public float Duration = 3f;

    // радиус кольца, на котором держим хлам
    [DataField]
    public float TargetRadius = 1.6f;

    // скорость вращения хлама
    [DataField]
    public float SpinSpeed = 9f;

    // сила, с которой хлам втягивается на радиус кольца
    [DataField]
    public float PullStrength = 8f;

    // скорость финального залпа
    [DataField]
    public float ThrowSpeed = 26f;
}

// метка предмета, который крутится в вихре босса
[RegisterComponent]
public sealed partial class BossVortexItemComponent : Component
{
    // босс, вокруг которого крутится предмет
    public EntityUid Boss;
}

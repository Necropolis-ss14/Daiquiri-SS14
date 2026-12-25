namespace Content.Shared._Daiquiri.Boss;

// ставим на босса пока он «докликивает» грейтайдеров: миньоны лезут по одному
// раз в Interval сек, а не всей толпой за тик (иначе клиент ругается на пачки гуманоидов).
// само снимается когда очередь опустеет
[RegisterComponent]
public sealed partial class BossTiderSummonComponent : Component
{
    // скок миньонов ещё надо призвать
    [ViewVariables]
    public int Remaining;

    // когда звать следующего
    [ViewVariables]
    public TimeSpan NextSpawn;

    // пауза между миньонами
    [DataField]
    public float Interval = 0.15f;

    // разброс появления вокруг босса
    [DataField]
    public float SpawnRadius = 1.6f;
}

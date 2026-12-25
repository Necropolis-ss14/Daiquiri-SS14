using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Boss;

// удар «колосса»: клиент проигрывает выпад тела-руки.
// arm: 0 — левая рука, 1 — правая рука
[Serializable, NetSerializable]
public sealed class BossColossusPunchEvent : EntityEventArgs
{
    public NetEntity Boss;
    public int Arm;

    public BossColossusPunchEvent(NetEntity boss, int arm)
    {
        Boss = boss;
        Arm = arm;
    }
}

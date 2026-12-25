using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Daiquiri.Boss;

// do-after «приказа»: пока идёт полоска, жертва поднимает своё оружие и по завершении
// убивает себя им. срыв полоски (напр. движение) оставляет жертву живой
[Serializable, NetSerializable]
public sealed partial class BossCommandSuicideDoAfterEvent : SimpleDoAfterEvent
{
}

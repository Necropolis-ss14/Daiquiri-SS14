using Content.Shared.FixedPoint;

namespace Content.Shared._Daiquiri.Boss;

// «рикошет» — пассивка босса. часть входящего физурона (Blunt/Slash/Piercing) летит
// обратно в нападавшего, если он в прямой видимости и в радиусе.
// ток по урону с известным источником (стрелок/бьющий), не по урону окружения
[RegisterComponent]
public sealed partial class BossRicochetComponent : Component
{
    // доля входящего физурона, что отражается (0..1)
    [DataField]
    public float ReflectFraction = 0.6f;

    // максимум отражённого за удар (защита от ваншота с рикошетом ваншотом)
    [DataField]
    public FixedPoint2 MaxReflectPerHit = 25;

    // в каком радиусе отражаем в нападающего
    [DataField]
    public float ReflectRadius = 8f;

    // отражёнку бьём в обход брони
    [DataField]
    public bool IgnoreResistances = false;
}

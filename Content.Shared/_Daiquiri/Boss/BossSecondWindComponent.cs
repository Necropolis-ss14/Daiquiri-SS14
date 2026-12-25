using Robust.Shared.Audio;

namespace Content.Shared._Daiquiri.Boss;

// «второе дыхание» — пассивка босса. когда хп переходит порог (по проценту полученного урона
// от смертельного), босс разово: ревёт, «заваривает» себе раны (лечится), коротко неуязвим
// и валит с ног всех врагов вокруг.
// каждый порог срабатывает один раз за жизнь
[RegisterComponent]
public sealed partial class BossSecondWindComponent : Component
{
    // пороги в процентах полученного урона (0..1), при которых срабатывает «второе дыхание».
    // 0.75 = осталось 25% хп. порядок не важен
    [DataField]
    public List<float> Thresholds = new() { 0.75f, 0.5f, 0.25f };

    // скок хп восстанавливает при срабатывании (доля от максимума)
    [DataField]
    public float HealFraction = 0.12f;

    // скок секунд после срабатывания босс неуязвим
    [DataField]
    public float InvulnDuration = 1.5f;

    // радиус, в котором срабатывание валит врагов с ног
    [DataField]
    public float StunRadius = 6f;

    // скок секунд враги рядом лежат сбитыми
    [DataField]
    public float StunDuration = 2f;

    // звук рёва при срабатывании
    [DataField]
    public SoundSpecifier? RoarSound = new SoundPathSpecifier("/Audio/Animals/space_dragon_roar.ogg");

    // уже сработавшие пороги (один раз за жизнь)
    [ViewVariables]
    public HashSet<float> Triggered = new();

    // до какого момента действует короткая неуязвимость
    [ViewVariables]
    public TimeSpan? InvulnEndTime;
}

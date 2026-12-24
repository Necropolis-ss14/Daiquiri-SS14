namespace Content.Shared._Daiquiri.Boss;

// фаза «ура, мусор!»: один раз, когда хп босса падает ниже порога. босс замирает,
// становится неуязвим, поднимает хлам вокруг и одним махом кидает в живых. без надписей —
// ток анимация и скилл
[RegisterComponent]
public sealed partial class BossJunkyardPhaseComponent : Component
{
    // порог хп (0..1), при котором срабатывает фаза. 0.5 = половина
    [DataField]
    public float ThresholdPercent = 0.5f;

    // радиус, в котором фаза поднимает хлам
    [DataField]
    public float Radius = 12f;

    // скок секунд хлам крутится до залпа
    [DataField]
    public float VortexDuration = 2.5f;

    // скок секунд босс неуязвим и обездвижен
    [DataField]
    public float InvulnDuration = 3f;

    // фаза уже срабатывала (один раз за жизнь)
    [ViewVariables]
    public bool Triggered;

    // когда фаза завершит обработку (снятие неуязвимости/скрытности)
    [ViewVariables]
    public TimeSpan? PhaseEndTime;
}

using Content.Shared.Actions;

namespace Content.Shared._Daiquiri.Boss;

// скилл босса: кидает самонаводящиеся болы по каждому живому существу.
// болы догоняют цель и сковывают ноги
public sealed partial class BossHomingBolasActionEvent : InstantActionEvent;

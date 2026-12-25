using Content.Shared.Actions;

namespace Content.Shared._Daiquiri.Boss;

// скилл босса «приказ»: наводится на гуманоида и велит ему покончить с собой.
// союзников (миньонов, самого босса) не трогает
public sealed partial class BossCommandSuicideActionEvent : EntityTargetActionEvent;

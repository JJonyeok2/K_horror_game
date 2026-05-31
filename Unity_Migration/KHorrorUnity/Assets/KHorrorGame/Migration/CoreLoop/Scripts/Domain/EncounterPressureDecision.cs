namespace KHorrorGame.Migration
{
    public sealed class EncounterPressureDecision
    {
        public EncounterPressureDecision(
            ThreatDirectorAction action,
            EnemyKind? enemyKind,
            ThreatStageProfile profile,
            EncounterRunPhase phase,
            string sourceNodeId,
            string reason)
        {
            Action = action;
            EnemyKind = enemyKind;
            Profile = profile;
            Phase = phase;
            SourceNodeId = sourceNodeId ?? string.Empty;
            Reason = reason ?? string.Empty;
        }

        public ThreatDirectorAction Action { get; }
        public EnemyKind? EnemyKind { get; }
        public ThreatStageProfile Profile { get; }
        public EncounterRunPhase Phase { get; }
        public string SourceNodeId { get; }
        public string Reason { get; }
    }
}

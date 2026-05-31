namespace KHorrorGame.Migration
{
    public sealed class NavigationRiskCueRecord
    {
        public NavigationRiskCueRecord(
            string cueLabel,
            string threatLabel,
            string sourceNodeId,
            string targetNodeId,
            EnemyRouteIntentType intentType,
            EncounterRunPhase phase,
            string readableCue)
        {
            CueLabel = cueLabel ?? string.Empty;
            ThreatLabel = threatLabel ?? string.Empty;
            SourceNodeId = sourceNodeId ?? string.Empty;
            TargetNodeId = targetNodeId ?? string.Empty;
            IntentType = intentType;
            Phase = phase;
            ReadableCue = readableCue ?? string.Empty;
        }

        public string CueLabel { get; }
        public string ThreatLabel { get; }
        public string SourceNodeId { get; }
        public string TargetNodeId { get; }
        public EnemyRouteIntentType IntentType { get; }
        public EncounterRunPhase Phase { get; }
        public string ReadableCue { get; }
    }
}

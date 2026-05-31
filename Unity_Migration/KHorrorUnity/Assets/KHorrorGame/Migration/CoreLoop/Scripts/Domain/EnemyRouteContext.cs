namespace KHorrorGame.Migration
{
    public sealed class EnemyRouteContext
    {
        public EnemyRouteContext(
            EnemyKind enemyKind,
            TerritoryKind enemyTerritory,
            string enemyNodeId,
            string playerNodeId,
            bool sealedPaperDoorBetween,
            bool tornPaperDoorBetween,
            EncounterRunPhase phase)
        {
            EnemyKind = enemyKind;
            EnemyTerritory = enemyTerritory;
            EnemyNodeId = enemyNodeId ?? string.Empty;
            PlayerNodeId = playerNodeId ?? string.Empty;
            SealedPaperDoorBetween = sealedPaperDoorBetween;
            TornPaperDoorBetween = tornPaperDoorBetween;
            Phase = phase;
        }

        public EnemyKind EnemyKind { get; }
        public TerritoryKind EnemyTerritory { get; }
        public string EnemyNodeId { get; }
        public string PlayerNodeId { get; }
        public bool SealedPaperDoorBetween { get; }
        public bool TornPaperDoorBetween { get; }
        public EncounterRunPhase Phase { get; }
    }
}

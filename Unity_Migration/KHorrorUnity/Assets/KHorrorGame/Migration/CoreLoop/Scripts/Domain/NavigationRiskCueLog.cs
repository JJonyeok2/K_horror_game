using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace KHorrorGame.Migration
{
    public sealed class NavigationRiskCueLog
    {
        private readonly List<NavigationRiskCueRecord> records = new List<NavigationRiskCueRecord>();

        public IReadOnlyList<NavigationRiskCueRecord> Records
        {
            get { return new ReadOnlyCollection<NavigationRiskCueRecord>(records); }
        }

        public NavigationRiskCueRecord Last
        {
            get { return records.Count > 0 ? records[records.Count - 1] : null; }
        }

        public NavigationRiskCueRecord RecordIntent(EnemyRouteIntent intent)
        {
            var record = new NavigationRiskCueRecord(
                CueLabelForIntent(intent),
                ThreatLabel(intent != null ? intent.EnemyKind : EnemyKind.Ghost),
                intent != null ? intent.SourceNodeId : string.Empty,
                intent != null ? intent.TargetNodeId : string.Empty,
                intent != null ? intent.IntentType : EnemyRouteIntentType.None,
                EncounterRunPhase.Approach,
                intent != null ? intent.ReadableCue : string.Empty);
            records.Add(record);
            return record;
        }

        public NavigationRiskCueRecord RecordPressureDecision(EncounterPressureDecision decision)
        {
            var record = new NavigationRiskCueRecord(
                CueLabelForDecision(decision),
                ThreatLabel(decision != null && decision.EnemyKind.HasValue ? decision.EnemyKind.Value : (EnemyKind?)null),
                decision != null ? decision.SourceNodeId : string.Empty,
                string.Empty,
                IntentTypeForDecision(decision),
                decision != null ? decision.Phase : EncounterRunPhase.Approach,
                decision != null ? decision.Reason : string.Empty);
            records.Add(record);
            return record;
        }

        public void Clear()
        {
            records.Clear();
        }

        private static string CueLabelForIntent(EnemyRouteIntent intent)
        {
            if (intent == null)
            {
                return "route_pressure_unknown";
            }

            if (intent.IntentType == EnemyRouteIntentType.BlockedBySeal)
            {
                return "behind_sealed_paper_door";
            }

            if (intent.EnemyKind == EnemyKind.Dokkaebi)
            {
                return intent.IntentType == EnemyRouteIntentType.BlockRoute
                    ? "forest_dokkaebi_block"
                    : "forest_dokkaebi_lure";
            }

            if (intent.IntentType == EnemyRouteIntentType.Intercept)
            {
                return "estate_ghost_intercept";
            }

            return "route_pressure_" + intent.IntentType.ToString().ToLowerInvariant();
        }

        private static string CueLabelForDecision(EncounterPressureDecision decision)
        {
            if (decision == null)
            {
                return "route_pressure_unknown";
            }

            switch (decision.Action)
            {
                case ThreatDirectorAction.SpawnGhost:
                    return "route_pressure_spawn_ghost";
                case ThreatDirectorAction.SpawnDokkaebi:
                    return "route_pressure_spawn_dokkaebi";
                case ThreatDirectorAction.CueOnly:
                    return "route_pressure_cue";
                default:
                    return "route_pressure_none";
            }
        }

        private static EnemyRouteIntentType IntentTypeForDecision(EncounterPressureDecision decision)
        {
            if (decision == null)
            {
                return EnemyRouteIntentType.None;
            }

            switch (decision.Action)
            {
                case ThreatDirectorAction.SpawnGhost:
                    return EnemyRouteIntentType.Intercept;
                case ThreatDirectorAction.SpawnDokkaebi:
                    return EnemyRouteIntentType.BlockRoute;
                case ThreatDirectorAction.CueOnly:
                    return EnemyRouteIntentType.Stalk;
                default:
                    return EnemyRouteIntentType.None;
            }
        }

        private static string ThreatLabel(EnemyKind? enemyKind)
        {
            if (!enemyKind.HasValue)
            {
                return "environment";
            }

            return enemyKind.Value == EnemyKind.Dokkaebi ? "dokkaebi" : "ghost";
        }
    }
}

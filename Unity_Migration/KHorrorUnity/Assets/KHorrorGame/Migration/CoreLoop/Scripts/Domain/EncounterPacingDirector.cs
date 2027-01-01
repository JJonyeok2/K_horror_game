using System;
using System.Collections.Generic;

namespace KHorrorGame.Migration
{
    public sealed class EncounterPacingDirector
    {
        private readonly EnemyTerritoryRules territoryRules;
        private readonly HashSet<string> pressuredSegmentIds = new HashSet<string>(StringComparer.Ordinal);

        public EncounterPacingDirector()
            : this(EnemyTerritoryRules.Default)
        {
        }

        public EncounterPacingDirector(EnemyTerritoryRules territoryRules)
        {
            this.territoryRules = territoryRules ?? EnemyTerritoryRules.Default;
        }

        public EncounterPressureDecision Evaluate(EncounterPacingContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var effectiveStage = EffectiveStage(context);
            var profile = ThreatStageProfile.ForStage(effectiveStage);

            if (context.CurrentMap != GameMapId.JonggaEstate)
            {
                return None(context, profile, "not_estate");
            }

            if (profile.MaxActiveThreats <= 0)
            {
                return None(context, profile, "stage_dormant");
            }

            if (context.ActiveThreatCount >= profile.MaxActiveThreats)
            {
                return None(context, profile, "budget_full");
            }

            if (context.RunPhase == EncounterRunPhase.ShrineGrace || !context.CanSpawnThreats)
            {
                return Cue(context, profile, context.RunPhase == EncounterRunPhase.ShrineGrace ? "shrine_grace_window" : "grace_or_gate_blocked");
            }

            if (string.IsNullOrWhiteSpace(context.CurrentRouteNodeId))
            {
                return Cue(context, profile, "route_unknown");
            }

            if (pressuredSegmentIds.Contains(context.CurrentRouteNodeId))
            {
                return Cue(context, profile, "segment_cooldown");
            }

            if (context.PlayerTerritory == TerritoryKind.EstateInterior)
            {
                return EvaluateInterior(context, profile);
            }

            if (context.PlayerTerritory == TerritoryKind.ForestApproach)
            {
                return EvaluateForest(context, profile);
            }

            return None(context, profile, "invalid_territory");
        }

        public void ResetSegmentPressure(string routeNodeId)
        {
            if (!string.IsNullOrWhiteSpace(routeNodeId))
            {
                pressuredSegmentIds.Remove(routeNodeId);
            }
        }

        public void ResetAllSegmentPressure()
        {
            pressuredSegmentIds.Clear();
        }

        private EncounterPressureDecision EvaluateInterior(
            EncounterPacingContext context,
            ThreatStageProfile profile)
        {
            if (profile.Stage >= 4
                && context.ActiveGhostCount < profile.MaxActiveThreats
                && territoryRules.CanEnter(EnemyKind.Ghost, context.PlayerTerritory))
            {
                pressuredSegmentIds.Add(context.CurrentRouteNodeId);
                return new EncounterPressureDecision(
                    ThreatDirectorAction.SpawnGhost,
                    EnemyKind.Ghost,
                    profile,
                    context.RunPhase,
                    context.CurrentRouteNodeId,
                    "route_segment_pressure");
            }

            return Cue(context, profile, "interior_pressure_cue");
        }

        private EncounterPressureDecision EvaluateForest(
            EncounterPacingContext context,
            ThreatStageProfile profile)
        {
            if (profile.Stage >= 3
                && context.ActiveDokkaebiCount < profile.MaxActiveThreats
                && territoryRules.CanEnter(EnemyKind.Dokkaebi, context.PlayerTerritory))
            {
                pressuredSegmentIds.Add(context.CurrentRouteNodeId);
                return new EncounterPressureDecision(
                    ThreatDirectorAction.SpawnDokkaebi,
                    EnemyKind.Dokkaebi,
                    profile,
                    context.RunPhase,
                    context.CurrentRouteNodeId,
                    "route_segment_pressure");
            }

            return Cue(context, profile, "forest_pressure_cue");
        }

        private static int EffectiveStage(EncounterPacingContext context)
        {
            if (context.RunPhase == EncounterRunPhase.TimedOut)
            {
                return ThreatStageProfile.MaxStage;
            }

            var stage = context.ResentmentStage;
            if (context.CarryingCargo &&
                (context.RunPhase == EncounterRunPhase.ShrineEscape || context.RunPhase == EncounterRunPhase.ExtractionReturn))
            {
                stage += context.CarriedCargoValue >= 500 ? 1 : 0;
            }

            return stage;
        }

        private static EncounterPressureDecision None(
            EncounterPacingContext context,
            ThreatStageProfile profile,
            string reason)
        {
            return new EncounterPressureDecision(
                ThreatDirectorAction.None,
                null,
                profile,
                context.RunPhase,
                context.CurrentRouteNodeId,
                reason);
        }

        private static EncounterPressureDecision Cue(
            EncounterPacingContext context,
            ThreatStageProfile profile,
            string reason)
        {
            return new EncounterPressureDecision(
                ThreatDirectorAction.CueOnly,
                null,
                profile,
                context.RunPhase,
                context.CurrentRouteNodeId,
                reason);
        }
    }
}

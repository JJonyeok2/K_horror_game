using System;
using System.Collections.Generic;

namespace KHorrorGame.Migration
{
    public sealed class EnemyRoutePlanner
    {
        private readonly EnemyTerritoryRules territoryRules;

        public EnemyRoutePlanner()
            : this(EnemyTerritoryRules.Default)
        {
        }

        public EnemyRoutePlanner(EnemyTerritoryRules territoryRules)
        {
            this.territoryRules = territoryRules ?? EnemyTerritoryRules.Default;
        }

        public EnemyRouteIntent Plan(EnemyRouteContext context, RouteThreatGraph graph)
        {
            if (context == null || graph == null)
            {
                return EnemyRouteIntent.None(context != null ? context.EnemyKind : EnemyKind.Ghost, "route_context_missing");
            }

            if (!territoryRules.CanEnter(context.EnemyKind, context.EnemyTerritory))
            {
                return new EnemyRouteIntent(
                    EnemyRouteIntentType.ReturnHome,
                    context.EnemyKind,
                    context.EnemyNodeId,
                    context.EnemyNodeId,
                    "territory restricted",
                    new[] { "retreat through valid territory", "use the gate boundary" });
            }

            if (!graph.TryFindPath(context.EnemyNodeId, context.PlayerNodeId, out var path))
            {
                return EnemyRouteIntent.None(context.EnemyKind, "route_path_missing");
            }

            if (context.EnemyKind == EnemyKind.Ghost)
            {
                return PlanGhost(context, path);
            }

            if (context.EnemyKind == EnemyKind.Dokkaebi)
            {
                return PlanDokkaebi(context, path);
            }

            return EnemyRouteIntent.None(context.EnemyKind, "unknown_enemy_kind");
        }

        private static EnemyRouteIntent PlanGhost(EnemyRouteContext context, IReadOnlyList<RouteThreatNode> path)
        {
            var paperDoor = FirstTaggedNode(path, RouteThreatTag.PaperDoor);
            if (context.SealedPaperDoorBetween && paperDoor != null)
            {
                return new EnemyRouteIntent(
                    EnemyRouteIntentType.BlockedBySeal,
                    EnemyKind.Ghost,
                    context.EnemyNodeId,
                    paperDoor.Id,
                    "sealed paper door blocks the ghost",
                    new[] { "keep the talisman seal", "take the rear detour", "retreat to the bongo" });
            }

            var target = context.TornPaperDoorBetween && paperDoor != null
                ? paperDoor
                : FirstTaggedNode(path, RouteThreatTag.Choke | RouteThreatTag.SightlineBreak)
                  ?? FirstTaggedNode(path, RouteThreatTag.PaperDoor)
                  ?? FirstTaggedNode(path, RouteThreatTag.Choke)
                  ?? LastNode(path);

            return new EnemyRouteIntent(
                EnemyRouteIntentType.Intercept,
                EnemyKind.Ghost,
                context.EnemyNodeId,
                target != null ? target.Id : context.PlayerNodeId,
                "ghost pressure ahead near " + (target != null ? target.DisplayName : context.PlayerNodeId),
                new[] { "seal a paper door", "sprint past the choke", "detour through another room" });
        }

        private static EnemyRouteIntent PlanDokkaebi(EnemyRouteContext context, IReadOnlyList<RouteThreatNode> path)
        {
            var target = LastForestBlockNode(path) ?? FirstTaggedNode(path, RouteThreatTag.Forest) ?? LastNode(path);
            var type = context.Phase == EncounterRunPhase.ExtractionReturn
                ? EnemyRouteIntentType.BlockRoute
                : EnemyRouteIntentType.Lure;

            return new EnemyRouteIntent(
                type,
                EnemyKind.Dokkaebi,
                context.EnemyNodeId,
                target != null ? target.Id : context.PlayerNodeId,
                "forest dokkaebi pressure near " + (target != null ? target.DisplayName : context.PlayerNodeId),
                new[] { "hold sprint for the gap", "wait for the lure to fade", "fall back to the van" });
        }

        private static RouteThreatNode FirstTaggedNode(IReadOnlyList<RouteThreatNode> path, RouteThreatTag tag)
        {
            for (var i = 1; path != null && i < path.Count; i++)
            {
                var node = path[i];
                if (node.HasTag(tag))
                {
                    return node;
                }
            }

            return null;
        }

        private static RouteThreatNode LastForestBlockNode(IReadOnlyList<RouteThreatNode> path)
        {
            RouteThreatNode best = null;
            foreach (var node in path)
            {
                if (node.Territory != TerritoryKind.ForestApproach)
                {
                    continue;
                }

                if (node.HasTag(RouteThreatTag.Choke) || node.HasTag(RouteThreatTag.Gate) || node.HasTag(RouteThreatTag.Lure))
                {
                    best = node;
                }
            }

            return best;
        }

        private static RouteThreatNode LastNode(IReadOnlyList<RouteThreatNode> path)
        {
            return path != null && path.Count > 0 ? path[path.Count - 1] : null;
        }
    }
}

using NUnit.Framework;

namespace KHorrorGame.Migration.Tests
{
    public sealed class EnemyRouteIntentTests
    {
        [Test]
        public void GhostChoosesInteriorInterceptNodeOnShrineEscapeRoute()
        {
            var planner = new EnemyRoutePlanner();
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();

            var intent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Ghost,
                TerritoryKind.EstateInterior,
                "rear_hanok_gate_first",
                "shrine_altar",
                false,
                false,
                EncounterRunPhase.ShrineEscape), graph);

            Assert.AreEqual(EnemyRouteIntentType.Intercept, intent.IntentType);
            Assert.AreEqual(EnemyKind.Ghost, intent.EnemyKind);
            Assert.AreEqual("rear_hanok_gate_third", intent.TargetNodeId);
            AssertViableResponses(intent);
        }

        [Test]
        public void GhostIsBlockedBySealedPaperDoorAndKeepsPlayerChoicesReadable()
        {
            var planner = new EnemyRoutePlanner();
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();

            var intent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Ghost,
                TerritoryKind.EstateInterior,
                "main_house_entry",
                "shrine_altar",
                true,
                false,
                EncounterRunPhase.ShrineEscape), graph);

            Assert.AreEqual(EnemyRouteIntentType.BlockedBySeal, intent.IntentType);
            Assert.AreEqual("main_house_paper_door", intent.TargetNodeId);
            StringAssert.Contains("sealed", intent.ReadableCue);
            AssertViableResponses(intent);
        }

        [Test]
        public void TornPaperDoorLetsGhostResumeRoutePressure()
        {
            var planner = new EnemyRoutePlanner();
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();

            var intent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Ghost,
                TerritoryKind.EstateInterior,
                "main_house_entry",
                "shrine_altar",
                false,
                true,
                EncounterRunPhase.ShrineEscape), graph);

            Assert.AreNotEqual(EnemyRouteIntentType.BlockedBySeal, intent.IntentType);
            Assert.AreEqual(EnemyRouteIntentType.Intercept, intent.IntentType);
            Assert.AreEqual("main_house_paper_door", intent.TargetNodeId);
        }

        [Test]
        public void DokkaebiBlocksForestRouteWithoutEnteringEstate()
        {
            var planner = new EnemyRoutePlanner();
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();

            var intent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Dokkaebi,
                TerritoryKind.ForestApproach,
                "forest_jangseung",
                "front_gate_choke",
                false,
                false,
                EncounterRunPhase.ExtractionReturn), graph);

            Assert.AreEqual(EnemyRouteIntentType.BlockRoute, intent.IntentType);
            Assert.AreEqual("front_gate_choke", intent.TargetNodeId);
            StringAssert.Contains("forest", intent.ReadableCue);
            AssertViableResponses(intent);
            Assert.AreEqual(TerritoryKind.ForestApproach, graph.GetNode(intent.SourceNodeId).Territory);
        }

        private static void AssertViableResponses(EnemyRouteIntent intent)
        {
            Assert.GreaterOrEqual(intent.ViableResponses.Count, 2, "Route intent should preserve at least two player responses.");
        }
    }
}

using NUnit.Framework;

namespace KHorrorGame.Migration.Tests
{
    public sealed class EncounterPacingDirectorTests
    {
        [Test]
        public void ShrineGraceNeverStartsAggressiveSpawn()
        {
            var director = new EncounterPacingDirector();

            var decision = director.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                5,
                false,
                0,
                0,
                EncounterRunPhase.ShrineGrace,
                "shrine_altar",
                true,
                760));

            Assert.AreEqual(ThreatDirectorAction.CueOnly, decision.Action);
            Assert.IsNull(decision.EnemyKind);
            Assert.AreEqual("shrine_grace_window", decision.Reason);
            Assert.AreEqual(ThreatStageProfile.MaxStage, decision.Profile.Stage);
        }

        [Test]
        public void SegmentPressureFiresOncePerRouteSegmentUntilReset()
        {
            var director = new EncounterPacingDirector();
            var context = EstateReturnContext("rear_hanok_gate_third", 0, 0);

            var first = director.Evaluate(context);
            var second = director.Evaluate(context);
            var third = director.Evaluate(EstateReturnContext("main_house_paper_door", 1, 0));

            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, first.Action);
            Assert.AreEqual(EnemyKind.Ghost, first.EnemyKind);
            Assert.AreEqual("route_segment_pressure", first.Reason);
            Assert.AreEqual(ThreatDirectorAction.CueOnly, second.Action);
            Assert.AreEqual("segment_cooldown", second.Reason);
            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, third.Action);
            Assert.AreEqual("route_segment_pressure", third.Reason);

            director.ResetSegmentPressure("rear_hanok_gate_third");
            var afterReset = director.Evaluate(context);
            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, afterReset.Action);
        }

        [Test]
        public void CarryingCargoRaisesInteriorPressureOneStage()
        {
            var director = new EncounterPacingDirector();

            var decision = director.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                3,
                true,
                0,
                0,
                EncounterRunPhase.ShrineEscape,
                "rear_hanok_gate_first",
                true,
                760));

            Assert.AreEqual(4, decision.Profile.Stage);
            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, decision.Action);
            Assert.AreEqual(EnemyKind.Ghost, decision.EnemyKind);
        }

        [Test]
        public void FullBudgetBlocksAdditionalPressure()
        {
            var director = new EncounterPacingDirector();
            var profile = ThreatStageProfile.ForStage(5);

            var decision = director.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                5,
                true,
                profile.MaxActiveThreats,
                0,
                EncounterRunPhase.ShrineEscape,
                "rear_hanok_gate_third",
                true,
                760));

            Assert.AreEqual(ThreatDirectorAction.None, decision.Action);
            Assert.IsNull(decision.EnemyKind);
            Assert.AreEqual("budget_full", decision.Reason);
        }

        [Test]
        public void TerritoryStillChoosesForestDokkaebiOrInteriorGhost()
        {
            var director = new EncounterPacingDirector();

            var forest = director.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.ForestApproach,
                5,
                true,
                0,
                0,
                EncounterRunPhase.ExtractionReturn,
                "forest_jangseung",
                true,
                760));

            var interior = director.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                5,
                true,
                0,
                0,
                EncounterRunPhase.ShrineEscape,
                "rear_hanok_gate_second",
                true,
                760));

            Assert.AreEqual(ThreatDirectorAction.SpawnDokkaebi, forest.Action);
            Assert.AreEqual(EnemyKind.Dokkaebi, forest.EnemyKind);
            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, interior.Action);
            Assert.AreEqual(EnemyKind.Ghost, interior.EnemyKind);
        }

        private static EncounterPacingContext EstateReturnContext(string nodeId, int activeGhosts, int activeDokkaebi)
        {
            return new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                5,
                true,
                activeGhosts,
                activeDokkaebi,
                EncounterRunPhase.ShrineEscape,
                nodeId,
                true,
                760);
        }
    }
}

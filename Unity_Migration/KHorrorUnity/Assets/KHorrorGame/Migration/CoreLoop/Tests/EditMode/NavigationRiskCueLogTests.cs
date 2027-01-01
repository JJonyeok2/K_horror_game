using NUnit.Framework;

namespace KHorrorGame.Migration.Tests
{
    public sealed class NavigationRiskCueLogTests
    {
        [Test]
        public void RecordsGhostIntentWithRouteNodeAndReadableCue()
        {
            var log = new NavigationRiskCueLog();
            var intent = new EnemyRouteIntent(
                EnemyRouteIntentType.Intercept,
                EnemyKind.Ghost,
                "rear_hanok_gate_first",
                "rear_hanok_gate_third",
                "ghost pressure ahead near rear gate",
                new[] { "seal a paper door", "sprint past the choke" });

            var record = log.RecordIntent(intent);

            Assert.AreEqual("estate_ghost_intercept", record.CueLabel);
            Assert.AreEqual("rear_hanok_gate_first", record.SourceNodeId);
            Assert.AreEqual("rear_hanok_gate_third", record.TargetNodeId);
            Assert.AreEqual(EnemyRouteIntentType.Intercept, record.IntentType);
            Assert.AreEqual(1, log.Records.Count);
        }

        [Test]
        public void RecordsBehindDoorCueForSealedPaperDoor()
        {
            var log = new NavigationRiskCueLog();
            var intent = new EnemyRouteIntent(
                EnemyRouteIntentType.BlockedBySeal,
                EnemyKind.Ghost,
                "main_house_entry",
                "main_house_paper_door",
                "sealed paper door blocks the ghost",
                new[] { "keep the talisman seal", "take the rear detour" });

            var record = log.RecordIntent(intent);

            Assert.AreEqual("behind_sealed_paper_door", record.CueLabel);
            Assert.AreEqual("ghost", record.ThreatLabel);
            StringAssert.Contains("sealed", record.ReadableCue);
        }

        [Test]
        public void RecordsForestDokkaebiCueWithoutGhostLabel()
        {
            var log = new NavigationRiskCueLog();
            var intent = new EnemyRouteIntent(
                EnemyRouteIntentType.BlockRoute,
                EnemyKind.Dokkaebi,
                "forest_jangseung",
                "front_gate_choke",
                "forest dokkaebi pressure near front gate",
                new[] { "hold sprint", "fall back to van" });

            var record = log.RecordIntent(intent);

            Assert.AreEqual("forest_dokkaebi_block", record.CueLabel);
            Assert.AreEqual("dokkaebi", record.ThreatLabel);
            Assert.IsFalse(record.CueLabel.Contains("ghost"));
        }

        [Test]
        public void RecordsPacingDecisionAsRoutePressure()
        {
            var log = new NavigationRiskCueLog();
            var decision = new EncounterPressureDecision(
                ThreatDirectorAction.SpawnGhost,
                EnemyKind.Ghost,
                ThreatStageProfile.ForStage(5),
                EncounterRunPhase.ShrineEscape,
                "rear_hanok_gate_third",
                "route_segment_pressure");

            var record = log.RecordPressureDecision(decision);

            Assert.AreEqual("route_pressure_spawn_ghost", record.CueLabel);
            Assert.AreEqual("rear_hanok_gate_third", record.SourceNodeId);
            Assert.AreEqual(EncounterRunPhase.ShrineEscape, record.Phase);
        }
    }
}

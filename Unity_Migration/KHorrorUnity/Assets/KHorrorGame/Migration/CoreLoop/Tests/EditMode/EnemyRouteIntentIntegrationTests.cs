using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class EnemyRouteIntentIntegrationTests
    {
        private GameObject actorObject;
        private GameObject targetObject;

        [TearDown]
        public void TearDown()
        {
            if (actorObject != null)
            {
                Object.DestroyImmediate(actorObject);
            }

            if (targetObject != null)
            {
                Object.DestroyImmediate(targetObject);
            }
        }

        [Test]
        public void GhostControllerStoresRouteIntentOnBrain()
        {
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();
            var ghost = CreateGhost();

            var intent = ghost.EvaluateRouteIntent(graph, "main_house_entry", "shrine_altar", true, false);

            Assert.AreEqual(EnemyRouteIntentType.BlockedBySeal, intent.IntentType);
            Assert.AreSame(intent, ghost.CurrentRouteIntent);
            Assert.AreSame(intent, ghost.Brain.CurrentRouteIntent);
        }

        [Test]
        public void DokkaebiControllerStoresForestBlockIntentOnBrain()
        {
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();
            var dokkaebi = CreateDokkaebi();

            var intent = dokkaebi.EvaluateRouteIntent(graph, "forest_jangseung", "front_gate_choke", false, false);

            Assert.AreEqual(EnemyRouteIntentType.BlockRoute, intent.IntentType);
            Assert.AreSame(intent, dokkaebi.CurrentRouteIntent);
            Assert.AreSame(intent, dokkaebi.Brain.CurrentRouteIntent);
        }

        private GhostEnemy CreateGhost()
        {
            var target = CreateTarget();
            actorObject = new GameObject("GhostRouteIntentFixture");
            var brain = actorObject.AddComponent<EnemyBrain>();
            brain.Configure(EnemyKind.Ghost, ThreatStageProfile.ForStage(5), target, TerritoryKind.EstateInterior, actorObject.transform.position);
            brain.SetAutomaticTick(false);
            var ghost = actorObject.AddComponent<GhostEnemy>();
            ghost.Configure(brain, target, TerritoryKind.EstateInterior, actorObject.transform.position);
            ghost.SetAutomaticTick(false);
            return ghost;
        }

        private DokkaebiEnemy CreateDokkaebi()
        {
            var target = CreateTarget();
            actorObject = new GameObject("DokkaebiRouteIntentFixture");
            var brain = actorObject.AddComponent<EnemyBrain>();
            brain.Configure(EnemyKind.Dokkaebi, ThreatStageProfile.ForStage(5), target, TerritoryKind.ForestApproach, actorObject.transform.position);
            brain.SetAutomaticTick(false);
            var dokkaebi = actorObject.AddComponent<DokkaebiEnemy>();
            dokkaebi.Configure(brain, target, TerritoryKind.ForestApproach, actorObject.transform.position);
            dokkaebi.SetAutomaticTick(false);
            return dokkaebi;
        }

        private Transform CreateTarget()
        {
            targetObject = new GameObject("RouteIntentTarget");
            return targetObject.transform;
        }
    }
}

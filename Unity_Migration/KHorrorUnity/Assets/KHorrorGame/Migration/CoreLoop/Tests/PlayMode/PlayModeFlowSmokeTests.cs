using System.Collections;
using System.Linq;
using KHorrorGame.Migration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KHorrorGame.Migration.PlayModeTests
{
    public sealed class PlayModeFlowSmokeTests
    {
        private const string SceneName = "KHorror_Main";

        [UnityTest]
        public IEnumerator BongoEstateCargoSettlementLoopRunsInPlayMode()
        {
            yield return LoadMainScene();

            var player = Require<UnityPlayerController>("Player");
            var gameLoop = Require<GameLoopController>("Systems");
            var hubTerminal = Require<BongoTerminal>("BongoTerminalTablet");
            var gatePortal = Require<EstateGatePortal>("OuterGateTraversalPortal");
            var artifact = Require<ArtifactPickup>("Artifact_CourtyardLedger");
            var depositZone = Require<VanCargoDepositZone>("ReturnBongoCargoDepositZone");
            var estateCargoHold = Require<VanCargoHold>("EstateReturnBongo");
            var returnTerminal = Require<BongoReturnTerminal>("ReturnBongoReturnLever");

            Assert.AreEqual(GameMapId.BongoHub, gameLoop.State.CurrentMap);
            Assert.IsTrue(hubTerminal.CanInteract(player));
            hubTerminal.Interact(player);
            yield return null;

            Assert.AreEqual(GameMapId.BongoTravel, gameLoop.State.CurrentMap);
            gameLoop.State.CompleteBongoTravel();
            yield return null;
            Assert.AreEqual(GameMapId.JonggaEstate, gameLoop.State.CurrentMap);

            Assert.IsTrue(gatePortal.CanInteract(player));
            gatePortal.Interact(player);
            yield return null;
            Assert.Greater(player.transform.position.z, 54f, "Gate interaction should move the player into the estate.");

            Assert.IsTrue(artifact.CanInteract(player));
            artifact.Interact(player);
            yield return null;
            Assert.AreEqual(1, player.Inventory.Items.Count);

            player.Teleport(depositZone.transform.position, Quaternion.identity);
            Physics.SyncTransforms();
            Assert.IsTrue(player.DropOrDepositCurrentArtifact(), "G inside the return bongo should load cargo.");
            yield return null;

            Assert.AreEqual(0, player.Inventory.Items.Count);
            Assert.AreEqual(1, estateCargoHold.CargoCount);

            Assert.IsTrue(returnTerminal.CanInteract(player));
            returnTerminal.Interact(player);
            yield return null;
            gameLoop.State.CompleteBongoTravel();
            yield return null;

            Assert.AreEqual(GameMapId.BongoHub, gameLoop.State.CurrentMap);
            Assert.IsTrue(hubTerminal.CanInteract(player));
            hubTerminal.Interact(player);
            yield return null;

            Assert.GreaterOrEqual(gameLoop.Quota.RecoveredValue, 180);
            Assert.AreEqual(0, gameLoop.LoadedCargoCount);
            StringAssert.Contains("Settled", gameLoop.FeedbackMessage);
        }

        [UnityTest]
        public IEnumerator ThreatTerritoriesAndRouteCollisionHoldInPlayMode()
        {
            yield return LoadMainScene();

            var gameLoop = Require<GameLoopController>("Systems");
            var spawner = Require<RuntimeThreatSpawner>("RuntimeThreatSpawner");

            Assert.IsTrue(gameLoop.OperateBongoTerminal());
            gameLoop.State.CompleteBongoTravel();
            yield return null;

            var ghostDecision = spawner.EvaluateThreats(true, 4, GameMapId.JonggaEstate, TerritoryKind.EstateInterior);
            var dokkaebiDecision = spawner.EvaluateThreats(true, 3, GameMapId.JonggaEstate, TerritoryKind.ForestApproach);
            yield return null;

            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, ghostDecision.Action);
            Assert.AreEqual(ThreatDirectorAction.SpawnDokkaebi, dokkaebiDecision.Action);
            Assert.IsTrue(EnemyTerritoryRules.Default.CanEnter(EnemyKind.Ghost, TerritoryKind.EstateInterior));
            Assert.IsFalse(EnemyTerritoryRules.Default.CanEnter(EnemyKind.Ghost, TerritoryKind.ForestApproach));
            Assert.IsTrue(EnemyTerritoryRules.Default.CanEnter(EnemyKind.Dokkaebi, TerritoryKind.ForestApproach));
            Assert.IsFalse(EnemyTerritoryRules.Default.CanEnter(EnemyKind.Dokkaebi, TerritoryKind.EstateInterior));
            Assert.IsTrue(ActiveEnemies().Any(enemy => enemy.EnemyKind == EnemyKind.Ghost));
            Assert.IsTrue(ActiveEnemies().Any(enemy => enemy.EnemyKind == EnemyKind.Dokkaebi));

            AssertWalkableGround(new Vector3(0f, 2.5f, 51.25f), "outside gate approach");
            AssertWalkableGround(new Vector3(0f, 2.5f, 58.2f), "inside gate landing");
            AssertWalkableGround(new Vector3(0f, 2.5f, 70f), "courtyard");
            AssertWalkableGround(new Vector3(0f, 2.5f, 83f), "main house route");
            AssertBlockingCollision(new Vector3(-4.35f, 1.7f, 56.15f), new Vector3(0.38f, 1.55f, 2.2f), "left gate seam wall");
            AssertBlockingCollision(new Vector3(4.35f, 1.7f, 56.15f), new Vector3(0.38f, 1.55f, 2.2f), "right gate seam wall");
        }

        private static IEnumerator LoadMainScene()
        {
            SceneManager.LoadScene(SceneName);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(SceneName, SceneManager.GetActiveScene().name);
        }

        private static T Require<T>(string objectName) where T : Component
        {
            var component = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(candidate => candidate != null && candidate.name == objectName);

            Assert.IsNotNull(component, objectName + " should exist in the PlayMode scene.");
            return component;
        }

        private static EnemyBrain[] ActiveEnemies()
        {
            return Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(enemy => enemy != null && enemy.gameObject.activeSelf)
                .ToArray();
        }

        private static void AssertWalkableGround(Vector3 rayOrigin, string label)
        {
            var hits = Physics.RaycastAll(
                    rayOrigin,
                    Vector3.down,
                    5f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)
                .Where(hit => hit.collider != null && !hit.collider.isTrigger)
                .ToArray();

            Assert.IsNotEmpty(hits, label + " should have ground below the player.");
            Assert.IsTrue(
                hits.Any(hit => hit.point.y >= -0.2f && hit.point.y <= 1.15f),
                label + " should include walkable floor collision below the player.");
        }

        private static void AssertBlockingCollision(Vector3 center, Vector3 halfExtents, string label)
        {
            var hits = Physics.OverlapBox(center, halfExtents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Assert.IsTrue(hits.Any(hit => hit != null && !hit.isTrigger), label + " should contain non-trigger blocking collision.");
        }
    }
}

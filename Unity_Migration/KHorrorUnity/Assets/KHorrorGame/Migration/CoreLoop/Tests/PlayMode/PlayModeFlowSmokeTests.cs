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

            Assert.AreEqual(0, gameLoop.Quota.RecoveredValue);
            Assert.AreEqual(1, gameLoop.LoadedCargoCount);
            StringAssert.Contains("Review cargo", gameLoop.FeedbackMessage);
            Assert.IsTrue(gameLoop.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo));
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

        [UnityTest]
        public IEnumerator ShrineTheftMaximumThreatActivatesMultipleVisibleInteriorGhosts()
        {
            yield return LoadMainScene();

            var player = Require<UnityPlayerController>("Player");
            var gameLoop = Require<GameLoopController>("Systems");
            var hubTerminal = Require<BongoTerminal>("BongoTerminalTablet");
            var gatePortal = Require<EstateGatePortal>("OuterGateTraversalPortal");
            var shrineArtifact = Require<ArtifactPickup>("Artifact_JonggaSpiritTablet");
            var spawner = Require<RuntimeThreatSpawner>("RuntimeThreatSpawner");

            Assert.IsTrue(hubTerminal.CanInteract(player));
            hubTerminal.Interact(player);
            gameLoop.State.CompleteBongoTravel();
            yield return null;

            Assert.AreEqual(GameMapId.JonggaEstate, gameLoop.State.CurrentMap);
            Assert.IsTrue(gatePortal.CanInteract(player));
            gatePortal.Interact(player);
            yield return null;

            Assert.IsTrue(shrineArtifact.CanInteract(player));
            shrineArtifact.Interact(player);
            yield return null;

            Assert.AreEqual(ThreatStageProfile.MaxStage, gameLoop.Resentment.Stage());
            gameLoop.ThreatGate.Tick(ThreatSpawnGate.ShrineThreatGraceSeconds + 0.1f);
            Assert.IsTrue(gameLoop.ThreatGate.CanSpawnThreats);

            spawner.EvaluateThreats(
                gameLoop.ThreatGate.CanSpawnThreats,
                gameLoop.Resentment.Stage(),
                gameLoop.State.CurrentMap,
                TerritoryKind.EstateInterior);
            yield return null;

            var ghosts = ActiveEnemies()
                .Where(enemy => enemy.EnemyKind == EnemyKind.Ghost)
                .ToArray();

            Assert.GreaterOrEqual(
                ghosts.Length,
                ThreatStageProfile.ForStage(ThreatStageProfile.MaxStage).MaxActiveThreats,
                "Shrine theft at maximum threat should activate the full interior ghost budget.");
            foreach (var ghost in ghosts)
            {
                Assert.AreEqual(TerritoryKind.EstateInterior, ghost.HomeTerritory, ghost.name + " should stay in the estate interior territory.");
                Assert.Greater(ghost.transform.position.z, 54f, ghost.name + " should not spawn outside the front gate.");
                AssertThreatActorFeedback(ghost);
            }
        }

        [UnityTest]
        public IEnumerator MainScenePromptsHeldViewsCargoRepickupAndSettlementTerminalStayConnected()
        {
            yield return LoadMainScene();

            var player = Require<UnityPlayerController>("Player");
            var camera = Require<Camera>("MainCamera");
            var interactor = Require<PlayerInteractor>("MainCamera");
            var gameLoop = Require<GameLoopController>("Systems");
            var hubTerminal = Require<BongoTerminal>("BongoTerminalTablet");
            var gatePortal = Require<EstateGatePortal>("OuterGateTraversalPortal");
            var shrineArtifact = Require<ArtifactPickup>("Artifact_JonggaSpiritTablet");
            var depositZone = Require<VanCargoDepositZone>("ReturnBongoCargoDepositZone");
            var estateCargoHold = Require<VanCargoHold>("EstateReturnBongo");
            var returnTerminal = Require<BongoReturnTerminal>("ReturnBongoReturnLever");

            player.SetMovementEnabled(false);
            player.Teleport(new Vector3(0f, 1f, -2.1f), Quaternion.identity);
            AimCameraAt(camera, hubTerminal.transform.position);
            Physics.SyncTransforms();
            interactor.ManualRefreshTarget();
            yield return null;

            StringAssert.Contains("[E] 단말기 조작", interactor.CurrentLabel, DescribeRayHits(camera));
            StringAssert.Contains("종가", interactor.CurrentLabel, DescribeRayHits(camera));

            hubTerminal.Interact(player);
            gameLoop.State.CompleteBongoTravel();
            yield return null;
            player.SetMovementEnabled(false);
            Assert.AreEqual(GameMapId.JonggaEstate, gameLoop.State.CurrentMap);

            gatePortal.Interact(player);
            yield return null;
            player.SetMovementEnabled(false);
            Assert.Greater(player.transform.position.z, 54f);

            player.Teleport(shrineArtifact.transform.position + new Vector3(0f, -0.45f, -1.45f), Quaternion.identity);
            AimCameraAt(camera, shrineArtifact.transform.position);
            Physics.SyncTransforms();
            yield return null;

            Assert.IsTrue(shrineArtifact.CanInteract(player), "Shrine artifact should be interactable in the actual PlayMode scene.");
            shrineArtifact.Interact(player);
            yield return null;

            Assert.AreEqual(1, player.Inventory.Items.Count);
            AssertHeldView(player, "Held_Jongga spirit tablet");
            Assert.AreEqual(ThreatStageProfile.MaxStage, gameLoop.Resentment.Stage());

            player.Teleport(depositZone.transform.position + Vector3.up * 0.05f, Quaternion.identity);
            Physics.SyncTransforms();
            Assert.IsTrue(player.DropOrDepositCurrentArtifact(), "G should load the held shrine artifact into the return bongo.");
            yield return null;

            Assert.AreEqual(0, player.Inventory.Items.Count);
            Assert.AreEqual(1, estateCargoHold.CargoCount);
            Assert.AreEqual(760, estateCargoHold.TotalCargoValue);

            var loadedCargo = estateCargoHold.CargoItems[0];
            player.Teleport(loadedCargo.transform.position + new Vector3(0f, 0.6f, -1.15f), Quaternion.identity);
            AimCameraAt(camera, loadedCargo.transform.position);
            Physics.SyncTransforms();
            interactor.ManualRefreshTarget();
            yield return null;

            StringAssert.Contains("[E] 화물 다시 들기", interactor.CurrentLabel, DescribeRayHits(camera));
            StringAssert.Contains("Jongga spirit tablet", interactor.CurrentLabel, DescribeRayHits(camera));

            ((IInteractable)loadedCargo).Interact(player);
            yield return null;

            Assert.AreEqual(0, estateCargoHold.CargoCount);
            Assert.AreEqual(1, player.Inventory.Items.Count);
            AssertHeldView(player, "Held_Jongga spirit tablet");

            player.Teleport(depositZone.transform.position + Vector3.up * 0.05f, Quaternion.identity);
            Physics.SyncTransforms();
            Assert.IsTrue(player.DropOrDepositCurrentArtifact(), "Re-picked shrine cargo should be loadable again.");
            yield return null;
            Assert.AreEqual(1, estateCargoHold.CargoCount);

            returnTerminal.Interact(player);
            gameLoop.State.CompleteBongoTravel();
            yield return null;

            var terminalPanel = Object.FindObjectOfType<VanTerminalController>(true);
            Assert.IsNotNull(terminalPanel, "Runtime terminal panel should exist for hub settlement feedback.");
            terminalPanel.ManualRefresh(true);
            terminalPanel.ManualTick(20f);

            Assert.AreEqual(GameMapId.BongoHub, gameLoop.State.CurrentMap);
            Assert.AreEqual(760, gameLoop.LoadedCargoValue);
            Assert.AreEqual(1, gameLoop.LoadedCargoCount);
            Assert.AreEqual(VanTerminalVisualState.ReadyToSettle, terminalPanel.VisualState);
            StringAssert.Contains("CARGO VALUE: 760", terminalPanel.TargetBodyText);

            hubTerminal.Interact(player);
            yield return null;
            terminalPanel.ManualRefresh(true);
            terminalPanel.ManualTick(20f);

            Assert.AreEqual(0, gameLoop.Quota.RecoveredValue);
            Assert.AreEqual(1, gameLoop.LoadedCargoCount);
            StringAssert.Contains("Review cargo", gameLoop.FeedbackMessage);
            Assert.IsTrue(gameLoop.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo));
            yield return null;
            terminalPanel.ManualRefresh(true);
            terminalPanel.ManualTick(20f);

            Assert.AreEqual(760, gameLoop.Quota.RecoveredValue);
            Assert.AreEqual(0, gameLoop.LoadedCargoCount);
            Assert.AreEqual(VanTerminalVisualState.Success, terminalPanel.VisualState);
            StringAssert.Contains("SETTLED", terminalPanel.FooterText);
            StringAssert.Contains("Settled", gameLoop.FeedbackMessage);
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

        private static void AimCameraAt(Camera camera, Vector3 target)
        {
            Assert.IsNotNull(camera, "Camera is required for prompt evidence.");
            var direction = target - camera.transform.position;
            Assert.Greater(direction.sqrMagnitude, 0.001f, "Camera target must be away from the camera position.");
            camera.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private static void AssertHeldView(UnityPlayerController player, string expectedName)
        {
            var held = player.GetComponentsInChildren<Transform>(true)
                .Select(transform => transform.name)
                .Where(name => name.StartsWith("Held_", System.StringComparison.Ordinal))
                .ToArray();

            Assert.Contains(expectedName, held, "Expected held first-person object. Held objects: " + string.Join(", ", held));
        }

        private static void AssertThreatActorFeedback(EnemyBrain enemy)
        {
            Assert.IsNotNull(enemy.GetComponent<ThreatAudioOcclusion>(), enemy.name + " should have audio occlusion.");
            Assert.IsNotNull(enemy.GetComponent<AudioSource>(), enemy.name + " should have a spatial audio source.");
            Assert.IsNotNull(enemy.GetComponent<AudioLowPassFilter>(), enemy.name + " should have a low-pass filter.");
            Assert.IsNotNull(enemy.GetComponentInChildren<Renderer>(true), enemy.name + " should render a visible threat proxy.");
            Assert.IsTrue(
                enemy.GetComponentsInChildren<Collider>(true).Any(collider => collider.enabled),
                enemy.name + " should have enabled collision on its visible body.");
        }

        private static string DescribeRayHits(Camera camera)
        {
            if (camera == null)
            {
                return "No camera.";
            }

            var ray = new Ray(camera.transform.position, camera.transform.forward);
            var hits = Physics.RaycastAll(ray, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                .OrderBy(hit => hit.distance)
                .Select(hit => hit.collider != null ? hit.collider.name + "@" + hit.distance.ToString("0.00") : "<null>")
                .ToArray();
            return "Ray hits: " + string.Join(", ", hits);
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

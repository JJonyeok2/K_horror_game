using System.Collections;
using System.Reflection;
using KHorrorGame.Migration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace KHorrorGame.Migration.PlayModeTests
{
    public sealed class PlayerDrivenRunProofTests
    {
        private const string SceneName = "KHorror_Main";

        [UnityTest]
        public IEnumerator PlayerControllerManualInputMovesSprintsAndJumps()
        {
            yield return LoadMainScene();

            var player = Require<UnityPlayerController>("Player");
            var gameLoop = Require<GameLoopController>("Systems");
            var staminaFill = Require<Image>("StaminaFill");
            var statusText = Require<Text>("StatusText");

            Assert.IsTrue(gameLoop.OperateBongoTerminal());
            gameLoop.State.CompleteBongoTravel();
            yield return null;

            player.Teleport(new Vector3(0f, 1.05f, 14f), Quaternion.identity);
            Physics.SyncTransforms();
            yield return null;

            var manualMove = typeof(UnityPlayerController).GetMethod(
                "ManualMoveForTest",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(manualMove, "UnityPlayerController should expose ManualMoveForTest for player-driven proof harness.");

            var startPosition = player.transform.position;
            for (var i = 0; i < 20; i++)
            {
                manualMove.Invoke(player, new object[] { Vector2.up, false, false, 0.1f });
                yield return null;
            }

            Assert.Greater(
                Vector3.Distance(startPosition, player.transform.position),
                0.35f,
                "Manual movement proof should move the actual scene player through controller movement.");

            var staminaBeforeSprint = player.StaminaSeconds;
            for (var i = 0; i < 160; i++)
            {
                var sprintInput = (i / 10) % 2 == 0 ? Vector2.up : Vector2.down;
                manualMove.Invoke(player, new object[] { sprintInput, true, false, 0.1f });
                yield return null;
            }

            Assert.Less(player.StaminaSeconds, staminaBeforeSprint - 5f, "Holding sprint should drain the 15 second stamina pool.");
            Assert.Less(staminaFill.fillAmount, 0.8f, "HUD stamina bar should reflect drained stamina.");
            StringAssert.Contains("Stamina", statusText.text);

            for (var i = 0; i < 10; i++)
            {
                manualMove.Invoke(player, new object[] { Vector2.zero, false, false, 0.1f });
                yield return null;
            }

            AssertWalkableGroundBelow(player.transform.position, "player before jump");

            var yBeforeJump = player.transform.position.y;
            manualMove.Invoke(player, new object[] { Vector2.zero, false, true, 0.1f });
            yield return null;
            manualMove.Invoke(player, new object[] { Vector2.zero, false, false, 0.1f });
            yield return null;

            Assert.Greater(player.transform.position.y, yBeforeJump + 0.05f, "Jump input should lift the scene player off the floor.");

            for (var i = 0; i < 50; i++)
            {
                manualMove.Invoke(player, new object[] { Vector2.zero, false, false, 0.1f });
                yield return null;
            }

            AssertWalkableGroundBelow(player.transform.position, "player after jump landing");
        }

        [UnityTest]
        public IEnumerator PlayerDrivenRouteReachesGateAndShrineCheckpoints()
        {
            yield return LoadMainScene();

            var harness = PlayerDrivenRunHarness.CreateFromScene();
            yield return harness.DriveFromEstateSpawnToShrine();

            Assert.GreaterOrEqual(harness.PassedCheckpointCount, 8);
            StringAssert.Contains("대문", harness.LastGatePrompt);
            Assert.AreEqual(GameMapId.JonggaEstate, harness.GameLoop.State.CurrentMap);
            Assert.Greater(harness.PlayerPosition.z, 132f, "Player-driven route should reach the rear shrine approach.");
            Assert.Less(harness.PlayerPosition.x, -5.5f, "Rear shrine approach should place the player on the deep left-side shrine route.");
        }

        [UnityTest]
        public IEnumerator PlayerDrivenTalismanSealBlocksGhostAfterShrineTheft()
        {
            yield return LoadMainScene();

            var harness = PlayerDrivenRunHarness.CreateFromScene();
            var player = Require<UnityPlayerController>("Player");
            var camera = Require<Camera>("MainCamera");
            var interactor = Require<PlayerInteractor>("MainCamera");
            var gameLoop = Require<GameLoopController>("Systems");
            var talisman = Require<ArtifactPickup>("Artifact_KitchenCharm");
            var shrineToken = Require<ArtifactPickup>("Artifact_ShrineToken");
            var paperDoor = Require<PaperDoorInteraction>("MainHousePaperDoor_2");
            var threatSpawner = Require<RuntimeThreatSpawner>("RuntimeThreatSpawner");
            var damageReceiver = Require<PlayerDamageReceiver>("Player");
            var cueBus = Object.FindObjectOfType<KoreanHorrorAudioCueBus>(true);
            Assert.IsNotNull(cueBus, "Scene should have a Korean horror cue bus for paper-door feedback.");

            yield return harness.DriveFromEstateSpawnToTalisman(talisman);
            AssertPickupThroughInteractor(player, camera, interactor, talisman, "talisman");
            Assert.AreEqual(1, player.Inventory.Items.Count);
            Assert.IsTrue(player.Inventory.Items[0].HasTag(PaperDoorInteraction.TalismanTag));

            yield return harness.DriveFromTalismanToShrine();
            yield return harness.DriveToWorldPoint(
                "shrine token pickup stance",
                shrineToken.transform.position + new Vector3(0f, 0f, -1.15f),
                0.45f,
                120);
            AssertPickupThroughInteractor(player, camera, interactor, shrineToken, "shrine token");
            Assert.AreEqual(2, player.Inventory.Items.Count);
            Assert.AreEqual(ThreatStageProfile.MaxStage, gameLoop.Resentment.Stage());

            gameLoop.ThreatGate.Tick(ThreatSpawnGate.ShrineThreatGraceSeconds + 0.25f);
            threatSpawner.EvaluateThreats(true, gameLoop.Resentment.Stage(), gameLoop.State.CurrentMap, TerritoryKind.EstateInterior);
            yield return null;
            var ghost = ActiveGhostNamed("RuntimeGhostActor") ?? FirstActiveGhost();
            Assert.IsNotNull(ghost, "Shrine theft should activate an interior ghost before the seal proof.");

            yield return harness.DriveFromShrineToPaperDoor(paperDoor);
            AimCameraAt(camera, paperDoor.transform.position);
            Physics.SyncTransforms();
            interactor.ManualRefreshTarget();
            StringAssert.Contains("talisman", interactor.CurrentLabel);
            Assert.IsTrue(interactor.ManualInteractCurrentTargetForTest(), "E-key proof should seal the paper door with the carried talisman.");
            yield return null;

            Assert.AreEqual(PaperDoorState.Sealed, paperDoor.State);
            Assert.AreEqual(1, player.Inventory.Items.Count, "Sealing should consume only the talisman and keep the shrine cargo held.");
            Assert.IsFalse(player.Inventory.Items[0].HasTag(PaperDoorInteraction.TalismanTag));
            StringAssert.Contains("ghost blocked", gameLoop.FeedbackMessage);
            CollectionAssert.Contains(cueBus.CueHistory, KoreanHorrorAudioCueBus.PaperDoorSealed);

            ghost.SetAutomaticTick(false);
            ghost.transform.position = paperDoor.transform.position + new Vector3(0f, -0.6f, 1.55f);
            player.Teleport(paperDoor.transform.position + new Vector3(0f, -0.55f, -1.55f), Quaternion.LookRotation(Vector3.forward));
            Physics.SyncTransforms();

            var healthBefore = damageReceiver.CurrentHealth;
            for (var i = 0; i < 24; i++)
            {
                ghost.ManualTick(0.15f, TerritoryKind.EstateInterior);
                yield return null;
            }

            Assert.AreEqual(PaperDoorState.Sealed, paperDoor.State);
            Assert.Greater(ghost.transform.position.z, paperDoor.transform.position.z + 0.5f, "Sealed paper door should keep the ghost on the far side.");
            Assert.AreEqual(healthBefore, damageReceiver.CurrentHealth, "Sealed paper door should prevent one pursuit contact window.");
        }

        [UnityTest]
        public IEnumerator PlayerDrivenThreatCargoAndSettlementLoop()
        {
            yield return LoadMainScene();

            var harness = PlayerDrivenRunHarness.CreateFromScene();
            var player = Require<UnityPlayerController>("Player");
            var camera = Require<Camera>("MainCamera");
            var interactor = Require<PlayerInteractor>("MainCamera");
            var gameLoop = Require<GameLoopController>("Systems");
            var shrineArtifact = Require<ArtifactPickup>("Artifact_JonggaSpiritTablet");
            var depositZone = Require<VanCargoDepositZone>("ReturnBongoCargoDepositZone");
            var estateCargoHold = Require<VanCargoHold>("EstateReturnBongo");
            var returnTerminal = Require<BongoReturnTerminal>("ReturnBongoReturnLever");
            var damageReceiver = Require<PlayerDamageReceiver>("Player");
            var threatSpawner = Require<RuntimeThreatSpawner>("RuntimeThreatSpawner");
            var hubTerminal = Require<BongoTerminal>("BongoTerminalTablet");
            var terminalPanel = Object.FindObjectOfType<VanTerminalController>(true);

            yield return harness.DriveFromEstateSpawnToShrine();
            yield return harness.DriveToWorldPoint(
                "spirit tablet pickup stance",
                shrineArtifact.transform.position + new Vector3(0f, 0f, -1.35f),
                0.45f,
                120);

            var manualInteract = typeof(PlayerInteractor).GetMethod(
                "ManualInteractCurrentTargetForTest",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(manualInteract, "PlayerInteractor should expose ManualInteractCurrentTargetForTest for E-key proof harness.");

            AimCameraAt(camera, shrineArtifact.transform.position);
            Physics.SyncTransforms();
            interactor.ManualRefreshTarget();

            Assert.IsTrue(
                (bool)manualInteract.Invoke(interactor, null),
                "E-key proof path should pick up the shrine tablet through the interactor target. Current label: `" +
                interactor.CurrentLabel +
                "`, hits: " +
                DescribeRayHits(camera));
            yield return null;

            Assert.AreEqual(1, player.Inventory.Items.Count);
            AssertHeldView(player, "Held_Jongga spirit tablet");
            Assert.AreEqual(ThreatStageProfile.MaxStage, gameLoop.Resentment.Stage());

            gameLoop.ThreatGate.Tick(ThreatSpawnGate.ShrineThreatGraceSeconds + 0.25f);
            threatSpawner.EvaluateThreats(true, gameLoop.Resentment.Stage(), gameLoop.State.CurrentMap, TerritoryKind.EstateInterior);
            yield return null;

            var activeGhost = ActiveGhostNamed("RuntimeGhostActor") ?? FirstActiveGhost();
            Assert.IsNotNull(activeGhost, "Maximum shrine threat should activate at least one estate ghost.");
            AssertThreatActorFeedback(activeGhost);

            var healthBefore = damageReceiver.CurrentHealth;
            yield return harness.DriveToWorldPoint("ghost contact pressure", activeGhost.transform.position, 1.2f, 120);
            for (var i = 0; i < 240 && damageReceiver.CurrentHealth >= healthBefore; i++)
            {
                threatSpawner.EvaluateThreats(true, gameLoop.Resentment.Stage(), gameLoop.State.CurrentMap, TerritoryKind.EstateInterior);
                yield return null;
            }

            Assert.Less(damageReceiver.CurrentHealth, healthBefore, "An active ghost should damage the player when the player enters attack range.");
            Assert.AreEqual(EnemyKind.Ghost, damageReceiver.LastDamageSource);

            yield return harness.DriveFromShrineToReturnBongo(depositZone);
            Assert.AreEqual(1, player.Inventory.Items.Count, "The shrine tablet should remain held during the return run.");
            Assert.IsTrue(player.DropOrDepositCurrentArtifact(), "G-key cargo path should load the held tablet in the return bongo.");
            yield return null;

            Assert.AreEqual(0, player.Inventory.Items.Count);
            Assert.AreEqual(1, estateCargoHold.CargoCount);
            Assert.AreEqual(760, estateCargoHold.TotalCargoValue);

            returnTerminal.Interact(player);
            gameLoop.State.CompleteBongoTravel();
            yield return null;

            Assert.AreEqual(GameMapId.BongoHub, gameLoop.State.CurrentMap);
            Assert.AreEqual(760, gameLoop.LoadedCargoValue);
            Assert.IsNotNull(terminalPanel, "Van terminal panel should exist for hub settlement.");
            terminalPanel.ManualRefresh(true);
            terminalPanel.ManualTick(20f);
            Assert.AreEqual(VanTerminalVisualState.ReadyToSettle, terminalPanel.VisualState);

            yield return harness.DriveToWorldPoint("hub terminal stance", hubTerminal.transform.position + new Vector3(0f, 0f, -1.25f), 0.35f, 80);
            AimCameraAt(camera, hubTerminal.transform.position);
            Physics.SyncTransforms();
            interactor.ManualRefreshTarget();
            Assert.IsTrue(
                (bool)manualInteract.Invoke(interactor, null),
                "Hub terminal E-key proof path should review loaded cargo before selling. Current label: `" +
                interactor.CurrentLabel +
                "`, hits: " +
                DescribeRayHits(camera));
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
            StringAssert.Contains("Settled", gameLoop.FeedbackMessage);
        }

        private static IEnumerator LoadMainScene()
        {
            var operation = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            while (!operation.isDone)
            {
                yield return null;
            }

            yield return null;
        }

        private static T Require<T>(string objectName) where T : Component
        {
            var components = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var component in components)
            {
                if (component != null && component.name == objectName)
                {
                    return component;
                }
            }

            Assert.Fail(objectName + " should exist in the PlayMode scene.");
            return null;
        }

        private static void AimCameraAt(Camera camera, Vector3 worldPosition)
        {
            var direction = worldPosition - camera.transform.position;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            camera.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private static void AssertHeldView(UnityPlayerController player, string expectedName)
        {
            var heldViews = player.GetComponentsInChildren<Transform>(true);
            foreach (var heldView in heldViews)
            {
                if (heldView.name == expectedName)
                {
                    Assert.IsTrue(heldView.gameObject.activeInHierarchy, expectedName + " should be visible in hand.");
                    return;
                }
            }

            Assert.Fail(expectedName + " should exist under the player hand mounts.");
        }

        private static void AssertPickupThroughInteractor(
            UnityPlayerController player,
            Camera camera,
            PlayerInteractor interactor,
            ArtifactPickup pickup,
            string label)
        {
            AimCameraAt(camera, pickup.transform.position);
            Physics.SyncTransforms();
            interactor.ManualRefreshTarget();
            Assert.IsTrue(
                interactor.ManualInteractCurrentTargetForTest(),
                "E-key proof should pick up " +
                label +
                ". Current label: `" +
                interactor.CurrentLabel +
                "`, hits: " +
                DescribeRayHits(camera));
            Assert.Greater(player.Inventory.Items.Count, 0);
        }

        private static EnemyBrain FirstActiveGhost()
        {
            var actors = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var actor in actors)
            {
                if (actor != null && actor.EnemyKind == EnemyKind.Ghost && actor.gameObject.activeInHierarchy)
                {
                    return actor;
                }
            }

            return null;
        }

        private static EnemyBrain ActiveGhostNamed(string actorName)
        {
            var actors = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var actor in actors)
            {
                if (actor != null && actor.name == actorName && actor.EnemyKind == EnemyKind.Ghost && actor.gameObject.activeInHierarchy)
                {
                    return actor;
                }
            }

            return null;
        }

        private static void AssertThreatActorFeedback(EnemyBrain actor)
        {
            Assert.IsTrue(actor.gameObject.activeInHierarchy, actor.name + " should be active.");
            Assert.IsNotNull(actor.GetComponentInChildren<Renderer>(), actor.name + " should have visible renderer feedback.");
            var collider = actor.GetComponent<Collider>();
            Assert.IsNotNull(collider, actor.name + " should have a threat presence collider.");
            Assert.IsTrue(collider.enabled, actor.name + " collider should be enabled.");
            Assert.IsNotNull(actor.GetComponent<ThreatAudioOcclusion>(), actor.name + " should have audio occlusion feedback.");
        }

        private static string DescribeRayHits(Camera camera)
        {
            var hits = Physics.RaycastAll(camera.transform.position, camera.transform.forward, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            if (hits.Length == 0)
            {
                return "none";
            }

            System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
            var names = new string[hits.Length];
            for (var i = 0; i < hits.Length; i++)
            {
                names[i] = hits[i].collider != null ? hits[i].collider.name : "<missing>";
            }

            return string.Join(", ", names);
        }

        private static void AssertWalkableGroundBelow(Vector3 position, string label)
        {
            var hits = Physics.RaycastAll(
                position + Vector3.up * 1.5f,
                Vector3.down,
                4f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            foreach (var hit in hits)
            {
                if (hit.collider != null && !hit.collider.isTrigger && hit.point.y >= -0.2f && hit.point.y <= 1.2f)
                {
                    return;
                }
            }

            Assert.Fail(label + " should have walkable ground under the player.");
        }
    }
}

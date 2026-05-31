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

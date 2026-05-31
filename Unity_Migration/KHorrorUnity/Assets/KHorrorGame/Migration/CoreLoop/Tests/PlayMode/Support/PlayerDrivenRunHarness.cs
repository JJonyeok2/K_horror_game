using System.Collections;
using System.Collections.Generic;
using KHorrorGame.Migration;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.PlayModeTests
{
    public sealed class PlayerDrivenRunHarness
    {
        private readonly List<string> passedCheckpoints = new List<string>();

        private PlayerDrivenRunHarness(
            UnityPlayerController player,
            GameLoopController gameLoop,
            BongoTerminal hubTerminal,
            EstateGatePortal gatePortal)
        {
            Player = player;
            GameLoop = gameLoop;
            HubTerminal = hubTerminal;
            GatePortal = gatePortal;
        }

        public UnityPlayerController Player { get; }
        public GameLoopController GameLoop { get; }
        public BongoTerminal HubTerminal { get; }
        public EstateGatePortal GatePortal { get; }
        public int PassedCheckpointCount => passedCheckpoints.Count;
        public string LastGatePrompt { get; private set; } = string.Empty;
        public Vector3 PlayerPosition => Player.transform.position;

        public static PlayerDrivenRunHarness CreateFromScene()
        {
            return new PlayerDrivenRunHarness(
                Require<UnityPlayerController>("Player"),
                Require<GameLoopController>("Systems"),
                Require<BongoTerminal>("BongoTerminalTablet"),
                Require<EstateGatePortal>("OuterGateTraversalPortal"));
        }

        public IEnumerator DriveFromEstateSpawnToShrine()
        {
            if (GameLoop.State.CurrentMap == GameMapId.BongoHub)
            {
                Assert.IsTrue(HubTerminal.CanInteract(Player), "Hub terminal should be interactable before route proof travel.");
                HubTerminal.Interact(Player);
                GameLoop.State.CompleteBongoTravel();
                Physics.SyncTransforms();
                yield return null;
            }

            Assert.AreEqual(GameMapId.JonggaEstate, GameLoop.State.CurrentMap);

            yield return DriveNamedRoute("forest switchback route", "ForestRouteWaypoint_", 0.08f, 180);
            yield return DriveTo("front gate prompt", new Vector3(0f, 0f, 51.25f), 0.55f, 80);

            Assert.IsTrue(GatePortal.CanInteract(Player), "Front gate prompt should be reachable from the outside route.");
            LastGatePrompt = GatePortal.InteractionLabel;
            StringAssert.Contains("대문", LastGatePrompt);
            GatePortal.Interact(Player);
            yield return null;

            Assert.Greater(Player.transform.position.z, 54f, "Gate interaction should move the player into the estate.");
            MarkCheckpoint("inside gate landing");

            yield return DriveNamedRoute("courtyard main route", "CourtyardMainRouteWaypoint_", 0.35f, 130);
            yield return DriveNamedRoute("main house interior route", "MainHouseInteriorRouteWaypoint_", 0.35f, 160);
            yield return DriveRearCompoundRoute();
        }

        public IEnumerator DriveFromEstateSpawnToTalisman(ArtifactPickup talisman)
        {
            Assert.IsNotNull(talisman, "Talisman pickup should exist before driving the folklore route.");

            if (GameLoop.State.CurrentMap == GameMapId.BongoHub)
            {
                Assert.IsTrue(HubTerminal.CanInteract(Player), "Hub terminal should be interactable before talisman route travel.");
                HubTerminal.Interact(Player);
                GameLoop.State.CompleteBongoTravel();
                Physics.SyncTransforms();
                yield return null;
            }

            Assert.AreEqual(GameMapId.JonggaEstate, GameLoop.State.CurrentMap);

            yield return DriveNamedRoute("forest switchback route", "ForestRouteWaypoint_", 0.08f, 180);
            yield return DriveTo("front gate prompt", new Vector3(0f, 0f, 51.25f), 0.55f, 80);

            Assert.IsTrue(GatePortal.CanInteract(Player), "Front gate prompt should be reachable before talisman pickup.");
            LastGatePrompt = GatePortal.InteractionLabel;
            GatePortal.Interact(Player);
            yield return null;

            Assert.Greater(Player.transform.position.z, 54f, "Gate interaction should move the player into the estate.");
            MarkCheckpoint("inside gate landing before talisman");

            yield return DriveNamedRoute("courtyard main route", "CourtyardMainRouteWaypoint_", 0.35f, 130);
            yield return DriveNamedRoute("main house interior route", "MainHouseInteriorRouteWaypoint_", 0.35f, 160);
            yield return DriveTo(
                "kitchen talisman pickup stance",
                talisman.transform.position + new Vector3(0f, 0f, -1.25f),
                0.45f,
                140);
        }

        public IEnumerator DriveFromTalismanToShrine()
        {
            Assert.AreEqual(GameMapId.JonggaEstate, GameLoop.State.CurrentMap);
            yield return DriveTo("kitchen shed front threshold", new Vector3(-3.4f, 0f, 89.15f), 0.75f, 80);
            yield return DriveTo("back exit connector after talisman", new Vector3(-6.8f, 0f, 89.15f), 0.85f, 100);
            yield return DriveTo("rear route west entry after talisman", new Vector3(-8.9f, 0f, 91.2f), 0.9f, 100);
            yield return DriveRearCompoundRoute();
        }

        public IEnumerator DriveFromShrineToPaperDoor(PaperDoorInteraction paperDoor)
        {
            Assert.IsNotNull(paperDoor, "Paper door should exist before driving the return seal route.");

            yield return DriveTo("shrine route exit", new Vector3(-8f, 0f, 137.2f), 1.2f, 160);
            yield return DriveRearCompoundRouteReverse();
            yield return DriveNamedRoute("main house interior route reverse", "MainHouseInteriorRouteWaypoint_", 0.35f, 160, true);
            yield return DriveTo(
                "paper door seal stance",
                paperDoor.transform.position + new Vector3(0f, 0f, -1.25f),
                0.45f,
                160);
        }

        public IEnumerator DriveFromShrineToReturnBongo(VanCargoDepositZone depositZone)
        {
            Assert.IsNotNull(depositZone, "Return bongo deposit zone should exist before driving back.");

            yield return DriveTo("shrine route exit", new Vector3(-8f, 0f, 137.2f), 1.2f, 160);
            yield return DriveRearCompoundRouteReverse();
            yield return DriveNamedRoute("main house interior route reverse", "MainHouseInteriorRouteWaypoint_", 0.35f, 160, true);
            yield return DriveNamedRoute("courtyard main route reverse", "CourtyardMainRouteWaypoint_", 0.35f, 130, true);
            yield return DriveTo("front gate inside prompt", new Vector3(0f, 0f, 58.8f), 0.55f, 80);

            for (var i = 0; i < 120 && !GatePortal.CanInteract(Player); i++)
            {
                yield return null;
            }

            Assert.IsTrue(
                GatePortal.CanInteract(Player),
                "Front gate should be interactable from the estate side when returning. " + DescribeGatePortalState());
            GatePortal.Interact(Player);
            yield return null;

            Assert.Less(Player.transform.position.z, 54f, "Gate exit should move the player outside the estate.");
            yield return DriveNamedRoute("forest switchback route reverse", "ForestRouteWaypoint_", 0.08f, 180, true);
            yield return DriveTo("return bongo cargo bay", depositZone.transform.position, 0.9f, 140);
        }

        public IEnumerator DriveToWorldPoint(string checkpointName, Vector3 target, float stopDistance, int maxSteps)
        {
            yield return DriveTo(checkpointName, target, stopDistance, maxSteps);
        }

        private IEnumerator DriveNamedRoute(string routeName, string prefix, float stopDistance, int maxStepsPerWaypoint)
        {
            yield return DriveNamedRoute(routeName, prefix, stopDistance, maxStepsPerWaypoint, false);
        }

        private IEnumerator DriveNamedRoute(string routeName, string prefix, float stopDistance, int maxStepsPerWaypoint, bool reverse)
        {
            var route = FindRoute(prefix);
            Assert.Greater(route.Count, 0, routeName + " should have route waypoints in the scene.");
            if (reverse)
            {
                route.Reverse();
            }

            foreach (var waypoint in route)
            {
                if (FlatDistance(Player.transform.position, waypoint.position) <= 0.75f)
                {
                    MarkCheckpoint(routeName + " / " + waypoint.name);
                    continue;
                }

                yield return DriveTo(routeName + " / " + waypoint.name, waypoint.position, stopDistance, maxStepsPerWaypoint);
            }
        }

        private IEnumerator DriveRearCompoundRouteReverse()
        {
            var route = RearCompoundRoute();
            for (var i = route.Length - 1; i >= 0; i--)
            {
                yield return DriveTo("rear compound return route " + i, route[i], 1.05f, 220);
            }
        }

        private IEnumerator DriveRearCompoundRoute()
        {
            var route = RearCompoundRoute();

            for (var i = 0; i < route.Length; i++)
            {
                yield return DriveTo("rear compound route " + i, route[i], 1.05f, 220);
            }
        }

        private static Vector3[] RearCompoundRoute()
        {
            return new[]
            {
                new Vector3(-8.9f, 0f, 96.2f),
                new Vector3(-8.9f, 0f, 104.9f),
                new Vector3(3.4f, 0f, 105.2f),
                new Vector3(4.0f, 0f, 121.9f),
                new Vector3(-8.0f, 0f, 123.6f),
                new Vector3(-8.0f, 0f, 137.2f),
            };
        }

        private IEnumerator DriveTo(string checkpointName, Vector3 target, float stopDistance, int maxSteps)
        {
            for (var step = 0; step < maxSteps; step++)
            {
                var current = Player.transform.position;
                var flatDelta = new Vector3(target.x - current.x, 0f, target.z - current.z);
                if (flatDelta.magnitude <= stopDistance)
                {
                    MarkCheckpoint(checkpointName);
                    yield break;
                }

                Player.transform.rotation = Quaternion.LookRotation(flatDelta.normalized, Vector3.up);
                var deltaSeconds = Mathf.Clamp(flatDelta.magnitude / 6f, 0.02f, 0.15f);
                Player.ManualMoveForTest(Vector2.up, false, false, deltaSeconds);
                yield return null;
            }

            Assert.Fail(
                "Player-driven route timed out before checkpoint `" +
                checkpointName +
                "`. Current position: " +
                Player.transform.position +
                ". Nearby colliders: " +
                DescribeNearbyColliders(Player.transform.position));
        }

        private void MarkCheckpoint(string checkpointName)
        {
            AssertWalkableGroundBelow(Player.transform.position, checkpointName);
            passedCheckpoints.Add(checkpointName);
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

        private static float FlatDistance(Vector3 left, Vector3 right)
        {
            var delta = new Vector3(left.x - right.x, 0f, left.z - right.z);
            return delta.magnitude;
        }

        private static List<Transform> FindRoute(string prefix)
        {
            var route = new List<Transform>();
            var transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var transform in transforms)
            {
                if (transform != null && transform.name.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    route.Add(transform);
                }
            }

            route.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            return route;
        }

        private static string DescribeNearbyColliders(Vector3 position)
        {
            var colliders = Physics.OverlapSphere(
                position + Vector3.up * 0.9f,
                1.0f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            if (colliders.Length == 0)
            {
                return "none";
            }

            var names = new List<string>();
            foreach (var collider in colliders)
            {
                if (collider != null)
                {
                    names.Add(collider.name);
                }
            }

            names.Sort();
            return string.Join(", ", names);
        }

        private string DescribeGatePortalState()
        {
            var nextAllowed = typeof(EstateGatePortal)
                .GetField("nextAllowedTime", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.GetValue(GatePortal);
            var insideSpawn = typeof(EstateGatePortal)
                .GetField("insideSpawn", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.GetValue(GatePortal) as Transform;
            var outsideSpawn = typeof(EstateGatePortal)
                .GetField("outsideSpawn", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.GetValue(GatePortal) as Transform;

            return "player=" + Player.transform.position +
                   ", time=" + Time.time.ToString("0.000") +
                   ", nextAllowed=" + nextAllowed +
                   ", insideSpawn=" + (insideSpawn != null) +
                   ", outsideSpawn=" + (outsideSpawn != null);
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

            Assert.Fail(label + " should keep the player over walkable ground.");
        }
    }
}

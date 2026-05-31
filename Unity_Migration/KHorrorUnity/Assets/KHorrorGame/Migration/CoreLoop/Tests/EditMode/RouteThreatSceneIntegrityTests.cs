using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class RouteThreatSceneIntegrityTests
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";

        [Test]
        public void MainSceneHasRouteThreatGraphProviderAndDeepShrineRoute()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();

            var provider = UnityEngine.Object.FindObjectOfType<RouteThreatGraphProvider>(true);
            Assert.IsNotNull(provider, "KHorror_Main should include a route graph provider for encounter pressure.");

            var markers = UnityEngine.Object.FindObjectsOfType<RouteThreatMarker>()
                .Where(marker => marker.gameObject.scene.IsValid())
                .ToArray();
            Assert.GreaterOrEqual(markers.Length, 12, "Scene route graph needs enough markers to describe the full shrine run.");

            var graph = provider.BuildGraph();
            Assert.IsTrue(graph.TryFindPath("bongo_hub", "shrine_altar", out var shrinePath), "Scene graph should connect bongo to the shrine altar.");
            Assert.GreaterOrEqual(shrinePath.Count, 10, "Scene shrine route should require several readable route beats.");
            Assert.GreaterOrEqual(graph.TotalDistance(shrinePath), 120f, "Scene route should preserve the long bongo-to-shrine travel distance.");

            Assert.IsTrue(graph.GetNode("front_gate_choke").HasTag(RouteThreatTag.Choke));
            Assert.IsTrue(graph.GetNode("main_house_paper_door").HasTag(RouteThreatTag.PaperDoor));
            Assert.IsTrue(graph.GetNode("shrine_altar").HasTag(RouteThreatTag.Shrine));
            Assert.IsTrue(graph.GetNode("return_bongo").HasTag(RouteThreatTag.Extraction));
        }

        [Test]
        public void MainSceneRouteGraphDoesNotDeclareKnownShortcutGaps()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var provider = UnityEngine.Object.FindObjectOfType<RouteThreatGraphProvider>(true);
            Assert.IsNotNull(provider, "KHorror_Main should include a route graph provider.");

            var graph = provider.BuildGraph();
            var invalidShortcutIds = new[]
            {
                "main_house_side_gap",
                "front_gate_flank_gap",
                "shrine_side_gap",
            };

            foreach (var shortcutId in invalidShortcutIds)
            {
                Assert.IsFalse(graph.HasNode(shortcutId), shortcutId + " should stay blocked geometry, not a valid route.");
                Assert.IsFalse(graph.TryFindPath(shortcutId, "shrine_altar", out _), shortcutId + " should not bypass the authored route.");
            }

            Assert.IsFalse(graph.TryFindPath("courtyard_main", "shrine_altar", RouteThreatTag.SideRoute, out _), "Side route tags should not create a direct courtyard-to-shrine bypass.");
        }

        [Test]
        public void MainSceneRouteMarkersAreGroundedAndHaveValidLinks()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();

            var markers = UnityEngine.Object.FindObjectsOfType<RouteThreatMarker>()
                .Where(marker => marker.gameObject.scene.IsValid())
                .ToArray();

            Assert.IsNotEmpty(markers, "Route markers should exist.");
            var ids = markers.Select(marker => marker.Id).ToArray();
            foreach (var marker in markers)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(marker.Id), marker.name + " has no route id.");
                foreach (var connectedId in marker.ConnectedNodeIds)
                {
                    CollectionAssert.Contains(ids, connectedId, marker.Id + " links to a missing node " + connectedId + ".");
                }

                Assert.IsTrue(HasWalkableGroundBelow(marker.transform.position), marker.Id + " is not grounded on walkable route geometry.");
            }
        }

        private static bool HasWalkableGroundBelow(Vector3 position)
        {
            var hits = Physics.RaycastAll(position + Vector3.up * 3f, Vector3.down, 6f)
                .Where(hit => hit.collider != null && !hit.collider.isTrigger)
                .Where(hit => IsWalkableName(hit.collider.name))
                .OrderByDescending(hit => hit.point.y)
                .ToArray();
            return hits.Length > 0 && Math.Abs(hits[0].point.y - position.y) <= 1.1f;
        }

        private static bool IsWalkableName(string objectName)
        {
            return objectName.Contains("Bridge", StringComparison.Ordinal) ||
                   objectName.Contains("Courtyard", StringComparison.Ordinal) ||
                   objectName.Contains("Earth", StringComparison.Ordinal) ||
                   objectName.Contains("Floor", StringComparison.Ordinal) ||
                   objectName.Contains("Foundation", StringComparison.Ordinal) ||
                   objectName.Contains("Landing", StringComparison.Ordinal) ||
                   objectName.Contains("Maru", StringComparison.Ordinal) ||
                   objectName.Contains("Path", StringComparison.Ordinal) ||
                   objectName.Contains("Road", StringComparison.Ordinal) ||
                   objectName.Contains("Step", StringComparison.Ordinal) ||
                   objectName.Contains("Threshold", StringComparison.Ordinal);
        }
    }
}

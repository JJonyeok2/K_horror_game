using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class RouteThreatGraphTests
    {
        private GameObject[] createdObjects;

        [SetUp]
        public void SetUp()
        {
            createdObjects = new GameObject[0];
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var createdObject in createdObjects)
            {
                if (createdObject != null)
                {
                    Object.DestroyImmediate(createdObject);
                }
            }
        }

        [Test]
        public void DefaultJonggaRouteRequiresFullDeepPathToShrine()
        {
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();

            AssertRequiredNodes(
                graph,
                "bongo_hub",
                "forest_approach",
                "front_gate_choke",
                "courtyard_main",
                "main_house_entry",
                "main_house_paper_door",
                "rear_garden_turn",
                "rear_hanok_gate_first",
                "rear_hanok_gate_second",
                "rear_hanok_gate_third",
                "shrine_threshold",
                "shrine_altar",
                "return_bongo");

            Assert.IsTrue(graph.TryFindPath("bongo_hub", "shrine_altar", out var path), "Default route should connect bongo to shrine.");
            Assert.GreaterOrEqual(path.Count, 10, "Shrine route should be long enough to create a one-minute style approach.");
            Assert.GreaterOrEqual(graph.TotalDistance(path), 120f, "Shrine route should cover the full deep-estate distance.");

            CollectionAssert.Contains(path.Select(node => node.Id).ToArray(), "main_house_paper_door");
            Assert.IsTrue(graph.GetNode("main_house_paper_door").HasTag(RouteThreatTag.PaperDoor));
            Assert.IsTrue(graph.GetNode("front_gate_choke").HasTag(RouteThreatTag.Choke));
            Assert.IsTrue(graph.GetNode("shrine_altar").HasTag(RouteThreatTag.Shrine));
            Assert.IsTrue(graph.GetNode("return_bongo").HasTag(RouteThreatTag.Extraction));
        }

        [Test]
        public void DefaultGraphRejectsMainHouseSideGapAsValidShrineRoute()
        {
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();

            Assert.IsFalse(graph.HasNode("main_house_side_gap"), "Shortcut gap should not be represented as a valid route node.");
            Assert.IsFalse(graph.TryFindPath("main_house_side_gap", "shrine_altar", out _), "Unknown side gap should not produce a shrine path.");
            Assert.IsFalse(graph.TryFindPath("courtyard_main", "shrine_altar", RouteThreatTag.SideRoute, out _), "Side-only graph should not bypass the required rear hanok route.");
        }

        [Test]
        public void ProviderBuildsGraphFromRouteMarkers()
        {
            var root = CreateObject("RouteGraphFixture");
            var provider = root.AddComponent<RouteThreatGraphProvider>();
            CreateMarker(root.transform, "forest", "Forest", TerritoryKind.ForestApproach, RouteThreatTag.Forest | RouteThreatTag.MainRoute, "gate");
            CreateMarker(root.transform, "gate", "Gate", TerritoryKind.ForestApproach, RouteThreatTag.Gate | RouteThreatTag.Choke | RouteThreatTag.MainRoute, "courtyard");
            CreateMarker(root.transform, "courtyard", "Courtyard", TerritoryKind.EstateInterior, RouteThreatTag.Courtyard | RouteThreatTag.MainRoute | RouteThreatTag.Extraction);

            var graph = provider.BuildGraph();

            Assert.AreEqual(3, graph.Nodes.Count);
            Assert.IsTrue(graph.TryFindPath("forest", "courtyard", out var path));
            Assert.AreEqual(new[] { "forest", "gate", "courtyard" }, path.Select(node => node.Id).ToArray());
            Assert.IsTrue(graph.GetNode("gate").HasTag(RouteThreatTag.Choke));
        }

        private void CreateMarker(
            Transform parent,
            string id,
            string displayName,
            TerritoryKind territory,
            RouteThreatTag tags,
            params string[] connectedIds)
        {
            var markerObject = CreateObject("RouteThreat_" + id);
            markerObject.transform.SetParent(parent);
            markerObject.transform.position = new Vector3(0f, 0f, createdObjects.Length * 10f);
            var marker = markerObject.AddComponent<RouteThreatMarker>();
            marker.ConfigureForTests(id, displayName, territory, tags, connectedIds);
        }

        private GameObject CreateObject(string name)
        {
            var obj = new GameObject(name);
            var next = new GameObject[createdObjects.Length + 1];
            for (var i = 0; i < createdObjects.Length; i++)
            {
                next[i] = createdObjects[i];
            }

            next[next.Length - 1] = obj;
            createdObjects = next;
            return obj;
        }

        private static void AssertRequiredNodes(RouteThreatGraph graph, params string[] ids)
        {
            foreach (var id in ids)
            {
                Assert.IsTrue(graph.HasNode(id), "Missing route node: " + id);
            }
        }
    }
}

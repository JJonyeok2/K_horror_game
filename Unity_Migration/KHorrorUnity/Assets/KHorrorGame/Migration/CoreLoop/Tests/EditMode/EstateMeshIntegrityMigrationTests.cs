using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class EstateMeshIntegrityMigrationTests
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string GodotProjectPath = "../../../project.godot";
        private const string QualityMappingGuidePath = "Assets/KHorrorGame/Docs/UnityQualityModeMapping.md";
        private const float Clearance = 0.015f;

        [Test]
        public void GeneratedEstateMirrorsGodotMeshIntegrityCoverage()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();

            AssertRequiredSceneObjects(
                "OuterGateContinuousUnderfloor",
                "OuterGatePackedEarthBridge",
                "LeftGateWallConnector",
                "RightGateWallConnector",
                "OuterGateBlackoutBacking",
                "MainHousePaperDoor_2",
                "SarangchaeOpenPaperDoor_A",
                "RearRoutePaperCharm_FirstTurn_Paper",
                "RearHanokGateCharm_Third_Paper",
                "ShrineFloor");

            AssertBlockedPassage(new Vector3(-4.25f, 1.2f, 51.2f), Vector3.forward, "left gate-wall seam");
            AssertBlockedPassage(new Vector3(4.25f, 1.2f, 51.2f), Vector3.forward, "right gate-wall seam");
            AssertBlockedPassage(new Vector3(-3.8f, 1.6f, 56.15f), Vector3.left, "left lateral gate opening");
            AssertBlockedPassage(new Vector3(3.8f, 1.6f, 56.15f), Vector3.right, "right lateral gate opening");
            AssertSnappedZPlanes("LeftGateWallConnector", "RightGateWallConnector");
            AssertWalkableGround(new Vector3(0f, 8f, 54.2f), "gate threshold floor");
            AssertWalkableGround(new Vector3(0f, 8f, 58.2f), "inside gate landing");
            AssertWalkableGround(new Vector3(0f, 8f, 79.2f), "anchae front entry");
            AssertWalkableGround(new Vector3(-8f, 8f, 138.8f), "shrine entry route");
            AssertOverlappingFloorSurfaceClearance("SarangchaeStoneFoundation", "SarangchaeWoodFloor", 0.04f);
            AssertVisualAndColliderStayInSync("OuterGatePackedEarthBridge");
            AssertVisualAndColliderStayInSync("LeftGateWallConnector");
            AssertThinDecorClearOfBacking("GateCharm_Left_Paper", "LeftSwingGatePanel");
            AssertThinDecorClearOfBacking("GateCharm_Right_Paper", "RightSwingGatePanel");
            AssertNonBlockingDecor("RearRoutePaperCharm_FirstTurn_Paper");
            AssertNonBlockingDecor("RearHanokGateCharm_Third_Paper");
            AssertDoubleSidedMaterial("MainHousePaperDoor_2");
            AssertDoubleSidedMaterial("GateCharm_Left_Paper");
        }

        [Test]
        public void EstateMeshIntegrityProbeFormatsActionableFailureMessages()
        {
            var probeType = FindLoadedType("KHorrorGame.EditorTools.EstateMeshIntegrityProbe");
            Assert.IsNotNull(probeType, "Task 3 requires an editor mesh-integrity helper for actionable failure messages.");

            var method = probeType.GetMethod("FormatIssue", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "EstateMeshIntegrityProbe.FormatIssue should be public and static.");

            var message = (string)method.Invoke(null, new object[]
            {
                "OuterGatePackedEarthBridge",
                new Vector3(1.2f, 2.3f, 3.4f),
                "z-fighting risk"
            });

            StringAssert.Contains("OuterGatePackedEarthBridge", message);
            StringAssert.Contains("z-fighting risk", message);
            StringAssert.Contains("1.20", message);
            StringAssert.Contains("2.30", message);
            StringAssert.Contains("3.40", message);
        }

        [Test]
        public void UnityQualityModeMapperParsesGodotLowSpecAndReturnsUrpRecommendations()
        {
            var mapperType = FindLoadedType("KHorrorGame.EditorTools.UnityQualityModeMapper");
            Assert.IsNotNull(mapperType, "Task 3 requires UnityQualityModeMapper editor base code.");

            var projectPath = Path.GetFullPath(Path.Combine(Application.dataPath, GodotProjectPath));
            Assert.IsTrue(File.Exists(projectPath), "Godot project.godot should be available as read-only reference.");

            var readMethod = mapperType.GetMethod("ReadGodotLowSpecMode", BindingFlags.Public | BindingFlags.Static);
            var buildMethod = mapperType.GetMethod("BuildRecommendation", BindingFlags.Public | BindingFlags.Static);
            var tableMethod = mapperType.GetMethod("MappingTableMarkdown", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(readMethod);
            Assert.IsNotNull(buildMethod);
            Assert.IsNotNull(tableMethod);

            var lowSpecMode = (bool)readMethod.Invoke(null, new object[] { projectPath });
            Assert.IsFalse(lowSpecMode, "Current Godot [k_horror] low_spec_mode should be false for development.");

            var development = buildMethod.Invoke(null, new object[] { false });
            var lowSpec = buildMethod.Invoke(null, new object[] { true });

            Assert.GreaterOrEqual(FloatProperty(development, "RenderScale"), 1f);
            Assert.IsTrue(BoolProperty(development, "ShadowsEnabled"));
            Assert.IsTrue(BoolProperty(development, "VolumetricFogEnabled"));
            Assert.GreaterOrEqual(IntProperty(development, "MaxAdditionalLights"), 4);
            Assert.Less(FloatProperty(lowSpec, "RenderScale"), 1f);
            Assert.IsFalse(BoolProperty(lowSpec, "VolumetricFogEnabled"));

            var table = (string)tableMethod.Invoke(null, null);
            StringAssert.Contains("low_spec_mode", table);
            StringAssert.Contains("URP", table);
            StringAssert.Contains("Volumetric Fog", table);
        }

        [Test]
        public void QualityModeMappingGuideDocumentsGodotToUnitySettings()
        {
            var guidePath = Path.Combine(Application.dataPath, "KHorrorGame/Docs/UnityQualityModeMapping.md");
            Assert.IsTrue(File.Exists(guidePath), "Task 3 should include a human-readable low_spec_mode to Unity URP mapping guide.");

            var guide = File.ReadAllText(guidePath);
            StringAssert.Contains("project.godot", guide);
            StringAssert.Contains("low_spec_mode=false", guide);
            StringAssert.Contains("URP", guide);
            StringAssert.Contains("Volumetric Fog", guide);
            StringAssert.Contains("Render Scale", guide);
        }

        private static void AssertRequiredSceneObjects(params string[] objectNames)
        {
            foreach (var objectName in objectNames)
            {
                Assert.IsNotNull(GameObject.Find(objectName), objectName + " should exist for migrated Godot mesh integrity coverage.");
            }
        }

        private static void AssertBlockedPassage(Vector3 origin, Vector3 direction, string label)
        {
            var hits = Physics.RaycastAll(origin, direction.normalized, 8f)
                .Where(hit => hit.collider != null && !hit.collider.isTrigger)
                .OrderBy(hit => hit.distance)
                .ToArray();

            Assert.IsNotEmpty(hits, label + " should be blocked by gate-wall collision.");
            var first = hits[0];
            Assert.LessOrEqual(first.distance, 5.5f, label + " blocker is too far away at " + first.distance.ToString("0.00") + "m.");
        }

        private static void AssertWalkableGround(Vector3 origin, string label)
        {
            var hits = Physics.RaycastAll(origin, Vector3.down, 12f)
                .Where(hit => hit.collider != null && !hit.collider.isTrigger)
                .Where(hit => IsWalkableName(hit.collider.name))
                .OrderByDescending(hit => hit.point.y)
                .ToArray();

            Assert.IsNotEmpty(hits, label + " should have walkable floor collision under the player route.");
            Assert.GreaterOrEqual(hits[0].point.y, -0.08f, label + " floor is too low: " + hits[0].collider.name);
            Assert.LessOrEqual(hits[0].point.y, 0.95f, label + " floor is too high: " + hits[0].collider.name);
        }

        private static void AssertSnappedZPlanes(string leftName, string rightName)
        {
            var left = BoundsOf(GameObject.Find(leftName));
            var right = BoundsOf(GameObject.Find(rightName));
            Assert.AreEqual(left.min.z, right.min.z, 0.02f, leftName + " and " + rightName + " front z planes should be snapped.");
            Assert.AreEqual(left.max.z, right.max.z, 0.02f, leftName + " and " + rightName + " back z planes should be snapped.");
        }

        private static void AssertOverlappingFloorSurfaceClearance(string lowerName, string upperName, float minSurfaceDelta)
        {
            var lower = BoundsOf(GameObject.Find(lowerName));
            var upper = BoundsOf(GameObject.Find(upperName));
            Assert.IsFalse(
                upper.max.z < lower.min.z || upper.min.z > lower.max.z || upper.max.x < lower.min.x || upper.min.x > lower.max.x,
                lowerName + " and " + upperName + " should overlap in plan view for this clearance check.");
            var surfaceDelta = upper.max.y - lower.max.y;
            Assert.GreaterOrEqual(
                surfaceDelta,
                minSurfaceDelta,
                upperName + " sits too close above " + lowerName + " and can z-fight: " + surfaceDelta.ToString("0.000"));
        }

        private static void AssertVisualAndColliderStayInSync(string objectName)
        {
            var target = GameObject.Find(objectName);
            Assert.IsNotNull(target, objectName + " should exist.");
            var collider = target.GetComponent<BoxCollider>();
            var mesh = target.GetComponent<MeshFilter>();
            Assert.IsNotNull(collider, objectName + " should have a BoxCollider.");
            Assert.IsNotNull(mesh, objectName + " should have a MeshFilter.");
            Assert.AreEqual(Vector3.one, collider.size, objectName + " collider size should match Unity cube mesh before transform scale.");
            Assert.IsNotNull(mesh.sharedMesh, objectName + " should have a visual mesh.");
        }

        private static void AssertThinDecorClearOfBacking(string decorName, string backingName)
        {
            var decor = GameObject.Find(decorName);
            var backing = GameObject.Find(backingName);
            Assert.IsNotNull(decor, decorName + " should exist.");
            Assert.IsNotNull(backing, backingName + " should exist.");

            var decorBounds = BoundsOf(decor);
            var backingBounds = BoundsOf(backing);
            var decorIsInFront = decorBounds.max.z <= backingBounds.min.z;
            var gap = decorIsInFront
                ? backingBounds.min.z - decorBounds.max.z
                : decorBounds.min.z - backingBounds.max.z;
            Assert.GreaterOrEqual(
                gap,
                Clearance,
                $"{decorName} is embedded in {backingName} and can z-fight near {decor.transform.position}.");
        }

        private static void AssertNonBlockingDecor(string objectName)
        {
            var target = GameObject.Find(objectName);
            Assert.IsNotNull(target, objectName + " should exist.");
            var colliders = target.GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.enabled && !collider.isTrigger)
                .ToArray();
            Assert.IsEmpty(colliders, objectName + " should be visual-only and not block the player route.");
        }

        private static void AssertDoubleSidedMaterial(string objectName)
        {
            var target = GameObject.Find(objectName);
            Assert.IsNotNull(target, objectName + " should exist.");
            var renderer = target.GetComponentInChildren<Renderer>();
            Assert.IsNotNull(renderer, objectName + " should have a renderer.");
            var material = renderer.sharedMaterial;
            Assert.IsNotNull(material, objectName + " should have a material.");
            Assert.IsTrue(material.HasProperty("_Cull"), objectName + " material should expose URP culling mode.");
            Assert.AreEqual(0f, material.GetFloat("_Cull"), objectName + " should render double-sided to avoid angle-dependent holes.");
        }

        private static Bounds BoundsOf(GameObject target)
        {
            var renderer = target.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                return renderer.bounds;
            }

            var collider = target.GetComponentInChildren<Collider>();
            Assert.IsNotNull(collider, target.name + " should have renderer or collider bounds.");
            return collider.bounds;
        }

        private static bool IsWalkableName(string objectName)
        {
            return objectName.Contains("Apron", StringComparison.Ordinal) ||
                   objectName.Contains("Bridge", StringComparison.Ordinal) ||
                   objectName.Contains("Earth", StringComparison.Ordinal) ||
                   objectName.Contains("Floor", StringComparison.Ordinal) ||
                   objectName.Contains("Foundation", StringComparison.Ordinal) ||
                   objectName.Contains("Landing", StringComparison.Ordinal) ||
                   objectName.Contains("Maru", StringComparison.Ordinal) ||
                   objectName.Contains("Pad", StringComparison.Ordinal) ||
                   objectName.Contains("Path", StringComparison.Ordinal) ||
                   objectName.Contains("Road", StringComparison.Ordinal) ||
                   objectName.Contains("Step", StringComparison.Ordinal) ||
                   objectName.Contains("Threshold", StringComparison.Ordinal);
        }

        private static Type FindLoadedType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static float FloatProperty(object target, string propertyName)
        {
            return (float)target.GetType().GetProperty(propertyName).GetValue(target);
        }

        private static bool BoolProperty(object target, string propertyName)
        {
            return (bool)target.GetType().GetProperty(propertyName).GetValue(target);
        }

        private static int IntProperty(object target, string propertyName)
        {
            return (int)target.GetType().GetProperty(propertyName).GetValue(target);
        }
    }
}

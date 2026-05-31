using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class RuntimeThreatSpawnerPacingTests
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
        public void PacingEvaluationActivatesOnlyOneThreatPerSegment()
        {
            var fixture = CreateSpawnerFixture();
            InvokeAwake(fixture.Spawner);

            var context = new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                5,
                true,
                0,
                0,
                EncounterRunPhase.ShrineEscape,
                "rear_hanok_gate_third",
                true,
                760);

            var first = fixture.Spawner.EvaluateThreatsWithPacing(context);
            var second = fixture.Spawner.EvaluateThreatsWithPacing(context);

            Assert.AreEqual(ThreatDirectorAction.SpawnGhost, first.Action);
            Assert.AreEqual(ThreatDirectorAction.CueOnly, second.Action);
            Assert.AreEqual("segment_cooldown", second.Reason);
            Assert.AreEqual(1, fixture.Ghosts.Count(ghost => ghost.gameObject.activeSelf));
            Assert.AreEqual(0, fixture.Dokkaebi.Count(dokkaebi => dokkaebi.gameObject.activeSelf));
            Assert.IsTrue(fixture.Cue.enabled);
        }

        [Test]
        public void PacingEvaluationKeepsDokkaebiOutsideEstate()
        {
            var fixture = CreateSpawnerFixture();
            InvokeAwake(fixture.Spawner);

            var decision = fixture.Spawner.EvaluateThreatsWithPacing(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.ForestApproach,
                5,
                true,
                0,
                0,
                EncounterRunPhase.ExtractionReturn,
                "forest_jangseung",
                true,
                760));

            Assert.AreEqual(ThreatDirectorAction.SpawnDokkaebi, decision.Action);
            Assert.AreEqual(EnemyKind.Dokkaebi, decision.EnemyKind);
            Assert.AreEqual(0, fixture.Ghosts.Count(ghost => ghost.gameObject.activeSelf));
            Assert.AreEqual(1, fixture.Dokkaebi.Count(dokkaebi => dokkaebi.gameObject.activeSelf));
            Assert.AreEqual(TerritoryKind.ForestApproach, fixture.Dokkaebi[0].HomeTerritory);
        }

        private SpawnerFixture CreateSpawnerFixture()
        {
            var root = CreateObject("PacingSpawnerFixture");
            var player = CreateObject("PacingPlayerFixture");
            player.AddComponent<PlayerDamageReceiver>();
            var spawner = root.AddComponent<RuntimeThreatSpawner>();
            var cue = CreateObject("PacingCue").AddComponent<Light>();

            var ghosts = new[]
            {
                CreateActor("PacingGhost_0", EnemyKind.Ghost),
                CreateActor("PacingGhost_1", EnemyKind.Ghost),
                CreateActor("PacingGhost_2", EnemyKind.Ghost),
                CreateActor("PacingGhost_3", EnemyKind.Ghost),
            };
            var dokkaebi = new[]
            {
                CreateActor("PacingDokkaebi_0", EnemyKind.Dokkaebi),
                CreateActor("PacingDokkaebi_1", EnemyKind.Dokkaebi),
                CreateActor("PacingDokkaebi_2", EnemyKind.Dokkaebi),
            };
            var ghostAnchors = new[]
            {
                CreateAnchor("PacingGhostAnchor_0", new Vector3(-8f, 1f, 136f)),
                CreateAnchor("PacingGhostAnchor_1", new Vector3(-8f, 1f, 128f)),
                CreateAnchor("PacingGhostAnchor_2", new Vector3(2f, 1f, 116f)),
                CreateAnchor("PacingGhostAnchor_3", new Vector3(7f, 1f, 125f)),
            };
            var dokkaebiAnchors = new[]
            {
                CreateAnchor("PacingDokkaebiAnchor_0", new Vector3(4f, 1f, 36f)),
                CreateAnchor("PacingDokkaebiAnchor_1", new Vector3(-4f, 1f, 44f)),
                CreateAnchor("PacingDokkaebiAnchor_2", new Vector3(7f, 1f, 49f)),
            };

            SetObject(spawner, "playerTarget", player.transform);
            SetObjectArray(spawner, "ghostActors", ghosts);
            SetObjectArray(spawner, "dokkaebiActors", dokkaebi);
            SetObjectArray(spawner, "ghostSpawnAnchors", ghostAnchors);
            SetObjectArray(spawner, "dokkaebiSpawnAnchors", dokkaebiAnchors);
            SetObject(spawner, "spawnCueLight", cue);

            return new SpawnerFixture(spawner, ghosts, dokkaebi, cue);
        }

        private EnemyBrain CreateActor(string name, EnemyKind kind)
        {
            var actor = CreateObject(name);
            var brain = actor.AddComponent<EnemyBrain>();
            if (kind == EnemyKind.Ghost)
            {
                actor.AddComponent<GhostEnemy>();
            }
            else
            {
                actor.AddComponent<DokkaebiEnemy>();
            }

            actor.SetActive(false);
            return brain;
        }

        private Transform CreateAnchor(string name, Vector3 position)
        {
            var anchor = CreateObject(name).transform;
            anchor.position = position;
            return anchor;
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

        private static void SetObject(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(Object target, string propertyName, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InvokeAwake(Object target)
        {
            target.GetType()
                .GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(target, null);
        }

        private readonly struct SpawnerFixture
        {
            public SpawnerFixture(RuntimeThreatSpawner spawner, EnemyBrain[] ghosts, EnemyBrain[] dokkaebi, Light cue)
            {
                Spawner = spawner;
                Ghosts = ghosts;
                Dokkaebi = dokkaebi;
                Cue = cue;
            }

            public RuntimeThreatSpawner Spawner { get; }
            public EnemyBrain[] Ghosts { get; }
            public EnemyBrain[] Dokkaebi { get; }
            public Light Cue { get; }
        }
    }
}

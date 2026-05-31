using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using KHorrorGame.Migration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KHorrorGame.EditorTools
{
    public static class KHorrorRealSceneProofCapture
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string DefaultScreenshotRoot = "Artifacts/Screenshots/real-scene-playflow";
        private const string DefaultReportPath = "Artifacts/Reports/real-scene-playflow-proof.md";
        private const int ScreenshotWidth = 1280;
        private const int ScreenshotHeight = 720;

        private static readonly ProofShot[] Shots =
        {
            new ProofShot(
                "01-bongo-terminal.png",
                "BongoTerminalTablet",
                new Vector3(0f, 1.25f, -1.92f),
                new Vector3(0f, 1.16f, -0.58f),
                72f),
            new ProofShot(
                "02-forest-approach.png",
                "GateJangseung_Left_Post",
                new Vector3(-8.7f, 3.4f, 43.8f),
                new Vector3(-4.8f, 2.0f, 48f),
                62f),
            new ProofShot(
                "03-front-gate.png",
                "OuterGateCenterSeamBlocker",
                new Vector3(0f, 1.7f, 49.1f),
                new Vector3(0f, 2.35f, 54.05f),
                60f),
            new ProofShot(
                "04-courtyard-main-house.png",
                "MainHouseStoneFoundation",
                new Vector3(0f, 2.35f, 64.2f),
                new Vector3(0f, 2.05f, 82.3f),
                66f),
            new ProofShot(
                "05-shrine-threat.png",
                "Artifact_JonggaSpiritTablet",
                new Vector3(-8f, 3.0f, 134f),
                new Vector3(-8f, 1.15f, 141.8f),
                62f),
            new ProofShot(
                "06-cargo-settlement.png",
                "EstateReturnBongo",
                new Vector3(-2.2f, 1.05f, 14.65f),
                new Vector3(-2.2f, 0.72f, 16.9f),
                66f)
        };

        [MenuItem("Tools/K Horror Migration/Capture Real Scene Playflow Proof")]
        public static void CaptureRealScenePlayflowProof()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            CaptureRealScenePlayflowProofForTest(
                Path.Combine(projectRoot, DefaultScreenshotRoot),
                Path.Combine(projectRoot, DefaultReportPath),
                RunGit(projectRoot, "rev-parse --abbrev-ref HEAD"),
                RunGit(projectRoot, "rev-parse --short HEAD"));
        }

        public static void CaptureRealScenePlayflowProofForTest(
            string screenshotRoot,
            string reportPath,
            string branch,
            string commitSha)
        {
            if (string.IsNullOrWhiteSpace(screenshotRoot))
            {
                throw new ArgumentException("Screenshot root is required.", nameof(screenshotRoot));
            }

            if (string.IsNullOrWhiteSpace(reportPath))
            {
                throw new ArgumentException("Report path is required.", nameof(reportPath));
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(screenshotRoot);

            PrepareThreatShot();
            var threatRecords = CollectActiveThreatRecords();
            PrepareCargoShot();
            Physics.SyncTransforms();

            var cameraObject = new GameObject("RealScenePlayflowProofCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 190f;
            camera.allowHDR = true;

            var fillLight = new GameObject("RealScenePlayflowProofFillLight").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.82f, 0.9f, 0.78f, 1f);
            fillLight.intensity = 1.05f;
            fillLight.transform.rotation = Quaternion.Euler(42f, -18f, 0f);
            fillLight.shadows = LightShadows.None;

            var cameraLight = new GameObject("RealScenePlayflowProofCameraLight").AddComponent<Light>();
            cameraLight.transform.SetParent(camera.transform, false);
            cameraLight.transform.localPosition = Vector3.zero;
            cameraLight.type = LightType.Point;
            cameraLight.color = new Color(0.9f, 0.98f, 0.84f, 1f);
            cameraLight.intensity = 1.8f;
            cameraLight.range = 14f;
            cameraLight.shadows = LightShadows.None;

            var previousAmbientMode = RenderSettings.ambientMode;
            var previousAmbientLight = RenderSettings.ambientLight;
            var previousFogDensity = RenderSettings.fogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.30f, 0.24f, 1f);
            RenderSettings.fogDensity = Mathf.Min(RenderSettings.fogDensity, 0.006f);

            var records = new List<ProofShotRecord>();
            try
            {
                foreach (var shot in Shots)
                {
                    RequireSceneObject(shot.AnchorName);
                    camera.fieldOfView = shot.FieldOfView;
                    camera.transform.position = shot.CameraPosition;
                    camera.transform.rotation = Quaternion.LookRotation(
                        (shot.TargetPosition - shot.CameraPosition).normalized,
                        Vector3.up);

                    var outputPath = Path.Combine(screenshotRoot, shot.FileName);
                    RenderCameraToPng(camera, outputPath, ScreenshotWidth, ScreenshotHeight);
                    records.Add(new ProofShotRecord(shot, new FileInfo(outputPath).Length));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(fillLight.gameObject);
                RenderSettings.ambientMode = previousAmbientMode;
                RenderSettings.ambientLight = previousAmbientLight;
                RenderSettings.fogDensity = previousFogDensity;
            }

            WriteReport(reportPath, Normalize(branch), Normalize(commitSha), records, threatRecords);
            UnityEngine.Debug.Log("Saved real scene playflow proof report to: " + reportPath);
        }

        private static void PrepareThreatShot()
        {
            var spawner = FindSceneComponent<RuntimeThreatSpawner>("RuntimeThreatSpawner");
            if (spawner != null)
            {
                spawner.EvaluateThreats(
                    true,
                    ThreatStageProfile.MaxStage,
                    GameMapId.JonggaEstate,
                    TerritoryKind.EstateInterior);
            }
            else
            {
                var ghost = FindSceneComponent<EnemyBrain>("RuntimeGhostActor");
                var anchor = FindSceneObject("GhostSpawnAnchor_ShrineThreshold");
                if (ghost != null && anchor != null)
                {
                    ghost.transform.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
                    ghost.gameObject.SetActive(true);
                    ghost.Configure(
                        EnemyKind.Ghost,
                        ThreatStageProfile.ForStage(ThreatStageProfile.MaxStage),
                        FindSceneObject("Player") != null ? FindSceneObject("Player").transform : null,
                        TerritoryKind.EstateInterior,
                        anchor.transform.position);
                }
            }

            var cue = FindSceneComponent<ThreatAtmosphereCue>();
            if (cue != null)
            {
                cue.TriggerHighThreatCue("real scene proof");
                cue.ManualTick(0.2f, ThreatStageProfile.MaxStage, GameMapId.JonggaEstate);
            }
        }

        private static void PrepareCargoShot()
        {
            var hold = FindSceneComponent<VanCargoHold>("EstateReturnBongo");
            if (hold == null || hold.CargoCount > 0)
            {
                return;
            }

            hold.TryStore(
                new ArtifactDefinition("Jongga spirit tablet", 760, 1.6f, 5, new[] { "shrine_item", "jongga_relic" }, 2),
                out _);
        }

        private static IReadOnlyList<string> CollectActiveThreatRecords()
        {
            var records = new List<string>();
            foreach (var enemy in Resources.FindObjectsOfTypeAll<EnemyBrain>())
            {
                if (enemy == null || EditorUtility.IsPersistent(enemy) || !enemy.gameObject.scene.IsValid())
                {
                    continue;
                }

                if (!enemy.gameObject.activeSelf)
                {
                    continue;
                }

                var hasRenderer = enemy.GetComponentInChildren<Renderer>(true) != null;
                var hasCollider = false;
                foreach (var collider in enemy.GetComponentsInChildren<Collider>(true))
                {
                    if (collider != null && collider.enabled)
                    {
                        hasCollider = true;
                        break;
                    }
                }

                records.Add(
                    enemy.name +
                    " | kind=" + enemy.EnemyKind +
                    " | territory=" + enemy.HomeTerritory +
                    " | renderer=" + hasRenderer +
                    " | collider=" + hasCollider);
            }

            records.Sort(StringComparer.Ordinal);
            return records;
        }

        private static GameObject RequireSceneObject(string objectName)
        {
            var target = FindSceneObject(objectName);
            if (target == null)
            {
                throw new InvalidOperationException("Required real scene proof object is missing: " + objectName);
            }

            return target;
        }

        private static GameObject FindSceneObject(string objectName)
        {
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (transform == null || transform.name != objectName || EditorUtility.IsPersistent(transform))
                {
                    continue;
                }

                if (transform.gameObject.scene.IsValid())
                {
                    return transform.gameObject;
                }
            }

            return null;
        }

        private static T FindSceneComponent<T>(string objectName = null) where T : Component
        {
            foreach (var component in Resources.FindObjectsOfTypeAll<T>())
            {
                if (component == null || EditorUtility.IsPersistent(component))
                {
                    continue;
                }

                if (!component.gameObject.scene.IsValid())
                {
                    continue;
                }

                if (string.IsNullOrEmpty(objectName) || component.name == objectName)
                {
                    return component;
                }
            }

            return null;
        }

        private static void RenderCameraToPng(Camera camera, string outputPath, int width, int height)
        {
            var outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            var renderTexture = new RenderTexture(width, height, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;

            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();

                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(outputPath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static void WriteReport(
            string reportPath,
            string branch,
            string commitSha,
            IReadOnlyList<ProofShotRecord> records,
            IReadOnlyList<string> threatRecords)
        {
            var reportDirectory = Path.GetDirectoryName(reportPath);
            if (!string.IsNullOrEmpty(reportDirectory))
            {
                Directory.CreateDirectory(reportDirectory);
            }

            var builder = new StringBuilder();
            builder.AppendLine("# Real Scene Playflow Proof");
            builder.AppendLine();
            builder.AppendLine("## Source");
            builder.AppendLine();
            builder.AppendLine("- Branch: `" + branch + "`");
            builder.AppendLine("- Commit: `" + commitSha + "`");
            builder.AppendLine("- Scene: `" + ScenePath + "`");
            builder.AppendLine("- Generated: `" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC`");
            builder.AppendLine();
            builder.AppendLine("## Screenshots");
            builder.AppendLine();
            builder.AppendLine("| File | Anchor | Bytes |");
            builder.AppendLine("| --- | --- | ---: |");

            foreach (var record in records)
            {
                builder.AppendLine("| `" + record.Shot.FileName + "` | `" + record.Shot.AnchorName + "` | " + record.Bytes + " |");
            }

            builder.AppendLine();
            builder.AppendLine("## Covered Flow");
            builder.AppendLine();
            builder.AppendLine("- Bongo terminal staging: `BongoTerminalTablet`");
            builder.AppendLine("- Forest approach and gate pressure: `GateJangseung_Left_Post`, `OuterGateCenterSeamBlocker`");
            builder.AppendLine("- Estate interior route: `MainHouseStoneFoundation`");
            builder.AppendLine("- Shrine objective and threat cue: `Artifact_JonggaSpiritTablet`");
            builder.AppendLine("- Return cargo loading and settlement staging: `EstateReturnBongo`");
            builder.AppendLine();
            builder.AppendLine("## Active Threat Actors");
            builder.AppendLine();
            builder.AppendLine("- Count: `" + threatRecords.Count + "`");
            foreach (var threatRecord in threatRecords)
            {
                builder.AppendLine("- `" + threatRecord + "`");
            }

            File.WriteAllText(reportPath, builder.ToString(), new UTF8Encoding(false));
        }

        private static string RunGit(string workingDirectory, string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo("git", arguments)
                {
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return "unknown";
                    }

                    var output = process.StandardOutput.ReadToEnd().Trim();
                    process.WaitForExit(5000);
                    return process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output) ? output : "unknown";
                }
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();
        }

        private readonly struct ProofShot
        {
            public ProofShot(
                string fileName,
                string anchorName,
                Vector3 cameraPosition,
                Vector3 targetPosition,
                float fieldOfView)
            {
                FileName = fileName;
                AnchorName = anchorName;
                CameraPosition = cameraPosition;
                TargetPosition = targetPosition;
                FieldOfView = fieldOfView;
            }

            public string FileName { get; }
            public string AnchorName { get; }
            public Vector3 CameraPosition { get; }
            public Vector3 TargetPosition { get; }
            public float FieldOfView { get; }
        }

        private readonly struct ProofShotRecord
        {
            public ProofShotRecord(ProofShot shot, long bytes)
            {
                Shot = shot;
                Bytes = bytes;
            }

            public ProofShot Shot { get; }
            public long Bytes { get; }
        }
    }
}

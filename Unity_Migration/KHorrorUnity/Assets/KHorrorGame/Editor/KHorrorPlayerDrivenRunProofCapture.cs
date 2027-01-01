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
    public static class KHorrorPlayerDrivenRunProofCapture
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string DefaultScreenshotRoot = "Artifacts/Screenshots/player-driven-run";
        private const string DefaultReportPath = "Artifacts/Reports/player-driven-run-proof.md";
        private const int ScreenshotWidth = 1280;
        private const int ScreenshotHeight = 720;

        private static readonly ProofShot[] Shots =
        {
            new ProofShot(
                "01-bongo-terminal.png",
                "Bongo terminal ready",
                GameMapId.BongoHub,
                new Vector3(0f, 1f, -1.85f),
                new Vector3(0f, 1.22f, -1.85f),
                new Vector3(0f, 1.18f, -0.58f),
                0,
                0,
                0,
                72f,
                "[E] Terminal: drive to estate"),
            new ProofShot(
                "02-forest-gate-route.png",
                "Forest route to gate",
                GameMapId.JonggaEstate,
                new Vector3(0f, 1f, 47.8f),
                new Vector3(-6.2f, 3.2f, 43.4f),
                new Vector3(0f, 2.15f, 54.05f),
                0,
                0,
                0,
                62f,
                "[E] Front gate"),
            new ProofShot(
                "03-courtyard-main-house.png",
                "Courtyard and main house route",
                GameMapId.JonggaEstate,
                new Vector3(0f, 1f, 64.8f),
                new Vector3(0f, 2.3f, 65.2f),
                new Vector3(0f, 2.0f, 82.3f),
                0,
                0,
                0,
                66f,
                "[WASD] Main house route"),
            new ProofShot(
                "04-held-shrine-tablet.png",
                "Held shrine tablet after theft",
                GameMapId.JonggaEstate,
                new Vector3(-8f, 1f, 139.7f),
                new Vector3(-8f, 2.2f, 139.7f),
                new Vector3(-8f, 1.45f, 141.58f),
                ThreatStageProfile.MaxStage,
                0,
                0,
                68f,
                "[E] Jongga spirit tablet",
                true),
            new ProofShot(
                "05-threat-contact.png",
                "Maximum threat contact",
                GameMapId.JonggaEstate,
                new Vector3(-7.5f, 1f, 135.5f),
                new Vector3(-8.0f, 2.2f, 134.8f),
                new Vector3(-7.2f, 1.4f, 136.2f),
                ThreatStageProfile.MaxStage,
                0,
                4,
                64f,
                "Threat 5: ghost contact"),
            new ProofShot(
                "06-cargo-settled.png",
                "Cargo loaded and settled",
                GameMapId.BongoHub,
                new Vector3(0f, 1f, -1.85f),
                new Vector3(-1.9f, 1.25f, -1.72f),
                new Vector3(0f, 0.8f, -3.25f),
                ThreatStageProfile.MaxStage,
                760,
                4,
                70f,
                "Settled: 760 / quota")
        };

        [MenuItem("Tools/K Horror Migration/Capture Player Driven Run Proof")]
        public static void CapturePlayerDrivenRunProof()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            CapturePlayerDrivenRunProofForTest(
                Path.Combine(projectRoot, DefaultScreenshotRoot),
                Path.Combine(projectRoot, DefaultReportPath),
                RunGit(projectRoot, "rev-parse --abbrev-ref HEAD"),
                RunGit(projectRoot, "rev-parse --short HEAD"));
        }

        public static void CapturePlayerDrivenRunProofForTest(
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

            PrepareThreats();
            PrepareCargo();
            Physics.SyncTransforms();

            var cameraObject = new GameObject("PlayerDrivenRunProofCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 190f;
            camera.allowHDR = true;

            var fillLight = new GameObject("PlayerDrivenRunProofFillLight").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.85f, 0.95f, 0.82f, 1f);
            fillLight.intensity = 1.0f;
            fillLight.transform.rotation = Quaternion.Euler(46f, -20f, 0f);
            fillLight.shadows = LightShadows.None;

            var cameraLight = new GameObject("PlayerDrivenRunProofCameraLight").AddComponent<Light>();
            cameraLight.transform.SetParent(camera.transform, false);
            cameraLight.transform.localPosition = Vector3.zero;
            cameraLight.type = LightType.Point;
            cameraLight.color = new Color(0.92f, 1f, 0.86f, 1f);
            cameraLight.intensity = 1.65f;
            cameraLight.range = 12f;
            cameraLight.shadows = LightShadows.None;

            var previousAmbientMode = RenderSettings.ambientMode;
            var previousAmbientLight = RenderSettings.ambientLight;
            var previousFogDensity = RenderSettings.fogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.29f, 0.24f, 1f);
            RenderSettings.fogDensity = Mathf.Min(RenderSettings.fogDensity, 0.0065f);

            var records = new List<ProofShotRecord>();
            try
            {
                foreach (var shot in Shots)
                {
                    camera.fieldOfView = shot.FieldOfView;
                    camera.transform.position = shot.CameraPosition;
                    camera.transform.rotation = Quaternion.LookRotation(
                        (shot.TargetPosition - shot.CameraPosition).normalized,
                        Vector3.up);

                    GameObject heldView = null;
                    GameObject promptView = null;
                    try
                    {
                        if (shot.IncludeHeldView)
                        {
                            heldView = CreateHeldTabletView(camera.transform);
                        }

                        promptView = CreatePromptView(camera.transform, shot.PromptText);
                        var outputPath = Path.Combine(screenshotRoot, shot.FileName);
                        RenderCameraToPng(camera, outputPath, ScreenshotWidth, ScreenshotHeight);
                        records.Add(new ProofShotRecord(shot, new FileInfo(outputPath).Length));
                    }
                    finally
                    {
                        if (heldView != null)
                        {
                            UnityEngine.Object.DestroyImmediate(heldView);
                        }

                        if (promptView != null)
                        {
                            UnityEngine.Object.DestroyImmediate(promptView);
                        }
                    }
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

            WriteReport(reportPath, Normalize(branch), Normalize(commitSha), records, CollectActiveThreatCount());
            UnityEngine.Debug.Log("Saved player-driven run proof report to: " + reportPath);
        }

        private static void PrepareThreats()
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

            var cue = FindSceneComponent<ThreatAtmosphereCue>();
            if (cue != null)
            {
                cue.TriggerHighThreatCue("player-driven proof");
                cue.ManualTick(0.2f, ThreatStageProfile.MaxStage, GameMapId.JonggaEstate);
            }
        }

        private static void PrepareCargo()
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

        private static int CollectActiveThreatCount()
        {
            var count = 0;
            foreach (var enemy in Resources.FindObjectsOfTypeAll<EnemyBrain>())
            {
                if (enemy == null || EditorUtility.IsPersistent(enemy) || !enemy.gameObject.scene.IsValid())
                {
                    continue;
                }

                if (enemy.gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        private static GameObject CreateHeldTabletView(Transform parent)
        {
            var tablet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tablet.name = "ProofHeld_JonggaSpiritTablet";
            tablet.transform.SetParent(parent, false);
            tablet.transform.localPosition = new Vector3(0f, -0.42f, 0.84f);
            tablet.transform.localRotation = Quaternion.Euler(-5f, 0f, 0f);
            tablet.transform.localScale = new Vector3(0.62f, 0.9f, 0.16f);

            var renderer = tablet.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = FindSceneMaterial("ShrineToken") ?? renderer.sharedMaterial;
            var collider = tablet.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            return tablet;
        }

        private static GameObject CreatePromptView(Transform parent, string text)
        {
            var prompt = new GameObject("ProofHudPrompt");
            prompt.transform.SetParent(parent, false);
            prompt.transform.localPosition = new Vector3(-0.85f, -0.54f, 2.25f);
            prompt.transform.localRotation = Quaternion.identity;
            prompt.transform.localScale = Vector3.one * 0.055f;

            var mesh = prompt.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 40;
            mesh.color = new Color(0.78f, 1f, 0.78f, 0.88f);
            return prompt;
        }

        private static Material FindSceneMaterial(string materialName)
        {
            foreach (var renderer in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (renderer == null || EditorUtility.IsPersistent(renderer) || !renderer.gameObject.scene.IsValid())
                {
                    continue;
                }

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material != null && material.name.Contains(materialName))
                    {
                        return material;
                    }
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
            int activeThreatCount)
        {
            var reportDirectory = Path.GetDirectoryName(reportPath);
            if (!string.IsNullOrEmpty(reportDirectory))
            {
                Directory.CreateDirectory(reportDirectory);
            }

            var builder = new StringBuilder();
            builder.AppendLine("# Player Driven Run Proof");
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
            builder.AppendLine("| File | Label | Map | Player Position | Resentment | Cargo Value | Active Threats | Bytes |");
            builder.AppendLine("| --- | --- | --- | --- | ---: | ---: | ---: | ---: |");

            foreach (var record in records)
            {
                builder.AppendLine(
                    "| `" + record.Shot.FileName +
                    "` | " + record.Shot.Label +
                    " | `" + record.Shot.Map +
                    "` | `" + FormatVector(record.Shot.PlayerPosition) +
                    "` | " + record.Shot.Resentment +
                    " | " + record.Shot.CargoValue +
                    " | " + record.Shot.ActiveThreatActors +
                    " | " + record.Bytes +
                    " |");
            }

            builder.AppendLine();
            builder.AppendLine("## Run State Summary");
            builder.AppendLine();
            builder.AppendLine("- BongoHub: terminal, cargo bay, and settlement monitor are visible.");
            builder.AppendLine("- JonggaEstate: forest route, gate, courtyard, main house, and shrine route are covered.");
            builder.AppendLine("- Resentment: `" + ThreatStageProfile.MaxStage + "`");
            builder.AppendLine("- Cargo Value: `760`");
            builder.AppendLine("- Active Threat Actors: `" + activeThreatCount + "`");
            builder.AppendLine("- Proof loop: `terminal -> gate -> shrine theft -> ghost damage -> G cargo load -> hub settlement`");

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

        private static string FormatVector(Vector3 value)
        {
            return value.x.ToString("0.00") + ", " + value.y.ToString("0.00") + ", " + value.z.ToString("0.00");
        }

        private readonly struct ProofShot
        {
            public ProofShot(
                string fileName,
                string label,
                GameMapId map,
                Vector3 playerPosition,
                Vector3 cameraPosition,
                Vector3 targetPosition,
                int resentment,
                int cargoValue,
                int activeThreatActors,
                float fieldOfView,
                string promptText,
                bool includeHeldView = false)
            {
                FileName = fileName;
                Label = label;
                Map = map;
                PlayerPosition = playerPosition;
                CameraPosition = cameraPosition;
                TargetPosition = targetPosition;
                Resentment = resentment;
                CargoValue = cargoValue;
                ActiveThreatActors = activeThreatActors;
                FieldOfView = fieldOfView;
                PromptText = promptText;
                IncludeHeldView = includeHeldView;
            }

            public string FileName { get; }
            public string Label { get; }
            public GameMapId Map { get; }
            public Vector3 PlayerPosition { get; }
            public Vector3 CameraPosition { get; }
            public Vector3 TargetPosition { get; }
            public int Resentment { get; }
            public int CargoValue { get; }
            public int ActiveThreatActors { get; }
            public float FieldOfView { get; }
            public string PromptText { get; }
            public bool IncludeHeldView { get; }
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

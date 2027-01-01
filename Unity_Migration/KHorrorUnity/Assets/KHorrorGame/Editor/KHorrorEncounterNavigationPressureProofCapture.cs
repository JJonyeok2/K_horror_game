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
    public static class KHorrorEncounterNavigationPressureProofCapture
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string DefaultScreenshotRoot = "Artifacts/Screenshots/encounter-navigation-pressure";
        private const string DefaultReportPath = "Artifacts/Reports/encounter-navigation-pressure-proof.md";
        private const int ScreenshotWidth = 1280;
        private const int ScreenshotHeight = 720;

        private static readonly ProofShot[] Shots =
        {
            new ProofShot(
                "01-shrine-theft-grace.png",
                "Shrine theft grace window",
                "SHRINE THEFT\nGRACE CUE ONLY\nNO INSTANT HIT",
                new Vector3(-10.4f, 2.2f, 136.2f),
                new Vector3(-8f, 1.25f, 141f),
                66f),
            new ProofShot(
                "02-ghost-behind-paper-door.png",
                "Ghost delayed behind sealed paper door",
                "SEALED PAPER DOOR\nGHOST BLOCKED\nCHOOSE REAR ROUTE",
                new Vector3(-2.7f, 1.75f, 82.2f),
                new Vector3(-1.2f, 1.25f, 84.8f),
                64f),
            new ProofShot(
                "03-dokkaebi-forest-block.png",
                "Dokkaebi blocks forest extraction",
                "FOREST DOKKAEBI\nBLOCKS FRONT GATE LINE\nSPRINT OR FALL BACK",
                new Vector3(-6.2f, 2.4f, 43.2f),
                new Vector3(0f, 1.5f, 53f),
                62f),
            new ProofShot(
                "04-extraction-return-route.png",
                "Cargo extraction route choice",
                "CARGO 760\nROUTE: REAR HANOK -> FOREST\nBONGO EXTRACTION",
                new Vector3(-4.6f, 2.4f, 121.6f),
                new Vector3(-8f, 1.1f, 133.4f),
                66f)
        };

        [MenuItem("Tools/K Horror Migration/Capture Encounter Navigation Pressure Proof")]
        public static void CaptureEncounterNavigationPressureProof()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            CaptureEncounterNavigationPressureProofForTest(
                Path.Combine(projectRoot, DefaultScreenshotRoot),
                Path.Combine(projectRoot, DefaultReportPath),
                RunGit(projectRoot, "rev-parse --abbrev-ref HEAD"),
                RunGit(projectRoot, "rev-parse --short HEAD"));
        }

        public static void CaptureEncounterNavigationPressureProofForTest(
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
            var proofState = BuildProofState();
            Physics.SyncTransforms();

            var cameraObject = new GameObject("EncounterNavigationPressureProofCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 190f;
            camera.allowHDR = true;

            var fillLight = new GameObject("EncounterNavigationPressureProofFillLight").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.88f, 0.94f, 0.82f, 1f);
            fillLight.intensity = 1.15f;
            fillLight.transform.rotation = Quaternion.Euler(48f, -24f, 0f);
            fillLight.shadows = LightShadows.None;

            var cameraLight = new GameObject("EncounterNavigationPressureProofCameraLight").AddComponent<Light>();
            cameraLight.transform.SetParent(camera.transform, false);
            cameraLight.transform.localPosition = Vector3.zero;
            cameraLight.type = LightType.Point;
            cameraLight.color = new Color(0.92f, 1f, 0.84f, 1f);
            cameraLight.intensity = 1.7f;
            cameraLight.range = 13f;
            cameraLight.shadows = LightShadows.None;

            var previousAmbientMode = RenderSettings.ambientMode;
            var previousAmbientLight = RenderSettings.ambientLight;
            var previousFogDensity = RenderSettings.fogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.28f, 0.23f, 1f);
            RenderSettings.fogDensity = Mathf.Min(RenderSettings.fogDensity, 0.0068f);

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

                    var promptView = CreatePromptView(camera.transform, shot.PromptText);
                    try
                    {
                        var outputPath = Path.Combine(screenshotRoot, shot.FileName);
                        RenderCameraToPng(camera, outputPath, ScreenshotWidth, ScreenshotHeight);
                        records.Add(new ProofShotRecord(shot, new FileInfo(outputPath).Length));
                    }
                    finally
                    {
                        DestroyIfNeeded(promptView);
                    }
                }
            }
            finally
            {
                DestroyIfNeeded(cameraObject);
                DestroyIfNeeded(fillLight.gameObject);
                RenderSettings.ambientMode = previousAmbientMode;
                RenderSettings.ambientLight = previousAmbientLight;
                RenderSettings.fogDensity = previousFogDensity;
            }

            WriteReport(reportPath, Normalize(branch), Normalize(commitSha), proofState, records);
            UnityEngine.Debug.Log("Saved encounter navigation pressure proof report to: " + reportPath);
        }

        private static ProofState BuildProofState()
        {
            var graph = RouteThreatGraph.CreateJonggaEstateDefault();
            var pacing = new EncounterPacingDirector();
            var planner = new EnemyRoutePlanner();
            var log = new NavigationRiskCueLog();

            var grace = pacing.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                ThreatStageProfile.MaxStage,
                false,
                0,
                0,
                EncounterRunPhase.ShrineGrace,
                "shrine_altar",
                true,
                760));
            log.RecordPressureDecision(grace);

            var ghostIntent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Ghost,
                TerritoryKind.EstateInterior,
                "main_house_entry",
                "shrine_altar",
                true,
                false,
                EncounterRunPhase.ShrineEscape), graph);
            log.RecordIntent(ghostIntent);

            var routePressure = pacing.Evaluate(new EncounterPacingContext(
                GameMapId.JonggaEstate,
                TerritoryKind.EstateInterior,
                ThreatStageProfile.MaxStage,
                true,
                0,
                0,
                EncounterRunPhase.ShrineEscape,
                "rear_hanok_gate_third",
                true,
                760));
            log.RecordPressureDecision(routePressure);

            var dokkaebiIntent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Dokkaebi,
                TerritoryKind.ForestApproach,
                "forest_approach",
                "forest_jangseung",
                false,
                false,
                EncounterRunPhase.Approach), graph);
            log.RecordIntent(dokkaebiIntent);

            var dokkaebiBlockIntent = planner.Plan(new EnemyRouteContext(
                EnemyKind.Dokkaebi,
                TerritoryKind.ForestApproach,
                "forest_jangseung",
                "front_gate_choke",
                false,
                false,
                EncounterRunPhase.ExtractionReturn), graph);
            log.RecordIntent(dokkaebiBlockIntent);

            return new ProofState(
                760,
                "seal paper door -> take rear hanok route -> sprint forest extraction",
                log.Records);
        }

        private static GameObject CreatePromptView(Transform parent, string text)
        {
            var prompt = new GameObject("EncounterNavigationPressureProofPrompt");
            prompt.transform.SetParent(parent, false);
            prompt.transform.localPosition = new Vector3(0f, -0.55f, 2.3f);
            prompt.transform.localRotation = Quaternion.identity;
            prompt.transform.localScale = Vector3.one * 0.04f;

            var mesh = prompt.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 30;
            mesh.color = new Color(0.78f, 1f, 0.78f, 0.94f);
            return prompt;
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
            ProofState proofState,
            IReadOnlyList<ProofShotRecord> records)
        {
            var reportDirectory = Path.GetDirectoryName(reportPath);
            if (!string.IsNullOrEmpty(reportDirectory))
            {
                Directory.CreateDirectory(reportDirectory);
            }

            var builder = new StringBuilder();
            builder.AppendLine("# Encounter Navigation Pressure Proof");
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
            builder.AppendLine("| File | Label | Bytes |");
            builder.AppendLine("| --- | --- | ---: |");
            foreach (var record in records)
            {
                builder.AppendLine("| `" + record.Shot.FileName + "` | " + record.Shot.Label + " | " + record.Bytes + " |");
            }

            builder.AppendLine();
            builder.AppendLine("## Route Pressure State");
            builder.AppendLine();
            builder.AppendLine("- Cargo Value: `" + proofState.CargoValue + "`");
            builder.AppendLine("- Route Choice: `" + proofState.RouteChoice + "`");
            builder.AppendLine("- Proof loop: `shrine theft grace -> ghost behind sealed paper door -> rear hanok intercept -> dokkaebi forest block -> bongo extraction`");
            builder.AppendLine();
            builder.AppendLine("| Cue | Threat | Source | Target | Intent | Phase | Readable Cue |");
            builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
            foreach (var cue in proofState.Cues)
            {
                builder.AppendLine(
                    "| `" + cue.CueLabel +
                    "` | `" + cue.ThreatLabel +
                    "` | `" + cue.SourceNodeId +
                    "` | `" + cue.TargetNodeId +
                    "` | `" + cue.IntentType +
                    "` | `" + cue.Phase +
                    "` | " + cue.ReadableCue +
                    " |");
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

        private static void DestroyIfNeeded(UnityEngine.Object target)
        {
            if (target != null)
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();
        }

        private sealed class ProofState
        {
            public ProofState(int cargoValue, string routeChoice, IReadOnlyList<NavigationRiskCueRecord> cues)
            {
                CargoValue = cargoValue;
                RouteChoice = routeChoice;
                Cues = cues;
            }

            public int CargoValue { get; private set; }
            public string RouteChoice { get; private set; }
            public IReadOnlyList<NavigationRiskCueRecord> Cues { get; private set; }
        }

        private sealed class ProofShot
        {
            public ProofShot(
                string fileName,
                string label,
                string promptText,
                Vector3 cameraPosition,
                Vector3 targetPosition,
                float fieldOfView)
            {
                FileName = fileName;
                Label = label;
                PromptText = promptText;
                CameraPosition = cameraPosition;
                TargetPosition = targetPosition;
                FieldOfView = fieldOfView;
            }

            public string FileName { get; private set; }
            public string Label { get; private set; }
            public string PromptText { get; private set; }
            public Vector3 CameraPosition { get; private set; }
            public Vector3 TargetPosition { get; private set; }
            public float FieldOfView { get; private set; }
        }

        private sealed class ProofShotRecord
        {
            public ProofShotRecord(ProofShot shot, long bytes)
            {
                Shot = shot;
                Bytes = bytes;
            }

            public ProofShot Shot { get; private set; }
            public long Bytes { get; private set; }
        }
    }
}

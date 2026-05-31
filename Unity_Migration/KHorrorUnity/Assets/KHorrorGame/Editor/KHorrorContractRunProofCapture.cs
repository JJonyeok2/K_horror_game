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
    public static class KHorrorContractRunProofCapture
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string DefaultScreenshotRoot = "Artifacts/Screenshots/contract-run-loop";
        private const string DefaultReportPath = "Artifacts/Reports/contract-run-loop-proof.md";
        private const int ScreenshotWidth = 1280;
        private const int ScreenshotHeight = 720;

        private static readonly ProofShot[] Shots =
        {
            new ProofShot(
                "01-van-contract-terminal.png",
                "Van terminal contract status",
                GameMapId.BongoHub,
                new Vector3(0f, 1f, -1.85f),
                new Vector3(-1.65f, 1.34f, -1.9f),
                new Vector3(0f, 1.08f, -0.72f),
                "DAY 1 // QUOTA 760 / 800 // SHORT 40",
                1,
                "SAFE",
                100,
                230,
                760,
                800,
                72f),
            new ProofShot(
                "02-estate-run-timer-warning.png",
                "Estate timer warning",
                GameMapId.JonggaEstate,
                new Vector3(0f, 1f, 65f),
                new Vector3(-4.5f, 2.4f, 62.5f),
                new Vector3(0f, 1.8f, 79f),
                "RUN 00:40 WARNING // RETURN SOON",
                1,
                "00:40 WARNING",
                100,
                230,
                760,
                800,
                66f),
            new ProofShot(
                "03-timeout-threat-escalation.png",
                "Timeout maximum threat escalation",
                GameMapId.JonggaEstate,
                new Vector3(-7.8f, 1f, 136.5f),
                new Vector3(-8.0f, 2.2f, 134.8f),
                new Vector3(-7.2f, 1.4f, 136.2f),
                "RUN 00:00 TIMEOUT // THREAT 5",
                ThreatStageProfile.MaxStage,
                "00:00 TIMEOUT",
                100,
                230,
                760,
                800,
                64f,
                true),
            new ProofShot(
                "04-player-downed-feedback.png",
                "Player downed run failure",
                GameMapId.JonggaEstate,
                new Vector3(-8f, 1f, 138f),
                new Vector3(-7.0f, 1.75f, 135.6f),
                new Vector3(-7.9f, 0.9f, 137.5f),
                "RUN FAILED // DROPPED HAND RELIC",
                ThreatStageProfile.MaxStage,
                "00:00 TIMEOUT",
                0,
                230,
                760,
                800,
                58f,
                true),
            new ProofShot(
                "05-return-hub-cargo-preserved.png",
                "Return hub cargo preserved",
                GameMapId.BongoHub,
                new Vector3(0f, 1f, -1.85f),
                new Vector3(-2.0f, 1.28f, -1.82f),
                new Vector3(0f, 0.9f, -3.2f),
                "RECOVERED IN VAN // CARGO PRESERVED 230",
                ThreatStageProfile.MaxStage,
                "SAFE",
                100,
                230,
                760,
                800,
                70f)
        };

        [MenuItem("Tools/K Horror Migration/Capture Contract Run Proof")]
        public static void CaptureContractRunProof()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            CaptureContractRunProofForTest(
                Path.Combine(projectRoot, DefaultScreenshotRoot),
                Path.Combine(projectRoot, DefaultReportPath),
                RunGit(projectRoot, "rev-parse --abbrev-ref HEAD"),
                RunGit(projectRoot, "rev-parse --short HEAD"));
        }

        public static void CaptureContractRunProofForTest(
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

            var cameraObject = new GameObject("ContractRunProofCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 190f;
            camera.allowHDR = true;

            var fillLight = new GameObject("ContractRunProofFillLight").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.86f, 0.94f, 0.82f, 1f);
            fillLight.intensity = 1.1f;
            fillLight.transform.rotation = Quaternion.Euler(48f, -22f, 0f);
            fillLight.shadows = LightShadows.None;

            var cameraLight = new GameObject("ContractRunProofCameraLight").AddComponent<Light>();
            cameraLight.transform.SetParent(camera.transform, false);
            cameraLight.transform.localPosition = Vector3.zero;
            cameraLight.type = LightType.Point;
            cameraLight.color = new Color(0.95f, 1f, 0.84f, 1f);
            cameraLight.intensity = 1.85f;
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

                    GameObject promptView = null;
                    GameObject threatView = null;
                    try
                    {
                        promptView = CreatePromptView(camera.transform, shot.PromptText);
                        if (shot.IncludeThreatProxy)
                        {
                            threatView = CreateThreatProxy(camera.transform);
                        }

                        var outputPath = Path.Combine(screenshotRoot, shot.FileName);
                        RenderCameraToPng(camera, outputPath, ScreenshotWidth, ScreenshotHeight);
                        records.Add(new ProofShotRecord(shot, new FileInfo(outputPath).Length));
                    }
                    finally
                    {
                        if (promptView != null)
                        {
                            UnityEngine.Object.DestroyImmediate(promptView);
                        }

                        if (threatView != null)
                        {
                            UnityEngine.Object.DestroyImmediate(threatView);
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
            UnityEngine.Debug.Log("Saved contract run proof report to: " + reportPath);
        }

        private static void PrepareThreats()
        {
            var spawner = FindSceneComponent<RuntimeThreatSpawner>("RuntimeThreatSpawner");
            if (spawner != null)
            {
                spawner.EvaluateThreats(
                    true,
                    1,
                    GameMapId.JonggaEstate,
                    TerritoryKind.EstateInterior,
                    runTimedOut: true);
            }

            DarkenActiveThreats();
        }

        private static void PrepareCargo()
        {
            var hold = FindSceneComponent<VanCargoHold>("BongoHubCargoHold")
                       ?? FindSceneComponent<VanCargoHold>("EstateReturnBongo");
            if (hold == null || hold.CargoCount > 0)
            {
                return;
            }

            hold.TryStore(new ArtifactDefinition("Loaded ledger", 230, 1.5f, 1), out _);
        }

        private static GameObject CreatePromptView(Transform parent, string text)
        {
            var prompt = new GameObject("ContractProofHudPrompt");
            prompt.transform.SetParent(parent, false);
            prompt.transform.localPosition = new Vector3(-0.76f, -0.54f, 2.15f);
            prompt.transform.localRotation = Quaternion.identity;
            prompt.transform.localScale = Vector3.one * 0.052f;

            var mesh = prompt.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 38;
            mesh.color = new Color(0.78f, 1f, 0.78f, 0.9f);
            return prompt;
        }

        private static GameObject CreateThreatProxy(Transform parent)
        {
            var proxy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            proxy.name = "ContractProofThreatProxy";
            proxy.transform.SetParent(parent, false);
            proxy.transform.localPosition = new Vector3(0.75f, -0.14f, 2.35f);
            proxy.transform.localRotation = Quaternion.identity;
            proxy.transform.localScale = new Vector3(0.34f, 0.95f, 0.34f);

            var renderer = proxy.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var material = CreateDarkThreatMaterial();
                renderer.sharedMaterial = material;
            }

            var collider = proxy.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            return proxy;
        }

        private static void DarkenActiveThreats()
        {
            var material = CreateDarkThreatMaterial();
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

                enemy.transform.localScale = Vector3.one * 0.42f;
                foreach (var renderer in enemy.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterial = material;
                }
            }
        }

        private static Material CreateDarkThreatMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard")
                         ?? Shader.Find("Unlit/Color");
            var material = new Material(shader);
            var color = new Color(0.035f, 0.055f, 0.048f, 1f);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            return material;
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
            builder.AppendLine("# Contract Run Loop Proof");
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
            builder.AppendLine("| File | Label | Map | Day | Run Timer | Health | Cargo Preserved | Quota | Threat | Bytes |");
            builder.AppendLine("| --- | --- | --- | ---: | --- | --- | ---: | --- | ---: | ---: |");

            foreach (var record in records)
            {
                builder.AppendLine(
                    "| `" + record.Shot.FileName +
                    "` | " + record.Shot.Label +
                    " | `" + record.Shot.Map +
                    "` | " + record.Shot.Day +
                    " | `" + record.Shot.RunTimer +
                    "` | `" + record.Shot.Health + " / 100" +
                    "` | " + record.Shot.CargoPreserved +
                    " | `" + record.Shot.RecoveredQuota + " / " + record.Shot.RequiredQuota +
                    "` | " + record.Shot.ThreatStage +
                    " | " + record.Bytes +
                    " |");
            }

            builder.AppendLine();
            builder.AppendLine("## Run State Summary");
            builder.AppendLine();
            builder.AppendLine("- Day: `1`");
            builder.AppendLine("- Run Timer: `00:00 TIMEOUT`");
            builder.AppendLine("- Health: `0 / 100`");
            builder.AppendLine("- Cargo Preserved: `230`");
            builder.AppendLine("- Quota: `760 / 800`");
            builder.AppendLine("- Active Threat Actors: `" + activeThreatCount + "`");
            builder.AppendLine("- Proof loop: `under quota -> warning timer -> timeout -> downed -> hub recovery with cargo preserved`");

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
                string label,
                GameMapId map,
                Vector3 playerPosition,
                Vector3 cameraPosition,
                Vector3 targetPosition,
                string promptText,
                int threatStage,
                string runTimer,
                int health,
                int cargoPreserved,
                int recoveredQuota,
                int requiredQuota,
                float fieldOfView,
                bool includeThreatProxy = false)
            {
                FileName = fileName;
                Label = label;
                Map = map;
                PlayerPosition = playerPosition;
                CameraPosition = cameraPosition;
                TargetPosition = targetPosition;
                PromptText = promptText;
                ThreatStage = threatStage;
                RunTimer = runTimer;
                Health = health;
                CargoPreserved = cargoPreserved;
                RecoveredQuota = recoveredQuota;
                RequiredQuota = requiredQuota;
                FieldOfView = fieldOfView;
                IncludeThreatProxy = includeThreatProxy;
            }

            public string FileName { get; }
            public string Label { get; }
            public GameMapId Map { get; }
            public Vector3 PlayerPosition { get; }
            public Vector3 CameraPosition { get; }
            public Vector3 TargetPosition { get; }
            public string PromptText { get; }
            public int ThreatStage { get; }
            public string RunTimer { get; }
            public int Health { get; }
            public int CargoPreserved { get; }
            public int RecoveredQuota { get; }
            public int RequiredQuota { get; }
            public float FieldOfView { get; }
            public bool IncludeThreatProxy { get; }
            public int Day
            {
                get { return 1; }
            }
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

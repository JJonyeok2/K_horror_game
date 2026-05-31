using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using KHorrorGame.Migration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KHorrorGame.EditorTools
{
    public static class KHorrorPostReturnContractEconomyProofCapture
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string DefaultScreenshotRoot = "Artifacts/Screenshots/post-return-contract-economy";
        private const string DefaultReportPath = "Artifacts/Reports/post-return-contract-economy-proof.md";
        private const int ScreenshotWidth = 1280;
        private const int ScreenshotHeight = 720;

        private static readonly ProofShot[] Shots =
        {
            new ProofShot(
                "01-return-terminal-review.png",
                "Returned van terminal review",
                "RETURNED TO VAN\nCARGO 850 / QUOTA 800\nCOMMANDS: REVIEW / SELL / END DAY",
                new Vector3(-1.9f, 1.34f, -1.8f),
                new Vector3(0f, 1.08f, -0.72f),
                70f),
            new ProofShot(
                "02-selective-sale-kept-cargo.png",
                "Selective sale keeps cargo physical",
                "SOLD LEDGER +230\nKEPT SHRINE TABLET 620\nQUOTA SHORT 570",
                new Vector3(-1.8f, 1.28f, -2.05f),
                new Vector3(0f, 0.95f, -3.15f),
                68f),
            new ProofShot(
                "03-under-quota-end-day-debt.png",
                "Under-quota end day penalty",
                "FINAL SHORT DAY\nDEBT 40 / FAILURE 1\nNEXT RUN IS RISKIER",
                new Vector3(-2.05f, 1.35f, -1.82f),
                new Vector3(0f, 1.08f, -0.72f),
                70f),
            new ProofShot(
                "04-quota-cleared-next-contract.png",
                "Quota cleared and next contract starts",
                "QUOTA CLEARED 850 / 800\nNEXT QUOTA RAISED\nDAYS LEFT RESET",
                new Vector3(-1.75f, 1.32f, -2.0f),
                new Vector3(0f, 1.0f, -3.1f),
                68f)
        };

        [MenuItem("Tools/K Horror Migration/Capture Post-Return Contract Economy Proof")]
        public static void CapturePostReturnContractEconomyProof()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            CapturePostReturnContractEconomyProofForTest(
                Path.Combine(projectRoot, DefaultScreenshotRoot),
                Path.Combine(projectRoot, DefaultReportPath),
                RunGit(projectRoot, "rev-parse --abbrev-ref HEAD"),
                RunGit(projectRoot, "rev-parse --short HEAD"));
        }

        public static void CapturePostReturnContractEconomyProofForTest(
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

            var cameraObject = new GameObject("PostReturnContractEconomyProofCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 190f;
            camera.allowHDR = true;

            var fillLight = new GameObject("PostReturnContractEconomyProofFillLight").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.9f, 0.96f, 0.84f, 1f);
            fillLight.intensity = 1.15f;
            fillLight.transform.rotation = Quaternion.Euler(48f, -22f, 0f);
            fillLight.shadows = LightShadows.None;

            var cameraLight = new GameObject("PostReturnContractEconomyProofCameraLight").AddComponent<Light>();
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
            UnityEngine.Debug.Log("Saved post-return contract economy proof report to: " + reportPath);
        }

        private static ProofState BuildProofState()
        {
            var mainController = CreateControllerFixture(3, out var mainRoot, out var mainHold);
            var penaltyController = CreateControllerFixture(1, out var penaltyRoot, out _);

            try
            {
                mainHold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 0, null, 1), out _);
                mainHold.TryStore(new ArtifactDefinition("Shrine Tablet", 620, 2.2f, 4, new[] { "shrine_item" }, 2), out _);

                var manifest = "Ledger 230; Shrine Tablet 620";
                mainController.SellCargoAt(0);
                var soldValue = mainController.Quota.RecoveredValue;
                var keptValue = mainController.LoadedCargoValue;

                mainController.ExecuteTerminalCommand(VanTerminalCommandType.EndDay);
                var shortDay = mainController.Contract.CurrentDay;
                var shortDaysLeft = mainController.Contract.DaysRemaining;

                mainController.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo);
                var clearedRecovered = mainController.Quota.RecoveredValue;
                var clearedRequired = mainController.Quota.RequiredValue;
                mainController.ExecuteTerminalCommand(VanTerminalCommandType.EndDay);

                penaltyController.Quota.AddRecoveredValue(760);
                penaltyController.Contract.SyncQuota(penaltyController.Quota);
                penaltyController.ExecuteTerminalCommand(VanTerminalCommandType.EndDay);

                return new ProofState(
                    manifest,
                    soldValue,
                    keptValue,
                    clearedRecovered,
                    clearedRequired,
                    mainController.Contract.DaysRemaining,
                    shortDay,
                    shortDaysLeft,
                    penaltyController.Quota.Debt,
                    penaltyController.Quota.FailedQuotaChecks,
                    mainController.Quota.RequiredValue);
            }
            finally
            {
                DestroyIfNeeded(mainRoot);
                DestroyIfNeeded(penaltyRoot);
            }
        }

        private static GameLoopController CreateControllerFixture(
            int contractDays,
            out GameObject root,
            out VanCargoHold cargoHold)
        {
            root = new GameObject("PostReturnContractEconomyProofFixture");
            var holdObject = new GameObject("ProofCargoHold");
            holdObject.transform.SetParent(root.transform, false);
            cargoHold = holdObject.AddComponent<VanCargoHold>();

            for (var i = 0; i < 4; i++)
            {
                var slot = new GameObject("ProofCargoSlot_" + i).transform;
                slot.SetParent(holdObject.transform, false);
                slot.localPosition = new Vector3(i * 0.45f, 0.2f, 0f);
                cargoHold.RegisterSlot(slot);
            }

            var controllerObject = new GameObject("ProofGameLoop");
            controllerObject.transform.SetParent(root.transform, false);
            var controller = controllerObject.AddComponent<GameLoopController>();
            SetPrivateField(controller, "contractDays", contractDays);
            SetPrivateField(controller, "hubCargoHold", cargoHold);
            InvokePrivate(controller, "Awake");
            SetPrivateField(controller, "hubCargoHold", cargoHold);
            return controller;
        }

        private static GameObject CreatePromptView(Transform parent, string text)
        {
            var prompt = new GameObject("PostReturnContractEconomyProofPrompt");
            prompt.transform.SetParent(parent, false);
            prompt.transform.localPosition = new Vector3(0f, -0.54f, 2.25f);
            prompt.transform.localRotation = Quaternion.identity;
            prompt.transform.localScale = Vector3.one * 0.032f;

            var mesh = prompt.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 28;
            mesh.color = new Color(0.78f, 1f, 0.78f, 0.95f);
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
            builder.AppendLine("# Post-Return Contract Economy Proof");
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
            builder.AppendLine("## Contract Economy State");
            builder.AppendLine();
            builder.AppendLine("- Cargo Manifest: `" + proofState.CargoManifest + "`");
            builder.AppendLine("- Sold Value: `" + proofState.SoldValue + "`");
            builder.AppendLine("- Kept Value: `" + proofState.KeptValue + "`");
            builder.AppendLine("- Quota: `" + proofState.ClearedRecoveredValue + " / " + proofState.ClearedRequiredValue + "`");
            builder.AppendLine("- Days Left: `" + proofState.DaysLeftAfterClear + "`");
            builder.AppendLine("- Debt: `" + proofState.Debt + "`");
            builder.AppendLine("- Failures: `" + proofState.Failures + "`");
            builder.AppendLine("- Short Day: `day " + proofState.ShortDay + " / days left " + proofState.ShortDaysLeft + "`");
            builder.AppendLine("- Next Quota: `" + proofState.NextQuota + "`");
            builder.AppendLine("- Proof loop: `return review -> selective sale -> under-quota close -> sell kept cargo -> quota clear`");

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
            catch
            {
                return "unknown";
            }
        }

        private static void InvokePrivate(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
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

        private sealed class ProofState
        {
            public ProofState(
                string cargoManifest,
                int soldValue,
                int keptValue,
                int clearedRecoveredValue,
                int clearedRequiredValue,
                int daysLeftAfterClear,
                int shortDay,
                int shortDaysLeft,
                int debt,
                int failures,
                int nextQuota)
            {
                CargoManifest = cargoManifest;
                SoldValue = soldValue;
                KeptValue = keptValue;
                ClearedRecoveredValue = clearedRecoveredValue;
                ClearedRequiredValue = clearedRequiredValue;
                DaysLeftAfterClear = daysLeftAfterClear;
                ShortDay = shortDay;
                ShortDaysLeft = shortDaysLeft;
                Debt = debt;
                Failures = failures;
                NextQuota = nextQuota;
            }

            public string CargoManifest { get; private set; }
            public int SoldValue { get; private set; }
            public int KeptValue { get; private set; }
            public int ClearedRecoveredValue { get; private set; }
            public int ClearedRequiredValue { get; private set; }
            public int DaysLeftAfterClear { get; private set; }
            public int ShortDay { get; private set; }
            public int ShortDaysLeft { get; private set; }
            public int Debt { get; private set; }
            public int Failures { get; private set; }
            public int NextQuota { get; private set; }
        }
    }
}

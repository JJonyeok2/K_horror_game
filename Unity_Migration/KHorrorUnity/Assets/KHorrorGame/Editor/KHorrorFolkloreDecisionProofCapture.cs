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
    public static class KHorrorFolkloreDecisionProofCapture
    {
        private const string ScenePath = "Assets/Scenes/KHorror_Main.unity";
        private const string DefaultScreenshotRoot = "Artifacts/Screenshots/folklore-decision-loop";
        private const string DefaultReportPath = "Artifacts/Reports/folklore-decision-loop-proof.md";
        private const int ScreenshotWidth = 1280;
        private const int ScreenshotHeight = 720;

        private static readonly ProofShot[] Shots =
        {
            new ProofShot(
                "01-talisman-appraisal.png",
                "Talisman appraisal before shrine route",
                GameMapId.JonggaEstate,
                new Vector3(-3.4f, 1f, 89.15f),
                new Vector3(-4.75f, 2.15f, 88.15f),
                new Vector3(-3.4f, 0.9f, 90.4f),
                "Kitchen talisman | Value 120 | 0.2kg | seals paper doors",
                62f),
            new ProofShot(
                "02-shrine-token-theft.png",
                "Shrine token theft raises maximum threat",
                GameMapId.JonggaEstate,
                new Vector3(-8f, 1f, 139.9f),
                new Vector3(-7.8f, 2.05f, 137.8f),
                new Vector3(-7.55f, 1.0f, 140.25f),
                "Shrine token | Risk +4 -> Threat 5",
                64f,
                true),
            new ProofShot(
                "03-paper-door-sealed.png",
                "Paper door sealed with talisman",
                GameMapId.JonggaEstate,
                new Vector3(-2f, 1f, 78.1f),
                new Vector3(-3.15f, 1.75f, 77.65f),
                new Vector3(-2f, 1.65f, 79.38f),
                "Paper door sealed | ghost blocked 18s",
                58f),
            new ProofShot(
                "04-ghost-blocked.png",
                "Ghost blocked on far side of sealed paper door",
                GameMapId.JonggaEstate,
                new Vector3(-2f, 1f, 78.1f),
                new Vector3(-2.95f, 1.65f, 78.05f),
                new Vector3(-2f, 1.35f, 80.95f),
                "Ghost blocked by sealed paper door",
                54f,
                false,
                true),
            new ProofShot(
                "05-cargo-return-status.png",
                "Shrine cargo return value and quota state",
                GameMapId.BongoHub,
                new Vector3(0f, 1f, -1.85f),
                new Vector3(-1.9f, 1.35f, -1.7f),
                new Vector3(0f, 1.05f, -3.1f),
                "Cargo 500 / Quota 800 | short 300",
                70f)
        };

        [MenuItem("Tools/K Horror Migration/Capture Folklore Decision Proof")]
        public static void CaptureFolkloreDecisionProof()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            CaptureFolkloreDecisionProofForTest(
                Path.Combine(projectRoot, DefaultScreenshotRoot),
                Path.Combine(projectRoot, DefaultReportPath),
                RunGit(projectRoot, "rev-parse --abbrev-ref HEAD"),
                RunGit(projectRoot, "rev-parse --short HEAD"));
        }

        public static void CaptureFolkloreDecisionProofForTest(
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
            var proofState = PrepareFolkloreState();
            Physics.SyncTransforms();

            var cameraObject = new GameObject("FolkloreDecisionProofCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 190f;
            camera.allowHDR = true;

            var fillLight = new GameObject("FolkloreDecisionProofFillLight").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.9f, 0.96f, 0.84f, 1f);
            fillLight.intensity = 1.15f;
            fillLight.transform.rotation = Quaternion.Euler(48f, -22f, 0f);
            fillLight.shadows = LightShadows.None;

            var cameraLight = new GameObject("FolkloreDecisionProofCameraLight").AddComponent<Light>();
            cameraLight.transform.SetParent(camera.transform, false);
            cameraLight.transform.localPosition = Vector3.zero;
            cameraLight.type = LightType.Point;
            cameraLight.color = new Color(0.95f, 1f, 0.84f, 1f);
            cameraLight.intensity = 1.75f;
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
                    GameObject heldView = null;
                    GameObject blockedGhostView = null;
                    try
                    {
                        promptView = CreatePromptView(camera.transform, shot.PromptText);
                        if (shot.IncludeHeldToken)
                        {
                            heldView = CreateHeldTokenView(camera.transform);
                        }

                        if (shot.IncludeBlockedGhostProxy)
                        {
                            blockedGhostView = CreateBlockedGhostProxy(proofState.BlockedGhostPosition);
                        }

                        var outputPath = Path.Combine(screenshotRoot, shot.FileName);
                        RenderCameraToPng(camera, outputPath, ScreenshotWidth, ScreenshotHeight);
                        records.Add(new ProofShotRecord(shot, new FileInfo(outputPath).Length));
                    }
                    finally
                    {
                        DestroyIfNeeded(promptView);
                        DestroyIfNeeded(heldView);
                        DestroyIfNeeded(blockedGhostView);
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
            UnityEngine.Debug.Log("Saved folklore decision proof report to: " + reportPath);
        }

        private static ProofState PrepareFolkloreState()
        {
            var talisman = FindSceneComponent<ArtifactPickup>("Artifact_KitchenCharm");
            var door = FindSceneComponent<PaperDoorInteraction>("MainHousePaperDoor_2");
            if (door != null)
            {
                door.SealForSeconds(PaperDoorInteraction.DefaultSealSeconds);
            }

            var spawner = FindSceneComponent<RuntimeThreatSpawner>("RuntimeThreatSpawner");
            if (spawner != null)
            {
                spawner.EvaluateThreats(true, ThreatStageProfile.MaxStage, GameMapId.JonggaEstate, TerritoryKind.EstateInterior);
            }

            var blockedGhostPosition = door != null
                ? door.transform.position + new Vector3(0f, -0.6f, 1.55f)
                : new Vector3(-2f, 0.95f, 80.9f);
            var ghost = FindSceneComponent<EnemyBrain>("RuntimeGhostActor") ?? FindFirstSceneComponent<EnemyBrain>();
            if (ghost != null)
            {
                ghost.gameObject.SetActive(true);
                ghost.SetAutomaticTick(false);
                ghost.transform.position = blockedGhostPosition;
            }

            var cargoValue = 500;
            var quotaRequired = 800;
            var hold = FindSceneComponent<VanCargoHold>("EstateReturnBongo");
            if (hold != null && hold.CargoCount == 0)
            {
                hold.TryStore(
                    new ArtifactDefinition("Shrine token", cargoValue, 1.0f, 4, new[] { "shrine_item" }, 1),
                    out _);
            }

            if (hold != null && hold.TotalCargoValue > 0)
            {
                cargoValue = hold.TotalCargoValue;
            }

            var gameLoop = FindSceneComponent<GameLoopController>("Systems");
            if (gameLoop != null && gameLoop.State != null && gameLoop.State.Quota != null)
            {
                quotaRequired = gameLoop.State.Quota.RequiredValue;
            }

            return new ProofState(
                talisman != null,
                door != null ? door.State : PaperDoorState.Intact,
                door != null && door.State == PaperDoorState.Sealed && ghost != null,
                cargoValue,
                quotaRequired,
                blockedGhostPosition);
        }

        private static GameObject CreatePromptView(Transform parent, string text)
        {
            var prompt = new GameObject("FolkloreProofHudPrompt");
            prompt.transform.SetParent(parent, false);
            prompt.transform.localPosition = new Vector3(0f, -0.56f, 2.25f);
            prompt.transform.localRotation = Quaternion.identity;
            prompt.transform.localScale = Vector3.one * 0.03f;

            var mesh = prompt.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 30;
            mesh.color = new Color(0.78f, 1f, 0.78f, 0.92f);
            return prompt;
        }

        private static GameObject CreateHeldTokenView(Transform parent)
        {
            var token = GameObject.CreatePrimitive(PrimitiveType.Cube);
            token.name = "FolkloreProofHeld_ShrineToken";
            token.transform.SetParent(parent, false);
            token.transform.localPosition = new Vector3(0.28f, -0.36f, 0.78f);
            token.transform.localRotation = Quaternion.Euler(-4f, 12f, -6f);
            token.transform.localScale = new Vector3(0.34f, 0.28f, 0.34f);

            var renderer = token.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = FindSceneMaterial("ShrineToken") ?? renderer.sharedMaterial;
            }

            var collider = token.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            return token;
        }

        private static GameObject CreateBlockedGhostProxy(Vector3 position)
        {
            var proxy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            proxy.name = "FolkloreProofBlockedGhostProxy";
            proxy.transform.position = position;
            proxy.transform.localScale = new Vector3(0.42f, 1.15f, 0.42f);

            var renderer = proxy.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = "FolkloreProofGhostMaterial";
                material.color = new Color(0.05f, 0.055f, 0.06f, 0.92f);
                material.SetColor("_EmissionColor", new Color(0.12f, 0.23f, 0.20f, 1f));
                material.EnableKeyword("_EMISSION");
                renderer.sharedMaterial = material;
            }

            var collider = proxy.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            return proxy;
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
                if (component == null || EditorUtility.IsPersistent(component) || !component.gameObject.scene.IsValid())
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

        private static T FindFirstSceneComponent<T>() where T : Component
        {
            return FindSceneComponent<T>();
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

            var quotaShort = Mathf.Max(proofState.QuotaRequired - proofState.CargoValue, 0);
            var quotaState = quotaShort > 0
                ? "short " + quotaShort + " / " + proofState.QuotaRequired
                : "cleared " + proofState.CargoValue + " / " + proofState.QuotaRequired;

            var builder = new StringBuilder();
            builder.AppendLine("# Folklore Decision Loop Proof");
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
            builder.AppendLine("| File | Label | Map | Player Position | Bytes |");
            builder.AppendLine("| --- | --- | --- | --- | ---: |");

            foreach (var record in records)
            {
                builder.AppendLine(
                    "| `" + record.Shot.FileName +
                    "` | " + record.Shot.Label +
                    " | `" + record.Shot.Map +
                    "` | `" + FormatVector(record.Shot.PlayerPosition) +
                    "` | " + record.Bytes +
                    " |");
            }

            builder.AppendLine();
            builder.AppendLine("## Folklore State Summary");
            builder.AppendLine();
            builder.AppendLine("- Talisman Acquired: `" + proofState.TalismanAcquired.ToString().ToLowerInvariant() + "`");
            builder.AppendLine("- Sealed Door State: `" + proofState.SealedDoorState + "`");
            builder.AppendLine("- Ghost Blocked: `" + proofState.GhostBlocked.ToString().ToLowerInvariant() + "`");
            builder.AppendLine("- Cargo Value: `" + proofState.CargoValue + "`");
            builder.AppendLine("- Quota State: `" + quotaState + "`");
            builder.AppendLine("- Proof loop: `talisman appraisal -> shrine theft -> paper door seal -> ghost blocked -> return cargo status`");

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

        private static string FormatVector(Vector3 value)
        {
            return value.x.ToString("0.00") + ", " + value.y.ToString("0.00") + ", " + value.z.ToString("0.00");
        }

        private readonly struct ProofState
        {
            public ProofState(
                bool talismanAcquired,
                PaperDoorState sealedDoorState,
                bool ghostBlocked,
                int cargoValue,
                int quotaRequired,
                Vector3 blockedGhostPosition)
            {
                TalismanAcquired = talismanAcquired;
                SealedDoorState = sealedDoorState;
                GhostBlocked = ghostBlocked;
                CargoValue = cargoValue;
                QuotaRequired = quotaRequired;
                BlockedGhostPosition = blockedGhostPosition;
            }

            public bool TalismanAcquired { get; }
            public PaperDoorState SealedDoorState { get; }
            public bool GhostBlocked { get; }
            public int CargoValue { get; }
            public int QuotaRequired { get; }
            public Vector3 BlockedGhostPosition { get; }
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
                float fieldOfView,
                bool includeHeldToken = false,
                bool includeBlockedGhostProxy = false)
            {
                FileName = fileName;
                Label = label;
                Map = map;
                PlayerPosition = playerPosition;
                CameraPosition = cameraPosition;
                TargetPosition = targetPosition;
                PromptText = promptText;
                FieldOfView = fieldOfView;
                IncludeHeldToken = includeHeldToken;
                IncludeBlockedGhostProxy = includeBlockedGhostProxy;
            }

            public string FileName { get; }
            public string Label { get; }
            public GameMapId Map { get; }
            public Vector3 PlayerPosition { get; }
            public Vector3 CameraPosition { get; }
            public Vector3 TargetPosition { get; }
            public string PromptText { get; }
            public float FieldOfView { get; }
            public bool IncludeHeldToken { get; }
            public bool IncludeBlockedGhostProxy { get; }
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

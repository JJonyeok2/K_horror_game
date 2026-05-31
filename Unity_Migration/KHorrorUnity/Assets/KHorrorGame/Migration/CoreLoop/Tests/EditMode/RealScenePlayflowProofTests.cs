using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class RealScenePlayflowProofTests
    {
        private static readonly string[] ExpectedScreenshots =
        {
            "01-bongo-terminal.png",
            "02-forest-approach.png",
            "03-front-gate.png",
            "04-courtyard-main-house.png",
            "05-shrine-threat.png",
            "06-cargo-settlement.png"
        };

        [Test]
        public void RealScenePlayflowCaptureWritesMainSceneScreenshotsAndReport()
        {
            var proofRoot = Path.Combine(Application.temporaryCachePath, "real-scene-playflow-proof-test");
            var screenshotRoot = Path.Combine(proofRoot, "Screenshots");
            var reportPath = Path.Combine(proofRoot, "real-scene-playflow-proof.md");

            if (Directory.Exists(proofRoot))
            {
                Directory.Delete(proofRoot, true);
            }

            var captureType = FindLoadedType("KHorrorGame.EditorTools.KHorrorRealSceneProofCapture");
            Assert.IsNotNull(captureType, "Real scene proof capture editor type should be loaded in EditMode.");

            var method = captureType.GetMethod(
                "CaptureRealScenePlayflowProofForTest",
                BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "Real scene proof capture should expose a testable entry point.");

            method.Invoke(null, new object[] { screenshotRoot, reportPath, "codex-test-branch", "test-sha" });

            foreach (var screenshotName in ExpectedScreenshots)
            {
                var path = Path.Combine(screenshotRoot, screenshotName);
                Assert.IsTrue(File.Exists(path), screenshotName + " should be generated from KHorror_Main.");
                Assert.Greater(new FileInfo(path).Length, 12000, screenshotName + " should contain rendered scene data.");
            }

            Assert.IsTrue(File.Exists(reportPath), "Real scene playflow report should be generated.");
            var report = File.ReadAllText(reportPath);
            StringAssert.Contains("test-sha", report);
            StringAssert.Contains("BongoTerminalTablet", report);
            StringAssert.Contains("Artifact_JonggaSpiritTablet", report);
            StringAssert.Contains("## Active Threat Actors", report);
            StringAssert.Contains("Count: `4`", report);
            StringAssert.Contains("RuntimeGhostActor_04", report);
            StringAssert.Contains("territory=EstateInterior", report);
            StringAssert.Contains("renderer=True", report);
            StringAssert.Contains("collider=True", report);

            foreach (var screenshotName in ExpectedScreenshots)
            {
                StringAssert.Contains(screenshotName, report);
            }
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
    }
}

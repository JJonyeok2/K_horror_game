using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class PlayerDrivenRunProofCaptureTests
    {
        private static readonly string[] ExpectedScreenshots =
        {
            "01-bongo-terminal.png",
            "02-forest-gate-route.png",
            "03-courtyard-main-house.png",
            "04-held-shrine-tablet.png",
            "05-threat-contact.png",
            "06-cargo-settled.png"
        };

        [Test]
        public void PlayerDrivenRunCaptureWritesSixScreenshotsAndStateReport()
        {
            var proofRoot = Path.Combine(Application.temporaryCachePath, "player-driven-run-proof-test");
            var screenshotRoot = Path.Combine(proofRoot, "Screenshots");
            var reportPath = Path.Combine(proofRoot, "player-driven-run-proof.md");

            if (Directory.Exists(proofRoot))
            {
                Directory.Delete(proofRoot, true);
            }

            var captureType = FindLoadedType("KHorrorGame.EditorTools.KHorrorPlayerDrivenRunProofCapture");
            Assert.IsNotNull(captureType, "Player-driven run proof capture editor type should be loaded in EditMode.");

            var method = captureType.GetMethod(
                "CapturePlayerDrivenRunProofForTest",
                BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "Player-driven run proof capture should expose a testable entry point.");

            method.Invoke(null, new object[] { screenshotRoot, reportPath, "codex-test-branch", "test-sha" });

            foreach (var screenshotName in ExpectedScreenshots)
            {
                var path = Path.Combine(screenshotRoot, screenshotName);
                Assert.IsTrue(File.Exists(path), screenshotName + " should be generated from KHorror_Main.");
                Assert.Greater(new FileInfo(path).Length, 12000, screenshotName + " should contain rendered scene data.");
            }

            Assert.IsTrue(File.Exists(reportPath), "Player-driven run proof report should be generated.");
            var report = File.ReadAllText(reportPath);
            StringAssert.Contains("test-sha", report);
            StringAssert.Contains("BongoHub", report);
            StringAssert.Contains("JonggaEstate", report);
            StringAssert.Contains("Resentment: `5`", report);
            StringAssert.Contains("Cargo Value: `760`", report);
            StringAssert.Contains("Active Threat Actors: `4`", report);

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

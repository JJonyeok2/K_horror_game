using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class FolkloreDecisionProofCaptureTests
    {
        private static readonly string[] ExpectedScreenshots =
        {
            "01-talisman-appraisal.png",
            "02-shrine-token-theft.png",
            "03-paper-door-sealed.png",
            "04-ghost-blocked.png",
            "05-cargo-return-status.png"
        };

        [Test]
        public void FolkloreDecisionCaptureWritesFiveScreenshotsAndStateReport()
        {
            var proofRoot = Path.Combine(Application.temporaryCachePath, "folklore-decision-proof-test");
            var screenshotRoot = Path.Combine(proofRoot, "Screenshots");
            var reportPath = Path.Combine(proofRoot, "folklore-decision-loop-proof.md");

            if (Directory.Exists(proofRoot))
            {
                Directory.Delete(proofRoot, true);
            }

            var captureType = FindLoadedType("KHorrorGame.EditorTools.KHorrorFolkloreDecisionProofCapture");
            Assert.IsNotNull(captureType, "Folklore decision proof capture editor type should be loaded in EditMode.");

            var method = captureType.GetMethod(
                "CaptureFolkloreDecisionProofForTest",
                BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "Folklore decision proof capture should expose a testable entry point.");

            method.Invoke(null, new object[] { screenshotRoot, reportPath, "codex-test-branch", "test-sha" });

            foreach (var screenshotName in ExpectedScreenshots)
            {
                var path = Path.Combine(screenshotRoot, screenshotName);
                Assert.IsTrue(File.Exists(path), screenshotName + " should be generated from KHorror_Main.");
                Assert.Greater(new FileInfo(path).Length, 12000, screenshotName + " should contain rendered scene data.");
            }

            Assert.IsTrue(File.Exists(reportPath), "Folklore decision proof report should be generated.");
            var report = File.ReadAllText(reportPath);
            StringAssert.Contains("test-sha", report);
            StringAssert.Contains("Talisman Acquired: `true`", report);
            StringAssert.Contains("Sealed Door State: `Sealed`", report);
            StringAssert.Contains("Ghost Blocked: `true`", report);
            StringAssert.Contains("Cargo Value: `500`", report);
            StringAssert.Contains("Quota State: `short 300 / 800`", report);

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

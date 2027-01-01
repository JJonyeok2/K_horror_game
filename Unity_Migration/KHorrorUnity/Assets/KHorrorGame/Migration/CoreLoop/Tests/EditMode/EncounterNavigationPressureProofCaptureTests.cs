using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class EncounterNavigationPressureProofCaptureTests
    {
        private static readonly string[] ExpectedScreenshots =
        {
            "01-shrine-theft-grace.png",
            "02-ghost-behind-paper-door.png",
            "03-dokkaebi-forest-block.png",
            "04-extraction-return-route.png"
        };

        [Test]
        public void EncounterNavigationPressureCaptureWritesScreenshotsAndRouteReport()
        {
            var proofRoot = Path.Combine(Application.temporaryCachePath, "encounter-navigation-pressure-proof-test");
            var screenshotRoot = Path.Combine(proofRoot, "Screenshots");
            var reportPath = Path.Combine(proofRoot, "encounter-navigation-pressure-proof.md");

            if (Directory.Exists(proofRoot))
            {
                Directory.Delete(proofRoot, true);
            }

            var captureType = FindLoadedType("KHorrorGame.EditorTools.KHorrorEncounterNavigationPressureProofCapture");
            Assert.IsNotNull(captureType, "Encounter navigation pressure proof capture editor type should be loaded.");

            var method = captureType.GetMethod(
                "CaptureEncounterNavigationPressureProofForTest",
                BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "Encounter proof capture should expose a testable entry point.");

            method.Invoke(null, new object[] { screenshotRoot, reportPath, "codex-test-branch", "test-sha" });

            foreach (var screenshotName in ExpectedScreenshots)
            {
                var path = Path.Combine(screenshotRoot, screenshotName);
                Assert.IsTrue(File.Exists(path), screenshotName + " should be generated from KHorror_Main.");
                Assert.Greater(new FileInfo(path).Length, 12000, screenshotName + " should contain rendered scene data.");
            }

            Assert.IsTrue(File.Exists(reportPath), "Encounter navigation pressure proof report should be generated.");
            var report = File.ReadAllText(reportPath);
            StringAssert.Contains("test-sha", report);
            StringAssert.Contains("route_segment_pressure", report);
            StringAssert.Contains("behind_sealed_paper_door", report);
            StringAssert.Contains("forest_dokkaebi_lure", report);
            StringAssert.Contains("forest_dokkaebi_block", report);
            StringAssert.Contains("Cargo Value: `760`", report);
            StringAssert.Contains("Route Choice: `seal paper door -> take rear hanok route -> sprint forest extraction`", report);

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

using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class ContractRunProofCaptureTests
    {
        private static readonly string[] ExpectedScreenshots =
        {
            "01-van-contract-terminal.png",
            "02-estate-run-timer-warning.png",
            "03-timeout-threat-escalation.png",
            "04-player-downed-feedback.png",
            "05-return-hub-cargo-preserved.png"
        };

        [Test]
        public void ContractRunCaptureWritesFiveScreenshotsAndStateReport()
        {
            var proofRoot = Path.Combine(Application.temporaryCachePath, "contract-run-proof-test");
            var screenshotRoot = Path.Combine(proofRoot, "Screenshots");
            var reportPath = Path.Combine(proofRoot, "contract-run-loop-proof.md");

            if (Directory.Exists(proofRoot))
            {
                Directory.Delete(proofRoot, true);
            }

            var captureType = FindLoadedType("KHorrorGame.EditorTools.KHorrorContractRunProofCapture");
            Assert.IsNotNull(captureType, "Contract run proof capture editor type should be loaded in EditMode.");

            var method = captureType.GetMethod(
                "CaptureContractRunProofForTest",
                BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "Contract run proof capture should expose a testable entry point.");

            method.Invoke(null, new object[] { screenshotRoot, reportPath, "codex-test-branch", "test-sha" });

            foreach (var screenshotName in ExpectedScreenshots)
            {
                var path = Path.Combine(screenshotRoot, screenshotName);
                Assert.IsTrue(File.Exists(path), screenshotName + " should be generated from KHorror_Main.");
                Assert.Greater(new FileInfo(path).Length, 12000, screenshotName + " should contain rendered scene data.");
            }

            Assert.IsTrue(File.Exists(reportPath), "Contract run proof report should be generated.");
            var report = File.ReadAllText(reportPath);
            StringAssert.Contains("test-sha", report);
            StringAssert.Contains("Day: `1`", report);
            StringAssert.Contains("Run Timer: `00:00 TIMEOUT`", report);
            StringAssert.Contains("Health: `0 / 100`", report);
            StringAssert.Contains("Cargo Preserved: `230`", report);
            StringAssert.Contains("Quota: `760 / 800`", report);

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

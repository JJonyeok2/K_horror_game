using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class PostReturnContractEconomyProofCaptureTests
    {
        private static readonly string[] ExpectedScreenshots =
        {
            "01-return-terminal-review.png",
            "02-selective-sale-kept-cargo.png",
            "03-under-quota-end-day-debt.png",
            "04-quota-cleared-next-contract.png"
        };

        [Test]
        public void PostReturnContractEconomyCaptureWritesScreenshotsAndStateReport()
        {
            var proofRoot = Path.Combine(Application.temporaryCachePath, "post-return-contract-economy-proof-test");
            var screenshotRoot = Path.Combine(proofRoot, "Screenshots");
            var reportPath = Path.Combine(proofRoot, "post-return-contract-economy-proof.md");

            if (Directory.Exists(proofRoot))
            {
                Directory.Delete(proofRoot, true);
            }

            var captureType = FindLoadedType("KHorrorGame.EditorTools.KHorrorPostReturnContractEconomyProofCapture");
            Assert.IsNotNull(captureType, "Post-return contract proof capture editor type should be loaded in EditMode.");

            var method = captureType.GetMethod(
                "CapturePostReturnContractEconomyProofForTest",
                BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "Post-return contract proof capture should expose a testable entry point.");

            method.Invoke(null, new object[] { screenshotRoot, reportPath, "codex-test-branch", "test-sha" });

            foreach (var screenshotName in ExpectedScreenshots)
            {
                var path = Path.Combine(screenshotRoot, screenshotName);
                Assert.IsTrue(File.Exists(path), screenshotName + " should be generated from KHorror_Main.");
                Assert.Greater(new FileInfo(path).Length, 12000, screenshotName + " should contain rendered scene data.");
            }

            Assert.IsTrue(File.Exists(reportPath), "Post-return contract economy proof report should be generated.");
            var report = File.ReadAllText(reportPath);
            StringAssert.Contains("test-sha", report);
            StringAssert.Contains("Cargo Manifest: `Ledger 230; Shrine Tablet 620`", report);
            StringAssert.Contains("Sold Value: `230`", report);
            StringAssert.Contains("Kept Value: `620`", report);
            StringAssert.Contains("Quota: `850 / 800`", report);
            StringAssert.Contains("Days Left: `3`", report);
            StringAssert.Contains("Debt: `40`", report);
            StringAssert.Contains("Failures: `1`", report);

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

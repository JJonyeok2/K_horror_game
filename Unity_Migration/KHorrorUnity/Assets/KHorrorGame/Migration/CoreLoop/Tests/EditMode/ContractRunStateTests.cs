using NUnit.Framework;

namespace KHorrorGame.Migration.Tests
{
    public sealed class ContractRunStateTests
    {
        [Test]
        public void StartsFirstContractWithDeadlineQuotaAndInactiveRunTimer()
        {
            var state = new ContractRunState(startingRequiredQuota: 800, contractDays: 3, warningThresholdSeconds: 45f);

            Assert.AreEqual(1, state.CurrentDay);
            Assert.AreEqual(3, state.DaysRemaining);
            Assert.AreEqual(800, state.RequiredQuotaValue);
            Assert.AreEqual(0, state.RecoveredQuotaValue);
            Assert.IsFalse(state.IsRunTimerActive);
            Assert.IsFalse(state.IsWarning);
            Assert.AreEqual(ContractRunResult.None, state.LastRunResult);
        }

        [Test]
        public void EstateRunTimerCountsDownWarnsAndTimesOut()
        {
            var state = new ContractRunState(startingRequiredQuota: 800, contractDays: 3, warningThresholdSeconds: 45f);

            state.StartEstateRun(120f);

            Assert.IsTrue(state.IsRunTimerActive);
            Assert.AreEqual(120f, state.RunSecondsRemaining);

            state.TickRun(80f);

            Assert.AreEqual(40f, state.RunSecondsRemaining);
            Assert.IsTrue(state.IsWarning);
            Assert.AreEqual(ContractRunResult.None, state.LastRunResult);

            state.TickRun(50f);

            Assert.AreEqual(0f, state.RunSecondsRemaining);
            Assert.IsFalse(state.IsRunTimerActive);
            Assert.IsTrue(state.IsTimedOut);
            Assert.AreEqual(ContractRunResult.Timeout, state.LastRunResult);
        }

        [Test]
        public void ClosingUnderQuotaDayTracksShortfallBeforeContractFails()
        {
            var quota = new QuotaTracker(800);
            var state = new ContractRunState(startingRequiredQuota: quota.RequiredValue, contractDays: 3, warningThresholdSeconds: 45f);

            quota.AddRecoveredValue(760);
            var result = state.CloseDay(quota);

            Assert.AreEqual(ContractDayCloseResult.QuotaShort, result);
            Assert.AreEqual(2, state.DaysRemaining);
            Assert.AreEqual(2, state.CurrentDay);
            Assert.AreEqual(40, state.ShortfallValue);
            Assert.AreEqual(0, state.FailedContracts);
            Assert.AreEqual(0, quota.FailedQuotaChecks);
        }

        [Test]
        public void FinalUnderQuotaDayRecordsDebtAndFailedContract()
        {
            var quota = new QuotaTracker(800);
            var state = new ContractRunState(startingRequiredQuota: quota.RequiredValue, contractDays: 1, warningThresholdSeconds: 45f);

            quota.AddRecoveredValue(760);
            var result = state.CloseDay(quota);

            Assert.AreEqual(ContractDayCloseResult.ContractFailed, result);
            Assert.AreEqual(0, state.DaysRemaining);
            Assert.AreEqual(1, state.FailedContracts);
            Assert.AreEqual(1, quota.FailedQuotaChecks);
            Assert.AreEqual(40, quota.Debt);
            Assert.AreEqual(40, state.ShortfallValue);
        }

        [Test]
        public void ClearedQuotaStartsNextContractWithHigherTarget()
        {
            var quota = new QuotaTracker(800);
            var state = new ContractRunState(startingRequiredQuota: quota.RequiredValue, contractDays: 3, warningThresholdSeconds: 45f);

            quota.AddRecoveredValue(830);
            var result = state.CloseDay(quota);

            Assert.AreEqual(ContractDayCloseResult.QuotaCleared, result);
            Assert.AreEqual(1, state.CompletedContracts);
            Assert.AreEqual(1, state.CurrentDay);
            Assert.AreEqual(3, state.DaysRemaining);
            Assert.Greater(quota.RequiredValue, 800);
            Assert.AreEqual(quota.RequiredValue, state.RequiredQuotaValue);
            Assert.AreEqual(0, quota.RecoveredValue);
            Assert.AreEqual(0, state.RecoveredQuotaValue);
        }
    }
}

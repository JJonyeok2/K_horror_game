using System;

namespace KHorrorGame.Migration
{
    public enum ContractRunResult
    {
        None,
        Returned,
        Timeout,
        Downed
    }

    public enum ContractDayCloseResult
    {
        QuotaShort,
        QuotaCleared,
        ContractFailed
    }

    [Serializable]
    public sealed class ContractRunState
    {
        private readonly int contractDays;
        private readonly float warningThresholdSeconds;

        public ContractRunState(
            int startingRequiredQuota = 800,
            int contractDays = 3,
            float warningThresholdSeconds = 60f)
        {
            this.contractDays = Math.Max(contractDays, 1);
            this.warningThresholdSeconds = Math.Max(warningThresholdSeconds, 0f);

            RequiredQuotaValue = Math.Max(startingRequiredQuota, 0);
            CurrentDay = 1;
            DaysRemaining = this.contractDays;
            LastRunResult = ContractRunResult.None;
        }

        public int CurrentDay { get; private set; }
        public int DaysRemaining { get; private set; }
        public int RequiredQuotaValue { get; private set; }
        public int RecoveredQuotaValue { get; private set; }
        public int ShortfallValue { get; private set; }
        public int CompletedContracts { get; private set; }
        public int FailedContracts { get; private set; }
        public float RunSecondsRemaining { get; private set; }
        public bool IsRunTimerActive { get; private set; }
        public bool IsTimedOut { get; private set; }
        public ContractRunResult LastRunResult { get; private set; }

        public bool IsWarning
        {
            get { return IsRunTimerActive && RunSecondsRemaining <= warningThresholdSeconds; }
        }

        public void StartEstateRun(float durationSeconds)
        {
            RunSecondsRemaining = Math.Max(durationSeconds, 0f);
            IsRunTimerActive = RunSecondsRemaining > 0f;
            IsTimedOut = false;
            LastRunResult = ContractRunResult.None;
        }

        public ContractRunResult TickRun(float deltaSeconds)
        {
            if (!IsRunTimerActive)
            {
                return LastRunResult;
            }

            RunSecondsRemaining = Math.Max(0f, RunSecondsRemaining - Math.Max(deltaSeconds, 0f));
            if (RunSecondsRemaining <= 0f)
            {
                EndRun(ContractRunResult.Timeout);
            }

            return LastRunResult;
        }

        public void EndRun(ContractRunResult result)
        {
            if (result == ContractRunResult.None)
            {
                return;
            }

            IsRunTimerActive = false;
            RunSecondsRemaining = Math.Max(RunSecondsRemaining, 0f);
            IsTimedOut = result == ContractRunResult.Timeout;
            LastRunResult = result;
        }

        public ContractDayCloseResult CloseDay(QuotaTracker quota)
        {
            if (quota == null)
            {
                throw new ArgumentNullException(nameof(quota));
            }

            SyncQuota(quota);

            if (quota.IsQuotaMet())
            {
                CompletedContracts += 1;
                quota.StartNextContract(NextRequiredQuota(quota.RequiredValue));
                CurrentDay = 1;
                DaysRemaining = contractDays;
                SyncQuota(quota);
                return ContractDayCloseResult.QuotaCleared;
            }

            if (DaysRemaining > 1)
            {
                DaysRemaining -= 1;
                CurrentDay += 1;
                ShortfallValue = quota.RemainingValue;
                return ContractDayCloseResult.QuotaShort;
            }

            quota.CloseQuotaCheck();
            FailedContracts += 1;
            DaysRemaining = 0;
            ShortfallValue = quota.RemainingValue;
            return ContractDayCloseResult.ContractFailed;
        }

        public void SyncQuota(QuotaTracker quota)
        {
            if (quota == null)
            {
                throw new ArgumentNullException(nameof(quota));
            }

            RequiredQuotaValue = quota.RequiredValue;
            RecoveredQuotaValue = quota.RecoveredValue;
            ShortfallValue = quota.RemainingValue;
        }

        private static int NextRequiredQuota(int currentRequiredValue)
        {
            var increased = (int)Math.Ceiling(currentRequiredValue * 1.25f);
            return Math.Max(currentRequiredValue + 200, increased);
        }
    }
}

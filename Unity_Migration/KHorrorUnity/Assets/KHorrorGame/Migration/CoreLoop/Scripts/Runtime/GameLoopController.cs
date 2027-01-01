using System;
using System.Collections.Generic;
using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class GameLoopController : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private UnityPlayerController player;
        [SerializeField] private PlayerDamageReceiver playerHealth;
        [SerializeField] private Transform bongoHubSpawn;
        [SerializeField] private Transform estateSpawn;
        [SerializeField] private Transform settlementSpawn;

        [Header("World Roots")]
        [SerializeField] private GameObject bongoHubRoot;
        [SerializeField] private GameObject estateRoot;
        [SerializeField] private GameObject settlementRoot;
        [SerializeField] private GameObject travelRoot;

        [Header("Cargo")]
        [SerializeField] private VanCargoHold hubCargoHold;
        [SerializeField] private VanCargoHold estateCargoHold;

        [Header("Run Rules")]
        [SerializeField] private int startingQuotaValue = 800;
        [SerializeField] private int contractDays = 3;
        [SerializeField] private float estateRunSeconds = 480f;
        [SerializeField] private float runWarningThresholdSeconds = 60f;
        [SerializeField] private float deathRecoverySeconds = 2f;
        [SerializeField] private float travelSeconds = BongoRunStateMachine.DefaultTravelSeconds;
        [SerializeField] private float feedbackSeconds = 2f;

        [Header("Audio")]
        [SerializeField] private KoreanHorrorAudioCueBus audioCueBus;

        private Inventory fallbackInventory;
        private float feedbackRemainingSeconds;
        private float runFailureRecoveryRemainingSeconds;

        public event Action<GameLoopController> StateChanged;

        public BongoRunStateMachine State { get; private set; }
        public ThreatSpawnGate ThreatGate { get; private set; }
        public ContractRunState Contract { get; private set; }
        public string FeedbackMessage { get; private set; } = string.Empty;

        public Inventory PlayerInventory => player != null ? player.Inventory : fallbackInventory;
        public QuotaTracker Quota => State.Quota;
        public ResentmentTracker Resentment => State.Resentment;
        public int LoadedCargoValue => ResolveSettlementCargoHold()?.TotalCargoValue ?? 0;
        public int LoadedCargoCount => ResolveSettlementCargoHold()?.CargoCount ?? 0;

        private void Awake()
        {
            if (player == null)
            {
                player = FindObjectOfType<UnityPlayerController>();
            }

            ResolveAudioCueBus();
            ResolvePlayerHealth();

            fallbackInventory = new Inventory(12f, 2);
            ThreatGate = new ThreatSpawnGate();
            State = new BongoRunStateMachine(
                PlayerInventory,
                new QuotaTracker(startingQuotaValue),
                new ResentmentTracker(),
                travelSeconds);
            Contract = new ContractRunState(startingQuotaValue, contractDays, runWarningThresholdSeconds);
            Contract.SyncQuota(State.Quota);
            EnsureCargoHoldReferences();

            State.TravelStarted += OnTravelStarted;
            State.TravelCompleted += OnTravelCompleted;
            State.StateChanged += NotifyStateChanged;

            if (playerHealth != null)
            {
                playerHealth.Downed += OnPlayerDowned;
            }
        }

        private void Start()
        {
            MovePlayerTo(State.CurrentMap);
            RefreshWorldScope();
            NotifyStateChanged();
        }

        private void Update()
        {
            State.TickTravel(Time.deltaTime);
            TickContractRun(Time.deltaTime);
            TickRunFailureRecovery(Time.deltaTime);
            ThreatGate.Tick(Time.deltaTime);
            TickFeedback(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.Downed -= OnPlayerDowned;
            }
        }

        public bool OperateBongoTerminal()
        {
            if (CanSettleLoadedCargo())
            {
                return ExecuteTerminalCommand(VanTerminalCommandType.ReviewCargo);
            }

            if (CanCloseClearedContract())
            {
                return ExecuteTerminalCommand(VanTerminalCommandType.EndDay);
            }

            return ExecuteTerminalCommand(VanTerminalCommandType.DepartOrReturn);
        }

        public IReadOnlyList<VanTerminalCommand> AvailableTerminalCommands()
        {
            var commands = new List<VanTerminalCommand>();
            if (State == null)
            {
                commands.Add(new VanTerminalCommand(
                    VanTerminalCommandType.ReviewCargo,
                    "Review cargo",
                    false,
                    "Terminal offline",
                    0));
                return commands;
            }

            var canUseTerminal = !State.IsTraveling && State.CurrentMap != GameMapId.BongoTravel;
            var canUseVanServices = CanUsePhysicalSettlement();
            var hasCargo = LoadedCargoValue > 0;
            var canEndDay = CanEndContractDay();
            var departLabel = State.CurrentMap == GameMapId.BongoHub ? "Depart again" : "Return to van";

            commands.Add(new VanTerminalCommand(
                VanTerminalCommandType.ReviewCargo,
                "Review cargo",
                canUseVanServices,
                canUseTerminal ? "Not in van" : "Traveling",
                0));
            commands.Add(new VanTerminalCommand(
                VanTerminalCommandType.SellAllCargo,
                "Sell all cargo",
                canUseVanServices && hasCargo,
                hasCargo ? "Not in van" : "No loaded cargo",
                10));
            commands.Add(new VanTerminalCommand(
                VanTerminalCommandType.SellSelectedCargo,
                "Sell selected cargo",
                canUseVanServices && hasCargo,
                hasCargo ? "Not in van" : "No selected cargo",
                15));
            commands.Add(new VanTerminalCommand(
                VanTerminalCommandType.EndDay,
                "End day",
                canEndDay,
                Contract != null && Contract.DaysRemaining <= 0 ? "Contract failed" : "Return to van first",
                20));
            commands.Add(new VanTerminalCommand(
                VanTerminalCommandType.DepartOrReturn,
                departLabel,
                canUseTerminal,
                "Traveling",
                30));

            return commands;
        }

        public bool ExecuteTerminalCommand(VanTerminalCommandType commandType)
        {
            bool result;
            switch (commandType)
            {
                case VanTerminalCommandType.ReviewCargo:
                    result = ReviewLoadedCargo();
                    break;
                case VanTerminalCommandType.SellAllCargo:
                    result = SettleLoadedCargo();
                    break;
                case VanTerminalCommandType.SellSelectedCargo:
                    result = SellCargoAt(0);
                    break;
                case VanTerminalCommandType.EndDay:
                    result = EndContractDay();
                    break;
                case VanTerminalCommandType.DepartOrReturn:
                    result = State != null && State.OperateBongoTerminal();
                    break;
                default:
                    ShowFeedback("Command unavailable");
                    result = false;
                    break;
            }

            RequestAudioCue(result ? KoreanHorrorAudioCueBus.TerminalAccepted : KoreanHorrorAudioCueBus.TerminalDenied);
            return result;
        }

        public void TickContractRunForTest(float deltaSeconds)
        {
            TickContractRun(deltaSeconds);
        }

        public void TickRunFailureRecoveryForTest(float deltaSeconds)
        {
            TickRunFailureRecovery(deltaSeconds);
        }

        public bool ExtractPlayerInventory()
        {
            var extracted = State.ExtractPlayerInventory();
            if (extracted && player != null)
            {
                player.RefreshHeldItemViews();
            }
            else if (!extracted)
            {
                ShowFeedback("Use the van cargo zone with [G]");
            }

            return extracted;
        }

        public bool SettleStoredCargo()
        {
            if (CanUsePhysicalSettlement())
            {
                return SettleLoadedCargo();
            }

            return false;
        }

        public bool ReturnToBongoHub()
        {
            return State.ReturnToBongoHub();
        }

        public void ShowFeedback(string message)
        {
            FeedbackMessage = message ?? string.Empty;
            feedbackRemainingSeconds = string.IsNullOrEmpty(FeedbackMessage) ? 0f : Mathf.Max(feedbackSeconds, 0.01f);
            NotifyStateChanged();
        }

        public void RegisterArtifactPicked(ArtifactDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            var previousStage = State.Resentment.Stage();
            ThreatGate.NotifyArtifactPicked(definition);
            State.Resentment.AddResentment(ResentmentGainFor(definition), definition.DisplayName);
            if (State.Resentment.Stage() > previousStage)
            {
                RequestAudioCue(KoreanHorrorAudioCueBus.ResentmentStageUp);
            }

            NotifyStateChanged();
        }

        public void RegisterPaperDoorSealed(string doorName, float remainingSeconds)
        {
            var label = string.IsNullOrWhiteSpace(doorName) ? "paper door" : doorName;
            ShowFeedback(string.Format(
                "{0} sealed // ghost blocked {1}s",
                label,
                Mathf.CeilToInt(Mathf.Max(remainingSeconds, 0f))));
            RequestAudioCue(KoreanHorrorAudioCueBus.PaperDoorSealed);
        }

        public void RegisterPaperDoorTorn(string doorName)
        {
            var label = string.IsNullOrWhiteSpace(doorName) ? "paper door" : doorName;
            if (State != null && State.Resentment != null)
            {
                var previousStage = State.Resentment.Stage();
                State.Resentment.AddResentment(1, label + " torn");
                if (State.Resentment.Stage() > previousStage)
                {
                    RequestAudioCue(KoreanHorrorAudioCueBus.ResentmentStageUp);
                }
            }

            ShowFeedback(label + " torn // sightline open");
            RequestAudioCue(KoreanHorrorAudioCueBus.PaperDoorTorn);
            RequestAudioCue(KoreanHorrorAudioCueBus.ThreatWarningCue);
        }

        public string TerminalScreenText()
        {
            if (State == null)
            {
                return "[E]\nUse Terminal";
            }

            if (CanSettleLoadedCargo())
            {
                return "[E]\nReview Cargo";
            }

            if (CanCloseClearedContract())
            {
                return "[E]\nClose Day";
            }

            return State.TerminalScreenText();
        }

        public string TerminalActionText()
        {
            if (State == null)
            {
                return "Use terminal";
            }

            if (CanSettleLoadedCargo())
            {
                return "Review loaded cargo";
            }

            if (CanCloseClearedContract())
            {
                return "Close contract day";
            }

            return State.TerminalActionText();
        }

        public string MonitorBodyText()
        {
            if (State == null)
            {
                return string.Empty;
            }

            return string.Format("Action: {0}\n", TerminalActionText()) +
                   string.Format("Day: {0}\n", Contract.CurrentDay) +
                   string.Format("Days left: {0}\n", Contract.DaysRemaining) +
                   string.Format("Run timer: {0}\n", ContractRunTimerText()) +
                   string.Format("Quota: {0} / {1}\n", Quota.RecoveredValue, Quota.RequiredValue) +
                   string.Format("Quota short: {0}\n", Quota.RemainingValue) +
                   string.Format("Debt: {0}\n", Quota.Debt) +
                   string.Format("Failures: {0}\n", Quota.FailedQuotaChecks) +
                   string.Format("Loaded cargo: {0}\n", LoadedCargoValue) +
                   string.Format("Cargo count: {0}\n", LoadedCargoCount) +
                   CargoManifestSummaryText() +
                   TerminalCommandSummaryText() +
                   State.CurrentMapLabel();
        }

        public string CargoManifestText()
        {
            var cargoHold = ResolveSettlementCargoHold();
            return cargoHold != null ? cargoHold.CargoManifestText() : "No loaded cargo";
        }

        public string ContractRunTimerText()
        {
            if (Contract == null)
            {
                return "SAFE";
            }

            if (Contract.IsTimedOut)
            {
                return "00:00 TIMEOUT";
            }

            if (!Contract.IsRunTimerActive)
            {
                return "SAFE";
            }

            var label = FormatRunSeconds(Contract.RunSecondsRemaining);
            return Contract.IsWarning ? label + " WARNING" : label;
        }

        private int ResentmentGainFor(ArtifactDefinition definition)
        {
            var gain = definition.ResentmentGain;
            if (!definition.HasTag("shrine_item"))
            {
                return gain;
            }

            var maxStageValue = ResentmentTracker.MinimumValueForStage(ThreatStageProfile.MaxStage);
            return Math.Max(gain, maxStageValue - State.Resentment.CurrentValue);
        }

        private void OnTravelStarted(object sender, BongoTravelEventArgs args)
        {
            if (player != null)
            {
                player.SetMovementEnabled(false);
            }

            RefreshWorldScope();
        }

        private void OnTravelCompleted(object sender, BongoTravelEventArgs args)
        {
            if (args.Destination == GameMapId.BongoHub)
            {
                TransferEstateCargoToHub();
                if (Contract.LastRunResult != ContractRunResult.Downed)
                {
                    Contract.EndRun(ContractRunResult.Returned);
                }
            }

            if (args.Destination == GameMapId.JonggaEstate)
            {
                Contract.StartEstateRun(estateRunSeconds);
            }

            MovePlayerTo(args.Destination);

            if (player != null)
            {
                player.SetMovementEnabled(true);
            }

            RefreshWorldScope();
        }

        private bool CanSettleLoadedCargo()
        {
            EnsureCargoHoldReferences();
            return CanUsePhysicalSettlement() && LoadedCargoValue > 0;
        }

        private bool CanUsePhysicalSettlement()
        {
            return State != null
                   && !State.IsTraveling
                   && (State.CurrentMap == GameMapId.BongoHub
                       || State.CurrentMap == GameMapId.SettlementOffice);
        }

        private bool SettleLoadedCargo()
        {
            var cargoHold = ResolveSettlementCargoHold();
            if (cargoHold == null)
            {
                ShowFeedback("No loaded cargo");
                return false;
            }

            var settledValue = cargoHold.ConsumeSettledCargo();
            if (settledValue <= 0)
            {
                ShowFeedback("No loaded cargo");
                return false;
            }

            Quota.AddRecoveredValue(settledValue);
            Contract.SyncQuota(Quota);
            ShowSettlementFeedback(settledValue);
            NotifyStateChanged();
            return true;
        }

        public bool SellCargoAt(int cargoIndex)
        {
            if (!CanUsePhysicalSettlement())
            {
                ShowFeedback("Return to van to sell cargo");
                return false;
            }

            var cargoHold = ResolveSettlementCargoHold();
            if (cargoHold == null || !cargoHold.TryConsumeCargoAt(cargoIndex, out var soldValue, out var cargoName))
            {
                ShowFeedback("No selected cargo");
                return false;
            }

            Quota.AddRecoveredValue(soldValue);
            Contract.SyncQuota(Quota);
            ShowFeedback(string.Format(
                "Sold {0} +{1} // Kept cargo: {2} // Quota short: {3}",
                cargoName,
                soldValue,
                LoadedCargoValue,
                Quota.RemainingValue));
            NotifyStateChanged();
            return true;
        }

        private bool ReviewLoadedCargo()
        {
            if (!CanUsePhysicalSettlement())
            {
                ShowFeedback("Return to van to review cargo");
                return false;
            }

            ShowFeedback(string.Format(
                "Review cargo // Loaded: {0} // Items: {1} // Quota short: {2}",
                LoadedCargoValue,
                LoadedCargoCount,
                Quota.RemainingValue));
            return true;
        }

        private bool CanCloseClearedContract()
        {
            return State != null
                   && Contract != null
                   && !State.IsTraveling
                   && State.CurrentMap == GameMapId.BongoHub
                   && LoadedCargoValue <= 0
                   && Quota.IsQuotaMet();
        }

        private bool CanEndContractDay()
        {
            return State != null
                   && Contract != null
                   && !State.IsTraveling
                   && State.CurrentMap == GameMapId.BongoHub
                   && Contract.DaysRemaining > 0;
        }

        private bool CloseClearedContractDay()
        {
            return EndContractDay();
        }

        private bool EndContractDay()
        {
            if (!CanEndContractDay())
            {
                ShowFeedback("Return to van to end day");
                return false;
            }

            var result = Contract.CloseDay(Quota);
            ShowContractDayCloseFeedback(result);
            NotifyStateChanged();
            return true;
        }

        private void ShowContractDayCloseFeedback(ContractDayCloseResult result)
        {
            if (result == ContractDayCloseResult.QuotaCleared)
            {
                ShowFeedback(string.Format(
                    "Quota cleared // Next quota: {0} // Days left: {1} // Debt: {2}",
                    Quota.RequiredValue,
                    Contract.DaysRemaining,
                    Quota.Debt));
                return;
            }

            if (result == ContractDayCloseResult.ContractFailed)
            {
                ShowFeedback(string.Format(
                    "Contract failed // Quota short: {0} // Debt: {1} // Failures: {2}",
                    Contract.ShortfallValue,
                    Quota.Debt,
                    Quota.FailedQuotaChecks));
                return;
            }

            ShowFeedback(string.Format(
                "Quota short: {0} // Days left: {1} // Debt: {2}",
                Contract.ShortfallValue,
                Contract.DaysRemaining,
                Quota.Debt));
        }

        private void TransferEstateCargoToHub()
        {
            EnsureCargoHoldReferences();
            if (hubCargoHold == null || estateCargoHold == null || hubCargoHold == estateCargoHold)
            {
                return;
            }

            estateCargoHold.TransferCargoTo(hubCargoHold);
        }

        private VanCargoHold ResolveSettlementCargoHold()
        {
            EnsureCargoHoldReferences();
            if (State != null && State.CurrentMap == GameMapId.BongoHub && hubCargoHold != null)
            {
                return hubCargoHold;
            }

            if (hubCargoHold != null && hubCargoHold.CargoCount > 0)
            {
                return hubCargoHold;
            }

            if (estateCargoHold != null && estateCargoHold.CargoCount > 0)
            {
                return estateCargoHold;
            }

            return hubCargoHold != null ? hubCargoHold : estateCargoHold;
        }

        private void EnsureCargoHoldReferences()
        {
            if (hubCargoHold == null)
            {
                hubCargoHold = FindCargoHoldInRoot(bongoHubRoot, "BongoHubCargoHold");
            }

            if (hubCargoHold == null && bongoHubRoot != null)
            {
                hubCargoHold = CreateRuntimeHubCargoHold();
            }

            if (estateCargoHold == null)
            {
                estateCargoHold = FindCargoHoldInRoot(estateRoot, "EstateReturnBongo");
            }
        }

        private void ResolveAudioCueBus()
        {
            if (audioCueBus == null)
            {
                audioCueBus = FindObjectOfType<KoreanHorrorAudioCueBus>();
            }
        }

        private void ResolvePlayerHealth()
        {
            if (playerHealth == null && player != null)
            {
                playerHealth = player.GetComponent<PlayerDamageReceiver>();
            }

            if (playerHealth == null)
            {
                playerHealth = FindObjectOfType<PlayerDamageReceiver>();
            }
        }

        private void RequestAudioCue(string cueKey)
        {
            ResolveAudioCueBus();
            if (audioCueBus != null)
            {
                audioCueBus.RequestCue(cueKey);
            }
        }

        private VanCargoHold CreateRuntimeHubCargoHold()
        {
            var root = new GameObject("BongoHubCargoHold");
            root.transform.SetParent(bongoHubRoot.transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            return root.AddComponent<VanCargoHold>();
        }

        private static VanCargoHold FindCargoHoldInRoot(GameObject root, string preferredObjectName)
        {
            if (root == null)
            {
                return null;
            }

            foreach (var hold in root.GetComponentsInChildren<VanCargoHold>(true))
            {
                if (hold != null && hold.name == preferredObjectName)
                {
                    return hold;
                }
            }

            var holds = root.GetComponentsInChildren<VanCargoHold>(true);
            return holds.Length > 0 ? holds[0] : null;
        }

        private void ShowSettlementFeedback(int value)
        {
            if (Quota.IsQuotaMet())
            {
                ShowFeedback(string.Format("Settled +{0} // Quota cleared", value));
                return;
            }

            ShowFeedback(string.Format("Settled +{0} // Quota short: {1}", value, Quota.RemainingValue));
        }

        private string TerminalCommandSummaryText()
        {
            var commands = AvailableTerminalCommands();
            var summary = "Commands:\n";
            foreach (var command in commands)
            {
                summary += command.DisplayText() + "\n";
            }

            return summary;
        }

        private string CargoManifestSummaryText()
        {
            if (LoadedCargoCount <= 0)
            {
                return "Cargo manifest:\nNo loaded cargo\n";
            }

            return "Cargo manifest:\n" + CargoManifestText() + "\n";
        }

        private void TickContractRun(float deltaSeconds)
        {
            if (Contract == null)
            {
                return;
            }

            var wasWarning = Contract.IsWarning;
            var previousResult = Contract.LastRunResult;
            var result = Contract.TickRun(deltaSeconds);
            if (result == ContractRunResult.Timeout && previousResult != ContractRunResult.Timeout)
            {
                ShowFeedback("Run time expired // Threat escalating");
                return;
            }

            if (Contract.IsWarning != wasWarning)
            {
                NotifyStateChanged();
            }
        }

        private static string FormatRunSeconds(float seconds)
        {
            var totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return string.Format("{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
        }

        private void OnPlayerDowned(PlayerDamageReceiver receiver, EnemyKind damageSource)
        {
            if (State == null || Contract == null)
            {
                return;
            }

            if (State.CurrentMap == GameMapId.BongoHub)
            {
                if (receiver != null)
                {
                    receiver.ResetHealth(receiver.MaxHealth);
                }

                ShowFeedback("Safe zone // threat damage ignored");
                return;
            }

            var droppedItems = player != null ? player.DropHeldArtifactsForRunLoss() : 0;
            if (player != null)
            {
                player.SetRunInputLocked(true);
            }

            Contract.EndRun(ContractRunResult.Downed);
            ShowFeedback(string.Format("Run failed // Dropped {0} item(s)", droppedItems));

            if (State.CurrentMap == GameMapId.JonggaEstate)
            {
                State.ReturnToBongoHub();
                State.CompleteBongoTravel();
            }

            runFailureRecoveryRemainingSeconds = Mathf.Max(deathRecoverySeconds, 0.01f);
            RequestAudioCue(KoreanHorrorAudioCueBus.TerminalDenied);
            NotifyStateChanged();
        }

        private void TickRunFailureRecovery(float deltaSeconds)
        {
            if (runFailureRecoveryRemainingSeconds <= 0f)
            {
                return;
            }

            runFailureRecoveryRemainingSeconds -= Mathf.Max(deltaSeconds, 0f);
            if (runFailureRecoveryRemainingSeconds > 0f)
            {
                return;
            }

            if (playerHealth != null)
            {
                playerHealth.ResetHealth(playerHealth.MaxHealth);
            }

            if (player != null)
            {
                player.SetRunInputLocked(false);
            }

            ShowFeedback(string.Format("Recovered in van // Cargo preserved: {0}", LoadedCargoValue));
            NotifyStateChanged();
        }

        private void MovePlayerTo(GameMapId mapId)
        {
            if (player == null)
            {
                return;
            }

            Transform target = null;
            switch (mapId)
            {
                case GameMapId.JonggaEstate:
                    target = estateSpawn;
                    break;
                case GameMapId.SettlementOffice:
                    target = settlementSpawn;
                    break;
                default:
                    target = bongoHubSpawn;
                    break;
            }

            if (target != null)
            {
                player.Teleport(target.position, target.rotation);
            }
        }

        private void RefreshWorldScope()
        {
            var current = State.CurrentMap;
            SetActive(bongoHubRoot, current == GameMapId.BongoHub || current == GameMapId.BongoTravel);
            SetActive(estateRoot, current == GameMapId.JonggaEstate);
            SetActive(settlementRoot, current == GameMapId.SettlementOffice);
            SetActive(travelRoot, current == GameMapId.BongoTravel);
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke(this);
        }

        private void TickFeedback(float deltaSeconds)
        {
            if (string.IsNullOrEmpty(FeedbackMessage) || feedbackRemainingSeconds <= 0f)
            {
                return;
            }

            feedbackRemainingSeconds -= Mathf.Max(deltaSeconds, 0f);
            if (feedbackRemainingSeconds > 0f)
            {
                return;
            }

            FeedbackMessage = string.Empty;
            NotifyStateChanged();
        }
    }
}

using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class VanTerminalControllerTests
    {
        [Test]
        public void TerminalPanelShowsLoadedCargoQuotaAndRemainingValue()
        {
            var fixture = new TerminalFixture();

            try
            {
                Assert.IsTrue(fixture.CargoHold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                StringAssert.Contains("CARGO VALUE: 230", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("CARGO COUNT: 1", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("QUOTA: 0 / 800", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("REMAINING: 570", fixture.Terminal.VisibleBodyText);
                Assert.AreEqual("K-BONGO CARGO TERMINAL", fixture.Terminal.TitleText);
                Assert.AreEqual(VanTerminalVisualState.ReadyToSettle, fixture.Terminal.VisualState);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalPanelShowsPostReturnCommandMenuAndCargoReviewAction()
        {
            var fixture = new TerminalFixture();

            try
            {
                Assert.IsTrue(fixture.CargoHold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                StringAssert.Contains("ACTION: Review loaded cargo", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("COMMANDS:", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("Review cargo", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("Sell all cargo", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("Depart again", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("[ ] End day", fixture.Terminal.VisibleBodyText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalPanelShowsDebtFailuresAndEndDayPressure()
        {
            var fixture = new TerminalFixture();

            try
            {
                fixture.GameLoop.Quota.AddRecoveredValue(760);
                fixture.GameLoop.Contract.SyncQuota(fixture.GameLoop.Quota);

                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                StringAssert.Contains("DEBT: 0", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("FAILURES: 0", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("[ ] End day", fixture.Terminal.VisibleBodyText);

                Assert.IsTrue(fixture.GameLoop.ExecuteTerminalCommand(VanTerminalCommandType.EndDay));
                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                StringAssert.Contains("DAY: 2", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("DAYS LEFT: 2", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("QUOTA SHORT: 40", fixture.Terminal.VisibleBodyText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalPanelShowsCargoManifestEntriesForSelectiveSale()
        {
            var fixture = new TerminalFixture();

            try
            {
                Assert.IsTrue(fixture.CargoHold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));
                Assert.IsTrue(fixture.CargoHold.TryStore(new ArtifactDefinition("Brass Bowl", 400, 2f, 0, null, 2), out _));

                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(30f);

                StringAssert.Contains("CARGO MANIFEST:", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("1. Ledger", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("Value 230", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("2. Brass Bowl", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("Sell selected cargo", fixture.Terminal.VisibleBodyText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalPanelShowsContractDeadlineRunTimerAndShortfall()
        {
            var fixture = new TerminalFixture();

            try
            {
                Assert.IsTrue(fixture.CargoHold.TryStore(new ArtifactDefinition("Shrine tablet", 760, 6f, 5), out _));
                Assert.IsTrue(fixture.GameLoop.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo));
                Assert.IsTrue(fixture.GameLoop.OperateBongoTerminal());
                fixture.GameLoop.State.CompleteBongoTravel();
                fixture.GameLoop.TickContractRunForTest(80f);

                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                StringAssert.Contains("DAY: 1", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("DAYS LEFT: 3", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("RUN TIMER: 00:40 WARNING", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("QUOTA SHORT: 40", fixture.Terminal.VisibleBodyText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalPanelShowsDepartTravelAndReturnActionStates()
        {
            var fixture = new TerminalFixture();

            try
            {
                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                Assert.AreEqual(VanTerminalVisualState.ReadyToDepart, fixture.Terminal.VisualState);
                StringAssert.Contains("ACTION: Drive to Jongga estate", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("DEPART", fixture.Terminal.FooterText);

                Assert.IsTrue(fixture.GameLoop.OperateBongoTerminal());
                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                Assert.AreEqual(VanTerminalVisualState.Traveling, fixture.Terminal.VisualState);
                StringAssert.Contains("ACTION: Traveling", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("DRIVE SEQUENCE ACTIVE", fixture.Terminal.FooterText);

                fixture.GameLoop.State.CompleteBongoTravel();
                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(20f);

                Assert.AreEqual(VanTerminalVisualState.ReadyToReturn, fixture.Terminal.VisualState);
                StringAssert.Contains("ACTION: Return to the van", fixture.Terminal.VisibleBodyText);
                StringAssert.Contains("RETURN", fixture.Terminal.FooterText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalPanelTypesBodyTextOverTime()
        {
            var fixture = new TerminalFixture();

            try
            {
                SetPrivateField(fixture.Terminal, "charactersPerSecond", 4f);
                Assert.IsTrue(fixture.CargoHold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                fixture.Terminal.ManualRefresh(true);
                fixture.Terminal.ManualTick(0.25f);
                var partialText = fixture.Terminal.VisibleBodyText;

                fixture.Terminal.ManualTick(120f);

                Assert.Less(partialText.Length, fixture.Terminal.TargetBodyText.Length);
                Assert.AreEqual(fixture.Terminal.TargetBodyText, fixture.Terminal.VisibleBodyText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void SettlementFeedbackSetsSuccessVisualState()
        {
            var fixture = new TerminalFixture();

            try
            {
                fixture.GameLoop.ShowFeedback("Settled +230");

                fixture.Terminal.ManualRefresh(false);

                Assert.AreEqual(VanTerminalVisualState.Success, fixture.Terminal.VisualState);
                StringAssert.Contains("SETTLED", fixture.Terminal.FooterText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void FailureFeedbackSetsFailureVisualState()
        {
            var fixture = new TerminalFixture();

            try
            {
                fixture.GameLoop.ShowFeedback("Cannot settle missing cargo");

                fixture.Terminal.ManualRefresh(false);

                Assert.AreEqual(VanTerminalVisualState.Failure, fixture.Terminal.VisualState);
                StringAssert.Contains("ACTION DENIED", fixture.Terminal.FooterText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void RuntimePanelRefreshesWhenGameLoopStateChanges()
        {
            var fixture = new TerminalFixture();

            try
            {
                var terminal = VanTerminalController.EnsureRuntimePanel(fixture.GameLoop);

                fixture.GameLoop.ShowFeedback("Settled +230");

                Assert.AreEqual(VanTerminalVisualState.Success, terminal.VisualState);
                StringAssert.Contains("SETTLED", terminal.FooterText);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalInteractableUsesCenterPromptFriendlyKoreanLabel()
        {
            var fixture = new TerminalFixture();

            try
            {
                var terminalObject = new GameObject("BongoTerminalFixture");
                terminalObject.transform.SetParent(fixture.Root.transform, false);
                var terminal = terminalObject.AddComponent<BongoTerminal>();
                SetPrivateField(terminal, "gameLoop", fixture.GameLoop);

                Assert.AreEqual("[E] 단말기 조작 - 종가로 이동", terminal.InteractionLabel);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TerminalInteractableShowsUnavailableLabelDuringTravel()
        {
            var fixture = new TerminalFixture();

            try
            {
                var terminalObject = new GameObject("BongoTerminalFixture");
                terminalObject.transform.SetParent(fixture.Root.transform, false);
                var terminal = terminalObject.AddComponent<BongoTerminal>();
                SetPrivateField(terminal, "gameLoop", fixture.GameLoop);

                Assert.IsTrue(fixture.GameLoop.OperateBongoTerminal());

                Assert.IsFalse(terminal.CanInteract(fixture.Player));
                Assert.AreEqual("[E] 단말기 조작 - 이동 중 사용 불가", terminal.InteractionLabel);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        private sealed class TerminalFixture
        {
            public GameObject Root { get; }
            public UnityPlayerController Player { get; }
            public GameLoopController GameLoop { get; }
            public VanCargoHold CargoHold { get; }
            public VanTerminalController Terminal { get; }

            public TerminalFixture()
            {
                Root = new GameObject("TerminalFixture");

                var playerObject = new GameObject("TerminalPlayer");
                playerObject.transform.SetParent(Root.transform, false);
                playerObject.AddComponent<CharacterController>();
                Player = playerObject.AddComponent<UnityPlayerController>();

                var hubRoot = new GameObject("BongoHub");
                hubRoot.transform.SetParent(Root.transform, false);
                var cargoHoldObject = new GameObject("BongoHubCargoHold");
                cargoHoldObject.transform.SetParent(hubRoot.transform, false);
                CargoHold = cargoHoldObject.AddComponent<VanCargoHold>();
                var slot = new GameObject("CargoSlot").transform;
                slot.SetParent(cargoHoldObject.transform, false);
                CargoHold.RegisterSlot(slot);

                var gameLoopObject = new GameObject("GameLoop");
                gameLoopObject.transform.SetParent(Root.transform, false);
                GameLoop = gameLoopObject.AddComponent<GameLoopController>();
                SetPrivateField(GameLoop, "player", Player);
                SetPrivateField(GameLoop, "bongoHubRoot", hubRoot);
                SetPrivateField(GameLoop, "hubCargoHold", CargoHold);
                SetPrivateField(GameLoop, "estateRunSeconds", 120f);
                SetPrivateField(GameLoop, "runWarningThresholdSeconds", 45f);
                InvokePrivate(GameLoop, "Awake");

                var terminalObject = new GameObject("VanTerminalController");
                terminalObject.transform.SetParent(Root.transform, false);
                Terminal = terminalObject.AddComponent<VanTerminalController>();
                SetPrivateField(Terminal, "gameLoop", GameLoop);
                InvokePrivate(Terminal, "Awake");
            }

            public void Destroy()
            {
                Object.DestroyImmediate(Root);
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private static void InvokePrivate(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(target, null);
        }
    }
}

using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class GameLoopControllerTests
    {
        [Test]
        public void ShrineArtifactPickupForcesMaximumThreatStageAndStartsGrace()
        {
            var fixture = new GameObject("GameLoopControllerFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);

                var shrineItem = new ArtifactDefinition(
                    "Shrine bell",
                    420,
                    0.7f,
                    1,
                    new[] { "shrine_item" },
                    1);

                controller.RegisterArtifactPicked(shrineItem);

                Assert.AreEqual(ThreatStageProfile.MaxStage, controller.Resentment.Stage());
                Assert.IsFalse(controller.ThreatGate.CanSpawnThreats);
                Assert.AreEqual(ThreatSpawnGate.ShrineThreatGraceSeconds, controller.ThreatGate.RemainingGraceSeconds);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void ShrineArtifactGraceWindowIsShortEnoughForVisibleRetaliation()
        {
            Assert.LessOrEqual(
                ThreatSpawnGate.ShrineThreatGraceSeconds,
                2.5f,
                "Stealing a shrine item should make a stage-five threat visible almost immediately.");
        }

        [Test]
        public void BongoHubTerminalReviewsLoadedCargoInsteadOfAutoSelling()
        {
            var fixture = new GameObject("GameLoopControllerFixture");
            var holdObject = new GameObject("HubCargoHoldFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Brass Bowl", 400, 2f, 0, null, 2), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                Assert.IsTrue(controller.OperateBongoTerminal());

                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.AreEqual(0, controller.Quota.RecoveredValue);
                Assert.AreEqual(1, hold.CargoCount);
                StringAssert.Contains("Review cargo", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
                Object.DestroyImmediate(holdObject);
            }
        }

        [Test]
        public void ExplicitSellAllCargoCommandSettlesLoadedVanCargo()
        {
            var fixture = new GameObject("GameLoopControllerFixture");
            var holdObject = new GameObject("HubCargoHoldFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Brass Bowl", 400, 2f, 2), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                Assert.IsTrue(controller.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo));

                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.AreEqual(400, controller.Quota.RecoveredValue);
                Assert.AreEqual(0, hold.CargoCount);
                StringAssert.Contains("+400", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
                Object.DestroyImmediate(holdObject);
            }
        }

        [Test]
        public void HubTerminalCommandsExposeReviewSellAndDepartWithoutAutoPriority()
        {
            var fixture = new GameObject("GameLoopControllerFixture");
            var holdObject = new GameObject("HubCargoHoldFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                var commands = controller.AvailableTerminalCommands();

                AssertCommand(commands, VanTerminalCommandType.ReviewCargo, true, "Review cargo");
                AssertCommand(commands, VanTerminalCommandType.SellAllCargo, true, "Sell all cargo");
                AssertCommand(commands, VanTerminalCommandType.DepartOrReturn, true, "Depart again");
                AssertCommand(commands, VanTerminalCommandType.EndDay, true, "End day");
                Assert.AreEqual("[E]\nReview Cargo", controller.TerminalScreenText());
                Assert.AreEqual("Review loaded cargo", controller.TerminalActionText());
            }
            finally
            {
                Object.DestroyImmediate(fixture);
                Object.DestroyImmediate(holdObject);
            }
        }

        [Test]
        public void UnderQuotaEndDayCommandAdvancesContractDayWithoutAutoSellingCargo()
        {
            var fixture = new GameObject("UnderQuotaEndDayFixture");
            var holdObject = new GameObject("UnderQuotaCargoHold");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Kept ledger", 230, 1.5f, 1), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);
                controller.Quota.AddRecoveredValue(760);
                controller.Contract.SyncQuota(controller.Quota);

                Assert.IsTrue(controller.ExecuteTerminalCommand(VanTerminalCommandType.EndDay));

                Assert.AreEqual(2, controller.Contract.CurrentDay);
                Assert.AreEqual(2, controller.Contract.DaysRemaining);
                Assert.AreEqual(40, controller.Contract.ShortfallValue);
                Assert.AreEqual(0, controller.Quota.Debt);
                Assert.AreEqual(1, hold.CargoCount, "Ending a short day should not silently sell kept cargo.");
                StringAssert.Contains("Quota short: 40", controller.FeedbackMessage);
                StringAssert.Contains("Days left: 2", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(holdObject);
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void FinalUnderQuotaEndDayCommandRecordsDebtAndFailure()
        {
            var fixture = new GameObject("FinalUnderQuotaEndDayFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                SetPrivateField(controller, "contractDays", 1);
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                controller.Quota.AddRecoveredValue(760);
                controller.Contract.SyncQuota(controller.Quota);

                Assert.IsTrue(controller.ExecuteTerminalCommand(VanTerminalCommandType.EndDay));

                Assert.AreEqual(0, controller.Contract.DaysRemaining);
                Assert.AreEqual(1, controller.Contract.FailedContracts);
                Assert.AreEqual(1, controller.Quota.FailedQuotaChecks);
                Assert.AreEqual(40, controller.Quota.Debt);
                Assert.AreEqual(40, controller.Contract.ShortfallValue);
                StringAssert.Contains("Contract failed", controller.FeedbackMessage);
                StringAssert.Contains("Debt: 40", controller.FeedbackMessage);
                StringAssert.Contains("Failures: 1", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void SellCargoAtSettlesSelectedCargoAndKeepsRemainingCargoPhysical()
        {
            var fixture = new GameObject("SelectiveSaleFixture");
            var holdObject = new GameObject("SelectiveSaleCargoHold");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Brass Bowl", 400, 2f, 2), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                Assert.IsTrue(controller.SellCargoAt(0));

                Assert.AreEqual(230, controller.Quota.RecoveredValue);
                Assert.AreEqual(1, hold.CargoCount);
                Assert.AreEqual(400, hold.TotalCargoValue);
                Assert.AreEqual("Brass Bowl", hold.CargoItems[0].Definition.DisplayName);
                StringAssert.Contains("Sold Ledger +230", controller.FeedbackMessage);
                StringAssert.Contains("Kept cargo: 400", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(holdObject);
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void SellCargoAtInvalidIndexDoesNotChangeQuotaOrCargoHold()
        {
            var fixture = new GameObject("InvalidSelectiveSaleFixture");
            var holdObject = new GameObject("InvalidSelectiveSaleCargoHold");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                Assert.IsFalse(controller.SellCargoAt(9));

                Assert.AreEqual(0, controller.Quota.RecoveredValue);
                Assert.AreEqual(1, hold.CargoCount);
                Assert.AreEqual(230, hold.TotalCargoValue);
                StringAssert.Contains("No selected cargo", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(holdObject);
                Object.DestroyImmediate(fixture);
            }
        }


        [Test]
        public void BongoMonitorTextIncludesPhysicalCargoValueAndQuota()
        {
            var fixture = new GameObject("GameLoopControllerFixture");
            var holdObject = new GameObject("HubCargoHoldFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                Assert.AreEqual("[E]\nReview Cargo", controller.TerminalScreenText());
                Assert.AreEqual("Review loaded cargo", controller.TerminalActionText());
                StringAssert.Contains("Loaded cargo: 230", controller.MonitorBodyText());
                StringAssert.Contains("Cargo count: 1", controller.MonitorBodyText());
                StringAssert.Contains("Quota: 0 / 800", controller.MonitorBodyText());
            }
            finally
            {
                Object.DestroyImmediate(fixture);
                Object.DestroyImmediate(holdObject);
            }
        }

        [Test]
        public void EstateArrivalStartsContractRunTimerAndHubReturnStopsIt()
        {
            var fixture = new GameObject("GameLoopControllerFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                SetPrivateField(controller, "estateRunSeconds", 120f);
                SetPrivateField(controller, "runWarningThresholdSeconds", 45f);
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);

                Assert.IsTrue(controller.OperateBongoTerminal());
                controller.State.CompleteBongoTravel();

                Assert.AreEqual(GameMapId.JonggaEstate, controller.State.CurrentMap);
                Assert.IsTrue(controller.Contract.IsRunTimerActive);
                Assert.AreEqual(120f, controller.Contract.RunSecondsRemaining);

                controller.TickContractRunForTest(80f);

                Assert.IsTrue(controller.Contract.IsWarning);
                Assert.AreEqual(40f, controller.Contract.RunSecondsRemaining);

                Assert.IsTrue(controller.ReturnToBongoHub());
                controller.State.CompleteBongoTravel();

                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.IsFalse(controller.Contract.IsRunTimerActive);
                Assert.AreEqual(ContractRunResult.Returned, controller.Contract.LastRunResult);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void SettlementSynchronizesContractQuotaAndShortfallFeedback()
        {
            var fixture = new GameObject("GameLoopControllerFixture");
            var holdObject = new GameObject("HubCargoHoldFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Shrine tablet", 760, 6f, 5), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);

                Assert.IsTrue(controller.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo));

                Assert.AreEqual(760, controller.Quota.RecoveredValue);
                Assert.AreEqual(760, controller.Contract.RecoveredQuotaValue);
                Assert.AreEqual(40, controller.Contract.ShortfallValue);
                StringAssert.Contains("Quota short: 40", controller.FeedbackMessage);

                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Brass bell", 50, 1f, 1), out _));
                Assert.IsTrue(controller.ExecuteTerminalCommand(VanTerminalCommandType.SellAllCargo));

                Assert.AreEqual(810, controller.Quota.RecoveredValue);
                Assert.AreEqual(0, controller.Contract.ShortfallValue);
                StringAssert.Contains("Quota cleared", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(holdObject);
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void ClearedQuotaTerminalActionClosesContractBeforeDeparting()
        {
            var fixture = new GameObject("GameLoopControllerFixture");

            try
            {
                var controller = fixture.AddComponent<GameLoopController>();
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);

                controller.Quota.AddRecoveredValue(830);
                controller.Contract.SyncQuota(controller.Quota);

                Assert.AreEqual("Close contract day", controller.TerminalActionText());
                Assert.IsTrue(controller.OperateBongoTerminal());

                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.AreEqual(0, controller.Quota.RecoveredValue);
                Assert.Greater(controller.Quota.RequiredValue, 800);
                Assert.AreEqual(1, controller.Contract.CompletedContracts);
                StringAssert.Contains("Next quota", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void DownedEstateRunDropsHeldItemReturnsHubAndPreservesLoadedCargo()
        {
            var fixture = new GameObject("RunFailureFixture");
            var playerObject = new GameObject("RunFailurePlayer");
            var holdObject = new GameObject("HubCargoHoldFixture");

            try
            {
                playerObject.AddComponent<CharacterController>();
                var player = playerObject.AddComponent<UnityPlayerController>();
                var health = playerObject.AddComponent<PlayerDamageReceiver>();
                typeof(UnityPlayerController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(player, null);
                typeof(PlayerDamageReceiver)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(health, null);

                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                SetPrivateField(controller, "player", player);
                SetPrivateField(controller, "playerHealth", health);
                SetPrivateField(controller, "hubCargoHold", hold);
                SetPrivateField(controller, "deathRecoverySeconds", 1f);
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);

                Assert.IsTrue(controller.OperateBongoTerminal());
                controller.State.CompleteBongoTravel();
                Assert.AreEqual(GameMapId.JonggaEstate, controller.State.CurrentMap);
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Loaded ledger", 230, 1.5f, 1), out _));
                Assert.IsTrue(player.TryCollectArtifact(new ArtifactDefinition("Hand relic", 120, 1f, 1)));

                Assert.IsTrue(health.ApplyDamage(999, EnemyKind.Ghost));

                Assert.AreEqual(ContractRunResult.Downed, controller.Contract.LastRunResult);
                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.IsTrue(player.IsInputLocked);
                Assert.AreEqual(0, player.Inventory.Items.Count);
                Assert.AreEqual(1, hold.CargoCount);
                Assert.AreEqual(230, hold.TotalCargoValue);
                Assert.IsNotNull(GameObject.Find("DroppedArtifact"));
                StringAssert.Contains("Run failed", controller.FeedbackMessage);

                controller.TickRunFailureRecoveryForTest(1f);

                Assert.IsFalse(player.IsInputLocked);
                Assert.IsFalse(health.IsDowned);
                Assert.AreEqual(health.MaxHealth, health.CurrentHealth);
                StringAssert.Contains("Cargo preserved: 230", controller.FeedbackMessage);
            }
            finally
            {
                var dropped = GameObject.Find("DroppedArtifact");
                if (dropped != null)
                {
                    Object.DestroyImmediate(dropped);
                }

                Object.DestroyImmediate(holdObject);
                Object.DestroyImmediate(playerObject);
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void HubDamageDoesNotCreateRunFailureOrLockPlayer()
        {
            var fixture = new GameObject("SafeHubDamageFixture");
            var playerObject = new GameObject("SafeHubPlayer");

            try
            {
                playerObject.AddComponent<CharacterController>();
                var player = playerObject.AddComponent<UnityPlayerController>();
                var health = playerObject.AddComponent<PlayerDamageReceiver>();
                typeof(UnityPlayerController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(player, null);
                typeof(PlayerDamageReceiver)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(health, null);

                var controller = fixture.AddComponent<GameLoopController>();
                SetPrivateField(controller, "player", player);
                SetPrivateField(controller, "playerHealth", health);
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);

                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.IsTrue(health.ApplyDamage(999, EnemyKind.Ghost));

                Assert.AreEqual(GameMapId.BongoHub, controller.State.CurrentMap);
                Assert.AreEqual(ContractRunResult.None, controller.Contract.LastRunResult);
                Assert.IsFalse(player.IsInputLocked);
                Assert.IsFalse(health.IsDowned);
                StringAssert.Contains("Safe zone", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void SettlementStationSettlesPhysicalCargoFromLoadedHold()
        {
            var fixture = new GameObject("SettlementStationFixture");
            var holdObject = new GameObject("HubCargoHoldFixture");
            var stationObject = new GameObject("SettlementStation");
            var actorObject = new GameObject("SettlementActor");

            try
            {
                var actor = actorObject.AddComponent<UnityPlayerController>();
                var controller = fixture.AddComponent<GameLoopController>();
                var hold = holdObject.AddComponent<VanCargoHold>();
                Assert.IsTrue(hold.TryStore(new ArtifactDefinition("Ledger", 230, 1.5f, 1), out _));

                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                SetPrivateField(controller, "hubCargoHold", hold);
                Assert.IsTrue(controller.State.BeginBongoTravel(GameMapId.SettlementOffice));
                controller.State.CompleteBongoTravel();

                var station = stationObject.AddComponent<SettlementStation>();
                SetPrivateField(station, "gameLoop", controller);

                Assert.IsTrue(station.CanInteract(actor));

                station.Interact(actor);

                Assert.AreEqual(230, controller.Quota.RecoveredValue);
                Assert.AreEqual(0, hold.CargoCount);
                StringAssert.Contains("+230", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(actorObject);
                Object.DestroyImmediate(stationObject);
                Object.DestroyImmediate(holdObject);
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void SettlementStationShowsNoCargoFeedbackForEmptyPhysicalHold()
        {
            var fixture = new GameObject("SettlementStationEmptyFixture");
            var stationObject = new GameObject("SettlementStation");
            var actorObject = new GameObject("SettlementActor");

            try
            {
                var actor = actorObject.AddComponent<UnityPlayerController>();
                var controller = fixture.AddComponent<GameLoopController>();
                typeof(GameLoopController)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, null);
                Assert.IsTrue(controller.State.BeginBongoTravel(GameMapId.SettlementOffice));
                controller.State.CompleteBongoTravel();

                var station = stationObject.AddComponent<SettlementStation>();
                SetPrivateField(station, "gameLoop", controller);

                Assert.IsTrue(station.CanInteract(actor));

                station.Interact(actor);

                Assert.AreEqual(0, controller.Quota.RecoveredValue);
                Assert.AreEqual("No loaded cargo", controller.FeedbackMessage);
            }
            finally
            {
                Object.DestroyImmediate(actorObject);
                Object.DestroyImmediate(stationObject);
                Object.DestroyImmediate(fixture);
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private static void AssertCommand(
            System.Collections.Generic.IReadOnlyList<VanTerminalCommand> commands,
            VanTerminalCommandType commandType,
            bool expectedEnabled,
            string expectedLabel)
        {
            foreach (var command in commands)
            {
                if (command.Type != commandType)
                {
                    continue;
                }

                Assert.AreEqual(expectedEnabled, command.IsEnabled, commandType.ToString());
                StringAssert.Contains(expectedLabel, command.Label);
                return;
            }

            Assert.Fail("Missing command: " + commandType);
        }

        private static void AssertCommandDisabledReason(
            System.Collections.Generic.IReadOnlyList<VanTerminalCommand> commands,
            VanTerminalCommandType commandType,
            string expectedReason)
        {
            foreach (var command in commands)
            {
                if (command.Type != commandType)
                {
                    continue;
                }

                StringAssert.Contains(expectedReason, command.DisabledReason);
                return;
            }

            Assert.Fail("Missing command: " + commandType);
        }
    }
}

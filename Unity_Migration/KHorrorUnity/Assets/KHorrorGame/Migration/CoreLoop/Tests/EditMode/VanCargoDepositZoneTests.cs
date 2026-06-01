using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace KHorrorGame.Migration.Tests
{
    public sealed class VanCargoDepositZoneTests
    {
        [Test]
        public void ManualDepositStoresPhysicalCargoWithoutPendingValue()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                var ledger = new ArtifactDefinition("Ledger", 230, 1.5f, 1);
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(ledger));

                Assert.IsTrue(fixture.DepositZone.ManualDeposit(fixture.Actor));

                Assert.AreEqual(1, fixture.CargoHold.CargoCount);
                Assert.AreEqual(230, fixture.CargoHold.TotalCargoValue);
                Assert.AreEqual(0, fixture.Actor.Inventory.Items.Count);
                Assert.AreEqual(0, fixture.GameLoop.State.PendingRecoveredValue);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ManualDepositWithoutCargoHoldKeepsHandsAndPendingValue()
        {
            var fixture = new CargoDepositFixture(false);

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1)));

                Assert.IsFalse(fixture.DepositZone.ManualDeposit(fixture.Actor));

                Assert.AreEqual(1, fixture.Actor.Inventory.Items.Count);
                Assert.AreEqual(0, fixture.GameLoop.State.PendingRecoveredValue);
                Assert.AreEqual("Cargo hold missing", fixture.DepositZone.LastFeedbackMessage);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void CargoLoadFailureAppearsInHudPrompt()
        {
            var fixture = new CargoDepositFixture(false);
            var hudObject = new GameObject("Hud");
            var textObject = new GameObject("CenterPromptText");

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1)));
                Assert.IsFalse(fixture.DepositZone.ManualDeposit(fixture.Actor));

                textObject.AddComponent<CanvasRenderer>();
                var centerText = textObject.AddComponent<Text>();
                var hud = hudObject.AddComponent<HudPresenter>();
                SetPrivateField(hud, "gameLoop", fixture.GameLoop);
                SetPrivateField(hud, "player", fixture.Actor);
                SetPrivateField(hud, "centerPromptText", centerText);

                InvokePrivate(hud, "Refresh");

                Assert.AreEqual("Cargo hold missing", centerText.text);
            }
            finally
            {
                Object.DestroyImmediate(hudObject);
                Object.DestroyImmediate(textObject);
                fixture.Destroy();
            }
        }

        [Test]
        public void ReturnTerminalDoesNotAutoExtractHeldCargo()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                var terminalObject = new GameObject("BongoReturnTerminal");
                terminalObject.transform.SetParent(fixture.Root.transform, false);
                var terminal = terminalObject.AddComponent<BongoReturnTerminal>();
                SetPrivateField(terminal, "gameLoop", fixture.GameLoop);
                InvokePrivate(terminal, "Awake");

                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1)));

                terminal.Interact(fixture.Actor);

                Assert.AreEqual(1, fixture.Actor.Inventory.Items.Count);
                Assert.AreEqual(0, fixture.GameLoop.State.PendingRecoveredValue);
                Assert.IsTrue(fixture.GameLoop.State.IsTraveling);
                Assert.AreEqual(GameMapId.BongoHub, fixture.GameLoop.State.TravelDestination.Value);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ResolveCurrentActorUsesCharacterControllerBoundsInsideCargoZone()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                var zoneCollider = fixture.DepositZone.GetComponent<BoxCollider>();
                zoneCollider.size = new Vector3(2f, 2f, 2f);
                fixture.Actor.transform.position = new Vector3(1.15f, 0f, 0f);
                Physics.SyncTransforms();

                var resolvedActor = InvokePrivate<UnityPlayerController>(fixture.DepositZone, "ResolveCurrentActor");

                Assert.AreSame(fixture.Actor, resolvedActor);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void CollectedArtifactCreatesVisibleHeldView()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1)));

                var held = GameObject.Find("Held_Ledger");

                Assert.IsNotNull(held, "Collected artifact should create a first-person held view.");
                Assert.IsNotNull(held.GetComponent<Renderer>(), "Held view should have a renderer.");
                Assert.IsNotNull(held.GetComponent<Renderer>().sharedMaterial, "Held view should use a visible material.");
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void LargeHeldArtifactObstructsLowerCenterView()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Jongga Chest", 420, 4.5f, 2, null, 2)));

                var held = GameObject.Find("Held_Jongga Chest");
                Assert.IsNotNull(held, "Large artifacts should create a two-hand first-person obstruction.");

                var mount = held.transform.parent;
                Assert.IsNotNull(mount);
                Assert.AreEqual("TwoHandHeldMount", mount.name);
                Assert.LessOrEqual(Mathf.Abs(mount.localPosition.x), 0.05f, "Two-hand cargo should sit near the center of the view.");
                Assert.GreaterOrEqual(mount.localPosition.y, -0.32f, "Two-hand cargo should be high enough to block the lower view.");
                Assert.LessOrEqual(mount.localPosition.y, -0.28f, "Two-hand cargo should sit low enough that the center prompt remains readable.");
                Assert.LessOrEqual(mount.localPosition.z, 0.5f, "Two-hand cargo should be close to the camera, not floating far ahead.");
                Assert.GreaterOrEqual(held.transform.localScale.x, 1.05f, "Large cargo needs enough width to visibly cover the center view.");
                Assert.GreaterOrEqual(held.transform.localScale.y, 0.62f, "Large cargo needs enough height to obscure the lower view.");
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void LargeHeldArtifactUsesMutedMaterialAndReadableDetailPieces()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition(
                    "Jongga Spirit Tablet",
                    760,
                    4.5f,
                    5,
                    new[] { "shrine", "tablet" },
                    2)));

                var held = GameObject.Find("Held_Jongga Spirit Tablet");
                Assert.IsNotNull(held);

                var renderer = held.GetComponent<Renderer>();
                Assert.IsNotNull(renderer);
                var color = renderer.sharedMaterial.color;
                Assert.LessOrEqual(Mathf.Max(color.r, color.g, color.b), 0.72f, "The carried shrine tablet should not bloom into a flat white rectangle.");
                Assert.GreaterOrEqual(color.a, 0.82f, "The carried object should stay legible instead of becoming a transparent placeholder.");

                var detailCount = 0;
                for (var i = 0; i < held.transform.childCount; i++)
                {
                    if (held.transform.GetChild(i).name.StartsWith("HeldDetail_"))
                    {
                        detailCount += 1;
                    }
                }

                Assert.GreaterOrEqual(detailCount, 3, "Large carried artifacts need visible trim/talisman/detail pieces so they read as props, not boxes.");
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void SmallHeldArtifactsOccupyBothSidesOfFirstPersonView()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1, null, 1)));
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Brass Bowl", 180, 1.2f, 1, null, 1)));

                var leftHeld = GameObject.Find("Held_Ledger");
                var rightHeld = GameObject.Find("Held_Brass Bowl");

                Assert.IsNotNull(leftHeld, "First one-hand artifact should be visible in the left hand.");
                Assert.IsNotNull(rightHeld, "Second one-hand artifact should be visible in the right hand.");
                Assert.AreEqual("LeftHandHeldMount", leftHeld.transform.parent.name);
                Assert.AreEqual("RightHandHeldMount", rightHeld.transform.parent.name);
                Assert.Less(leftHeld.transform.parent.localPosition.x, -0.18f);
                Assert.Greater(rightHeld.transform.parent.localPosition.x, 0.18f);
                Assert.GreaterOrEqual(leftHeld.transform.localScale.x, 0.42f, "One-hand cargo should not be a tiny placeholder cube.");
                Assert.GreaterOrEqual(rightHeld.transform.localScale.x, 0.42f, "One-hand cargo should not be a tiny placeholder cube.");
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void SmallHeldArtifactsUseDistinctReadableMaterials()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1, new[] { "paper" }, 1)));
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Brass Bowl", 180, 1.2f, 1, new[] { "metal" }, 1)));

                var leftHeld = GameObject.Find("Held_Ledger");
                var rightHeld = GameObject.Find("Held_Brass Bowl");
                Assert.IsNotNull(leftHeld);
                Assert.IsNotNull(rightHeld);

                var leftColor = leftHeld.GetComponent<Renderer>().sharedMaterial.color;
                var rightColor = rightHeld.GetComponent<Renderer>().sharedMaterial.color;

                Assert.AreNotEqual(leftColor, rightColor, "Different one-hand artifacts should not share the same flat placeholder material.");
                Assert.LessOrEqual(Mathf.Max(leftColor.r, leftColor.g, leftColor.b), 0.78f);
                Assert.LessOrEqual(Mathf.Max(rightColor.r, rightColor.g, rightColor.b), 0.78f);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void CargoDropInputInsideVanZoneDepositsInsteadOfDroppingLooseArtifact()
        {
            var fixture = new CargoDepositFixture(true);

            try
            {
                fixture.Actor.transform.position = fixture.DepositZone.transform.position;
                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ledger", 230, 1.5f, 1)));

                Assert.IsTrue(fixture.Actor.DropOrDepositCurrentArtifact());

                Assert.AreEqual(0, fixture.Actor.Inventory.Items.Count);
                Assert.AreEqual(1, fixture.CargoHold.CargoCount);
                Assert.AreEqual(230, fixture.CargoHold.TotalCargoValue);
                Assert.IsNull(GameObject.Find("DroppedArtifact"), "Van-zone G should load cargo into the van hold, not spawn loose floor cargo.");
                Assert.AreEqual("Cargo loaded", fixture.DepositZone.LastFeedbackMessage);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void CargoDropInputOutsideVanZoneSpawnsPickupAboveGround()
        {
            var fixture = new CargoDepositFixture(true);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);

            try
            {
                floor.name = "DropSafetyFloor";
                floor.transform.position = new Vector3(10f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(6f, 0.1f, 6f);
                fixture.Actor.transform.position = new Vector3(10f, 1.05f, 0f);
                fixture.Actor.transform.rotation = Quaternion.identity;

                var cameraObject = new GameObject("DropTestCamera");
                cameraObject.transform.SetParent(fixture.Actor.transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                cameraObject.transform.localRotation = Quaternion.Euler(62f, 0f, 0f);
                cameraObject.AddComponent<Camera>();
                SetPrivateField(fixture.Actor, "playerCamera", cameraObject.GetComponent<Camera>());
                Physics.SyncTransforms();

                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Ceramic Jar", 160, 1.2f, 1)));

                Assert.IsTrue(fixture.Actor.DropOrDepositCurrentArtifact());

                var dropped = GameObject.Find("DroppedArtifact");
                Assert.IsNotNull(dropped, "Outside the van, G should place the held artifact as a pickup in the world.");
                Assert.IsNotNull(dropped.GetComponent<ArtifactPickup>());
                Assert.AreEqual(0, fixture.CargoHold.CargoCount, "Loose floor drops must not count toward van settlement.");
                Assert.AreEqual(0, fixture.Actor.Inventory.Items.Count);
                Assert.GreaterOrEqual(dropped.GetComponent<Collider>().bounds.min.y, -0.001f, "Dropped cargo should be snapped above the walkable floor.");
            }
            finally
            {
                Object.DestroyImmediate(floor);
                var dropped = GameObject.Find("DroppedArtifact");
                if (dropped != null)
                {
                    Object.DestroyImmediate(dropped);
                }

                fixture.Destroy();
            }
        }

        [Test]
        public void VanCargoDepositZoneDoesNotProcessDropInputInItsOwnUpdateLoop()
        {
            var update = typeof(VanCargoDepositZone).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNull(update, "The G drop/load key should have one owner: UnityPlayerController. A zone Update would process the same key frame twice.");
        }

        [Test]
        public void CargoDropInputSnapsToLoweredFloorWithoutFloatingToWorldOrigin()
        {
            var fixture = new CargoDepositFixture(true);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);

            try
            {
                floor.name = "LoweredDropSafetyFloor";
                floor.transform.position = new Vector3(14f, -2.05f, 0f);
                floor.transform.localScale = new Vector3(6f, 0.1f, 6f);
                fixture.Actor.transform.position = new Vector3(14f, -0.9f, 0f);
                fixture.Actor.transform.rotation = Quaternion.identity;

                var cameraObject = new GameObject("LoweredDropTestCamera");
                cameraObject.transform.SetParent(fixture.Actor.transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                cameraObject.transform.localRotation = Quaternion.Euler(62f, 0f, 0f);
                cameraObject.AddComponent<Camera>();
                SetPrivateField(fixture.Actor, "playerCamera", cameraObject.GetComponent<Camera>());
                Physics.SyncTransforms();

                Assert.IsTrue(fixture.Actor.TryCollectArtifact(new ArtifactDefinition("Lowered Floor Jar", 160, 1.2f, 1)));

                Assert.IsTrue(fixture.Actor.DropOrDepositCurrentArtifact());

                var dropped = GameObject.Find("DroppedArtifact");
                Assert.IsNotNull(dropped);
                Assert.GreaterOrEqual(dropped.GetComponent<Collider>().bounds.min.y, -2.001f, "Dropped cargo should sit above the lowered floor surface.");
                Assert.Less(dropped.transform.position.y, -1.6f, "Dropped cargo should not be lifted back to world y=0 when the valid floor is lower.");
            }
            finally
            {
                Object.DestroyImmediate(floor);
                var dropped = GameObject.Find("DroppedArtifact");
                if (dropped != null)
                {
                    Object.DestroyImmediate(dropped);
                }

                fixture.Destroy();
            }
        }

        private sealed class CargoDepositFixture
        {
            public GameObject Root { get; }
            public UnityPlayerController Actor { get; }
            public GameLoopController GameLoop { get; }
            public VanCargoHold CargoHold { get; }
            public VanCargoDepositZone DepositZone { get; }

            public CargoDepositFixture(bool includeCargoHold)
            {
                Root = new GameObject("CargoDepositFixture");

                var playerObject = new GameObject("Player");
                playerObject.transform.SetParent(Root.transform, false);
                playerObject.AddComponent<CharacterController>();
                Actor = playerObject.AddComponent<UnityPlayerController>();

                var gameLoopObject = new GameObject("GameLoop");
                gameLoopObject.transform.SetParent(Root.transform, false);
                GameLoop = gameLoopObject.AddComponent<GameLoopController>();
                SetPrivateField(GameLoop, "player", Actor);
                InvokePrivate(GameLoop, "Awake");
                Assert.IsTrue(GameLoop.State.OperateBongoTerminal());
                GameLoop.State.CompleteBongoTravel();
                Assert.AreEqual(GameMapId.JonggaEstate, GameLoop.State.CurrentMap);

                if (includeCargoHold)
                {
                    var cargoHoldObject = new GameObject("CargoHold");
                    cargoHoldObject.transform.SetParent(Root.transform, false);
                    CargoHold = cargoHoldObject.AddComponent<VanCargoHold>();

                    var slot = new GameObject("CargoSlot").transform;
                    slot.SetParent(cargoHoldObject.transform, false);
                    slot.localPosition = new Vector3(0f, 0.2f, 0f);
                    CargoHold.RegisterSlot(slot);
                }

                var depositObject = new GameObject("VanCargoDepositZone");
                depositObject.transform.SetParent(Root.transform, false);
                depositObject.AddComponent<BoxCollider>();
                DepositZone = depositObject.AddComponent<VanCargoDepositZone>();
                SetPrivateField(DepositZone, "gameLoop", GameLoop);
                if (includeCargoHold)
                {
                    SetPrivateField(DepositZone, "cargoHold", CargoHold);
                }

                InvokePrivate(DepositZone, "Awake");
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

        private static T InvokePrivate<T>(object target, string methodName)
        {
            return (T)target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(target, null);
        }
    }
}

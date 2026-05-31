using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class ArtifactAppraisalTests
    {
        [Test]
        public void AppraisalShowsValueWeightHandsRiskAndSpecialTags()
        {
            var relic = new ArtifactDefinition(
                "Jongga spirit tablet",
                760,
                1.6f,
                5,
                new[] { "shrine_item", "jongga_relic" },
                2);

            var subject = ArtifactAppraisal.BuildPromptSubject(relic);

            StringAssert.Contains("Jongga spirit tablet", subject);
            StringAssert.Contains("Value 760", subject);
            StringAssert.Contains("1.6kg", subject);
            StringAssert.Contains("2H", subject);
            StringAssert.Contains("Risk +5", subject);
            StringAssert.Contains("High risk", subject);
        }

        [Test]
        public void AppraisalMarksTalismansAsPaperDoorSealTools()
        {
            var talisman = new ArtifactDefinition(
                "Kitchen talisman",
                120,
                0.2f,
                1,
                new[] { PaperDoorInteraction.TalismanTag },
                1);

            var subject = ArtifactAppraisal.BuildPromptSubject(talisman);

            StringAssert.Contains("Kitchen talisman", subject);
            StringAssert.Contains("Talisman", subject);
            StringAssert.Contains("seals paper doors", subject);
        }

        [Test]
        public void PickupPromptIncludesAppraisalSubject()
        {
            var pickupObject = new GameObject("ArtifactPickupFixture");

            try
            {
                var pickup = pickupObject.AddComponent<ArtifactPickup>();
                pickup.ApplyDefinition(new ArtifactDefinition(
                    "Kitchen talisman",
                    120,
                    0.2f,
                    1,
                    new[] { PaperDoorInteraction.TalismanTag },
                    1));

                StringAssert.StartsWith("[E] ", pickup.InteractionLabel);
                StringAssert.Contains("Kitchen talisman", pickup.InteractionLabel);
                StringAssert.Contains("Value 120", pickup.InteractionLabel);
                StringAssert.Contains("Talisman", pickup.InteractionLabel);
            }
            finally
            {
                Object.DestroyImmediate(pickupObject);
            }
        }

        [Test]
        public void PickupFailureReasonDistinguishesHandSlotsAndWeight()
        {
            var actor = CreateActor("ArtifactAppraisalActor", 1f);
            var pickupObject = new GameObject("HeavyPickupFixture");

            try
            {
                var pickup = pickupObject.AddComponent<ArtifactPickup>();
                pickup.ApplyDefinition(new ArtifactDefinition("Heavy jar", 90, 2.5f, 0, null, 1));

                Assert.IsFalse(pickup.CanInteract(actor));
                Assert.AreEqual("Too heavy: 2.5/1.0kg", pickup.InvalidInteractionReason(actor));

                Assert.IsTrue(actor.TryCollectArtifact(new ArtifactDefinition("Small charm", 10, 0.1f, 0, null, 1)));
                SetPrivateField(pickup, "weight", 0.2f);
                SetPrivateField(pickup, "handSlots", 2);

                Assert.IsFalse(pickup.CanInteract(actor));
                Assert.AreEqual("Need 2 free hand slots", pickup.InvalidInteractionReason(actor));
            }
            finally
            {
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(pickupObject);
            }
        }

        [Test]
        public void InventoryRejectsOverweightPickupEvenWhenCalledDirectly()
        {
            var actor = CreateActor("DirectWeightActor", 1f);

            try
            {
                Assert.IsFalse(actor.TryCollectArtifact(new ArtifactDefinition("Heavy jar", 90, 2.5f, 0, null, 1)));
                Assert.AreEqual(0, actor.Inventory.Items.Count);
            }
            finally
            {
                Object.DestroyImmediate(actor.gameObject);
            }
        }

        private static UnityPlayerController CreateActor(string name, float maxWeight)
        {
            var actorObject = new GameObject(name);
            actorObject.AddComponent<CharacterController>();
            var actor = actorObject.AddComponent<UnityPlayerController>();
            SetPrivateField(actor, "maxInventoryWeight", maxWeight);
            InvokePrivate(actor, "Awake");
            return actor;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected private field " + fieldName + " on " + target.GetType().Name);
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Expected private method " + methodName + " on " + target.GetType().Name);
            method.Invoke(target, null);
        }
    }
}

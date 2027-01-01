using NUnit.Framework;
using UnityEngine;

namespace KHorrorGame.Migration.Tests
{
    public sealed class PlayerDamageReceiverTests
    {
        [Test]
        public void DamageReceiverRaisesDownedOnceAndResetClearsState()
        {
            var playerObject = new GameObject("DamageReceiverFixture");

            try
            {
                var receiver = playerObject.AddComponent<PlayerDamageReceiver>();
                var downedEvents = 0;
                EnemyKind? downedSource = null;
                receiver.Downed += (source, damageSource) =>
                {
                    downedEvents += 1;
                    downedSource = damageSource;
                };

                Assert.IsTrue(receiver.ApplyDamage(999, EnemyKind.Ghost));
                Assert.IsTrue(receiver.IsDowned);
                Assert.AreEqual(1, downedEvents);
                Assert.AreEqual(EnemyKind.Ghost, downedSource);

                Assert.IsFalse(receiver.ApplyDamage(1, EnemyKind.Dokkaebi));
                Assert.AreEqual(1, downedEvents);

                receiver.ResetHealth(120);

                Assert.IsFalse(receiver.IsDowned);
                Assert.AreEqual(120, receiver.CurrentHealth);
                Assert.IsNull(receiver.LastDamageSource);
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }
    }
}

using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class GameplayStage2Tests
    {
        private sealed class TestDamageable : MonoBehaviour, IDamageable
        {
            public float MaxHp { get; set; } = 100f;
            public float CurrentHp { get; set; } = 100f;
            public bool IsAlive => CurrentHp > 0f;
            public DamageInfo LastDamage { get; private set; }

            public float TakeDamage(in DamageInfo damage)
            {
                LastDamage = damage;
                if (!IsAlive || damage.Amount <= 0f) return 0f;
                float lost = Mathf.Min(CurrentHp, damage.Amount);
                CurrentHp -= lost;
                return lost;
            }
        }

        [Test]
        public void CurrencyBarWidget_FormatsExactAndCompactNumbers()
        {
            var buf = new char[24];

            int len = CurrencyBarWidget.FormatNumber(999, buf, compact: true);
            Assert.AreEqual("999", new string(buf, 0, len));

            len = CurrencyBarWidget.FormatNumber(12_500, buf, compact: true);
            Assert.AreEqual("12.5K", new string(buf, 0, len));

            len = CurrencyBarWidget.FormatNumber(3_000_000, buf, compact: true);
            Assert.AreEqual("3M", new string(buf, 0, len));

            len = CurrencyBarWidget.FormatNumber(-2_400_000_000L, buf, compact: true);
            Assert.AreEqual("-2.4B", new string(buf, 0, len));

            len = CurrencyBarWidget.FormatNumber(12_500, buf, compact: false);
            Assert.AreEqual("12500", new string(buf, 0, len));
        }

        [Test]
        public void Hurtbox_ScalesAndForwardsDamageToOwner()
        {
            var root = new GameObject("TargetRoot");
            var child = new GameObject("HeadHurtbox");
            child.transform.SetParent(root.transform);

            try
            {
                var owner = root.AddComponent<TestDamageable>();
                var hurtbox = child.AddComponent<Hurtbox>();
                hurtbox.SetOwner(owner);
                hurtbox.DamageMultiplier = 2f;

                float lost = hurtbox.TakeDamage(new DamageInfo(15f, isCritical: false, sourceId: 7));
                Assert.AreEqual(30f, lost, 0.0001f);
                Assert.AreEqual(70f, owner.CurrentHp, 0.0001f);
                Assert.AreEqual(7, owner.LastDamage.SourceId);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Projectile_LaunchAndPoolCallbacksWork()
        {
            var go = new GameObject("ProjectileTest");
            try
            {
                var projectile = go.AddComponent<Projectile>();
                var dmg = new DamageInfo(25f, isCritical: true, sourceId: 9);
                projectile.Launch(new Vector3(1f, 2f, 3f), Vector3.right, in dmg, overrideSpeed: 20f, overrideLifetime: 2f);

                Assert.IsTrue(projectile.IsLaunched);
                Assert.AreEqual(9, projectile.SourceId);
                Assert.AreEqual(new Vector3(1f, 2f, 3f), go.transform.position);

                projectile.OnDespawned();
                Assert.IsFalse(projectile.IsLaunched);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TriggerVolume_OneShotAndResetWork()
        {
            var go = new GameObject("TriggerVolumeTest");
            try
            {
                var volume = go.AddComponent<TriggerVolume>();
                int count = 0;
                volume.Triggered += _ => count++;

                var ctx = new InteractionContext(42, Vector3.zero, 0);
                Assert.IsTrue(volume.CanInteract(in ctx));
                Assert.IsTrue(volume.TryInteract(in ctx));
                Assert.AreEqual(1, count);
                Assert.AreEqual(1, volume.TriggerCount);

                volume.ResetVolume();
                Assert.AreEqual(0, volume.TriggerCount);
                Assert.IsFalse(volume.IsConsumed);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Steering2DMovement_InitializesAndStopsCleanly()
        {
            var go = new GameObject("Mover2D");
            try
            {
                var controller = go.AddComponent<MovementController>();
                var steering = go.AddComponent<Steering2DMovement>();
                steering.Speed = 8f;
                steering.StopDistance = 0.1f;

                Assert.IsTrue(controller.SetSystem(steering));
                Assert.IsTrue(controller.Warp(new Vector3(2f, 3f, 5f)));
                Assert.AreEqual(new Vector3(2f, 3f, 5f), go.transform.position);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

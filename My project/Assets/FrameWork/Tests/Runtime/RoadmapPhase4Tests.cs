using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public sealed class RoadmapPhase4Tests
    {
        private string key;
        private GameObject root;
        private ConditionSet condition;
        private UnityEngine.Random.State random;

        [SetUp]
        public void SetUp()
        {
            key = "test.wallet." + Guid.NewGuid().ToString("N");
            random = UnityEngine.Random.state;
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            if (condition != null) Object.DestroyImmediate(condition);
            PlayerPrefs.DeleteKey(key);
            UnityEngine.Random.state = random;
        }

        private WalletService Wallet() => new WalletService(new InventoryService(key, 1,
            new Dictionary<string, int> { ["coin"] = 100, ["gem"] = 10 }));

        [Test]
        public void HistoryLimitNeverExpiresReceipts()
        {
            var limits = new Dictionary<string,int> { ["coin"] = 1000 };
            var wallet = new WalletService(new InventoryService(key, 1, limits));
            for (int i = 0; i < 101; i++)
                Assert.AreEqual(GrantResult.Applied, wallet.Credit(i.ToString(), "coin", 1));
            var restored = new WalletService(new InventoryService(key, 1, limits));
            Assert.AreEqual(100, restored.HistoryCount);
            Assert.AreEqual(GrantResult.AlreadyApplied, restored.Credit("0", "coin", 1));
            Assert.AreEqual(GrantResult.Rejected, restored.Credit("0", "coin", 2));
            Assert.AreEqual(101, restored.GetBalance("coin"));
        }

        [Test]
        public void WalletDeduplicatesNonConsecutiveTransactionsAcrossReload()
        {
            var wallet = Wallet();
            Assert.AreEqual(GrantResult.Applied, wallet.Credit("a", "coin", 20));
            Assert.AreEqual(GrantResult.Applied, wallet.Credit("b", "coin", 10));
            Assert.AreEqual(GrantResult.AlreadyApplied, wallet.Credit("a", "coin", 20));
            Assert.AreEqual(2, wallet.HistoryCount);
            Assert.IsFalse(wallet.TrySpend("coin", 31));
            Assert.IsTrue(wallet.TrySpend("coin", 7));
            int history = wallet.HistoryCount;
            var restored = Wallet();
            Assert.AreEqual(23, restored.GetBalance("coin"));
            Assert.AreEqual(history, restored.HistoryCount);
            Assert.AreEqual(GrantResult.AlreadyApplied, restored.Credit("a", "coin", 20));
            Assert.AreEqual(GrantResult.AlreadyApplied, restored.Credit("b", "coin", 10));
            Assert.AreEqual(history, restored.HistoryCount);
            Assert.AreEqual(23, restored.GetBalance("coin"));
        }

        [Test]
        public void RejectedCreditCanBeRetriedAfterSpaceIsFreed()
        {
            var wallet = Wallet();
            Assert.AreEqual(GrantResult.Applied, wallet.Credit("starter", "coin", 1));
            Assert.AreEqual(GrantResult.Rejected, wallet.Credit("gift", "gem", 2));
            Assert.AreEqual(0, wallet.GetBalance("gem"));
            Assert.AreEqual(1, wallet.HistoryCount);
            Assert.IsTrue(wallet.TrySpend("coin", 1));
            var restored = Wallet();
            Assert.AreEqual(GrantResult.Applied, restored.Credit("gift", "gem", 2));
            Assert.AreEqual(2, Wallet().GetBalance("gem"));
        }

        private ConditionContext CreateGate()
        {
            condition = ScriptableObject.CreateInstance<ConditionSet>();
            condition.Mode = ConditionMode.All;
            condition.Rules.Add(new ConditionRule { Key = "level", Source = ConditionSource.Value,
                Comparison = ConditionComparison.AtLeast, Value = 5 });
            var context = new ConditionContext();
            context.Set("level", 4);
            return context;
        }

        [Test]
        public void AchievementRequiresConditionAndCannotBeReclaimedAfterReload()
        {
            var context = CreateGate();
            var wallet = Wallet();
            var service = new AchievementService(wallet);
            const string id = "reach-five";
            Assert.AreEqual(GrantResult.Rejected, service.Claim(id, condition, context, "coin", 12));
            Assert.IsFalse(service.IsClaimed(id));
            Assert.AreEqual(0, wallet.GetBalance("coin"));
            context.Set("level", 5);
            Assert.AreEqual(GrantResult.Applied, service.Claim(id, condition, context, "coin", 12));
            Assert.IsTrue(service.IsClaimed(id));
            var restored = Wallet();
            var achievements = new AchievementService(restored);
            Assert.IsTrue(achievements.IsClaimed(id));
            Assert.AreEqual(GrantResult.AlreadyApplied, achievements.Claim(id, condition, context, "coin", 12));
            Assert.AreEqual(12, restored.GetBalance("coin"));
            Assert.AreEqual(1, restored.HistoryCount);
        }

        [Test]
        public void AchievementIsNotConsumedByFullInventory()
        {
            var context = CreateGate();
            context.Set("level", 6);
            var wallet = Wallet();
            Assert.AreEqual(GrantResult.Applied, wallet.Credit("starter", "gem", 1));
            var service = new AchievementService(wallet);
            Assert.AreEqual(GrantResult.Rejected, service.Claim("bonus", condition, context, "coin", 5));
            Assert.IsFalse(service.IsClaimed("bonus"));
            Assert.IsTrue(wallet.TrySpend("gem", 1));
            var retry = new AchievementService(Wallet());
            Assert.IsFalse(retry.IsClaimed("bonus"));
            Assert.AreEqual(GrantResult.Applied, retry.Claim("bonus", condition, context, "coin", 5));
            Assert.AreEqual(5, Wallet().GetBalance("coin"));
        }

        [Test]
        public void RefreshReplacesMagnitudeAndRestartsExpiryOnOriginalHandle()
        {
            var stats = new StatService();
            stats.Define("speed", 10);
            var buffs = new BuffService(stats);
            int first = buffs.Apply("boots", "speed", 2, 1);
            Assert.Greater(first, 0);
            Assert.AreEqual(12f, stats.Get("speed"));
            buffs.Tick(0.75f);
            Assert.AreEqual(first, buffs.Apply("boots", "speed", 5, 2, BuffPolicy.Refresh));
            Assert.AreEqual(1, buffs.Count);
            Assert.AreEqual(15f, stats.Get("speed"));
            buffs.Tick(1.75f);
            Assert.AreEqual(15f, stats.Get("speed"));
            buffs.Tick(0.25f);
            Assert.AreEqual(0, buffs.Count);
            Assert.AreEqual(10f, stats.Get("speed"));
            int next = buffs.Apply("boots", "speed", 3, 1);
            Assert.IsFalse(buffs.Remove(first));
            Assert.AreEqual(13f, stats.Get("speed"));
            Assert.IsTrue(buffs.Remove(next));
            Assert.AreEqual(10f, stats.Get("speed"));
        }

        [Test]
        public void StackLimitDoesNotReplaceLiveBuffsOrRemovePermanentModifiers()
        {
            var stats = new StatService();
            stats.Define("power", 2);
            stats.AddFlat("power", 3);
            var buffs = new BuffService(stats);
            int Apply() => buffs.Apply("rage", "power", 4, 1, BuffPolicy.Stack, 2);
            int a = Apply(), b = Apply();
            Assert.Greater(a, 0);
            Assert.Greater(b, 0);
            Assert.AreNotEqual(a, b);
            Assert.AreEqual(0, Apply());
            Assert.AreEqual(2, buffs.Count);
            Assert.AreEqual(13f, stats.Get("power"));
            buffs.Tick(0.5f);
            Assert.IsTrue(buffs.Remove(a));
            Assert.IsFalse(buffs.Remove(a));
            Assert.AreEqual(9f, stats.Get("power"));
            int c = Apply();
            Assert.Greater(c, 0);
            buffs.Tick(0.5f);
            Assert.AreEqual(1, buffs.Count);
            Assert.AreEqual(9f, stats.Get("power"));
            Assert.IsFalse(buffs.Remove(b));
            buffs.Tick(0.5f);
            Assert.AreEqual(0, buffs.Count);
            Assert.AreEqual(5f, stats.Get("power"));
        }

        private ComponentPool<ItemWheelLuckyView> CreatePool()
        {
            root = new GameObject("Wave test");
            var prefab = new GameObject("Template").AddComponent<ItemWheelLuckyView>();
            prefab.transform.SetParent(root.transform, false);
            return new ComponentPool<ItemWheelLuckyView>(prefab, root.transform, 3, 3);
        }

        private static readonly Bounds Area = new Bounds(new Vector3(10, 0, -10), new Vector3(4, 2, 6));

        [Test]
        public void WaveWaitsForIntervalAndCapacityWithoutLosingPendingSpawns()
        {
            var pool = CreatePool();
            var wave = new WaveSpawner<ItemWheelLuckyView>(pool, 2, 42);
            wave.StartWave(3, 1f, Area);
            Assert.AreEqual(1, wave.Tick(0));
            Assert.AreEqual(0, wave.Tick(0.5f));
            Assert.AreEqual(1, wave.Tick(0.5f));
            Assert.AreEqual(2, wave.Alive);
            Assert.AreEqual(0, wave.Tick(1f));
            Assert.AreEqual(2, pool.CountActive);
            ItemWheelLuckyView returned = null;
            pool.ForEachActive(item =>
            {
                Assert.IsTrue(Area.Contains(item.transform.position));
                returned = item;
            });
            pool.Return(returned);
            Assert.AreEqual(1, wave.Tick(1f));
            Assert.AreEqual(2, wave.Alive);
            pool.ReturnAll();
            Assert.AreEqual(0, wave.Tick(5f));
            Assert.AreEqual(0, wave.Alive);
        }

        [Test]
        public void ClearCancelsRemainingWaveAndPreservesUnrelatedPoolLease()
        {
            var pool = CreatePool();
            var other = pool.Get();
            var wave = new WaveSpawner<ItemWheelLuckyView>(pool, 2);
            wave.StartWave(5, 1f, Area);
            Assert.AreEqual(1, wave.Tick(0));
            wave.Clear();
            Assert.AreEqual(0, wave.Alive);
            Assert.AreEqual(0, wave.Tick(10));
            Assert.AreEqual(1, pool.CountActive);
            Assert.IsTrue(pool.IsActive(other));
            pool.Return(other);
        }
    }
}

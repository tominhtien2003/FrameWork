using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class ShopProgressionTests
    {
        string key;

        [SetUp]
        public void Setup() => key = "test.shop." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void Cleanup() => PlayerPrefs.DeleteKey(key);

        InventoryService Open(int capacity = 3) => new InventoryService(key, capacity,
            new Dictionary<string, int> { ["coin"] = 100, ["ore"] = 10, ["level"] = 10 });

        [Test]
        public void UpgradeChecksFundsExpectedLevelAndMaxAcrossReload()
        {
            var inventory = Open();
            var upgrades = new UpgradeService(inventory);
            Assert.IsFalse(upgrades.TryUpgrade("level", 0, "coin", 10, 1));
            Assert.AreEqual(0, inventory.GetAmount("level"));
            Assert.IsTrue(inventory.TryAdd("coin", 20));
            Assert.IsTrue(upgrades.TryUpgrade("level", 0, "coin", 10, 1));
            inventory = Open();
            upgrades = new UpgradeService(inventory);
            Assert.IsFalse(upgrades.TryUpgrade("level", 0, "coin", 10, 1));
            Assert.IsFalse(upgrades.TryUpgrade("level", 1, "coin", 10, 1));
            Assert.AreEqual(1, inventory.GetAmount("level"));
            Assert.AreEqual(10, inventory.GetAmount("coin"));
        }

        [Test]
        public void FailedPurchaseDoesNotConsumeMoneyOrOrder()
        {
            var inventory = Open(1);
            var shop = new ShopService(inventory);
            bool Buy() => shop.TryBuy("mine", "coin", "ore", 10, 1, 1, 1, 1);
            Assert.IsFalse(Buy());
            Assert.IsTrue(inventory.TryAdd("coin", 11));
            Assert.IsFalse(Buy());
            Assert.AreEqual(11, inventory.GetAmount("coin"));
            Assert.AreEqual(0, inventory.GetAmount("ore"));
            Assert.IsTrue(inventory.TrySpend("coin", 1));
            Assert.IsTrue(Buy());
            Assert.AreEqual(1, inventory.GetAmount("ore"));
            Assert.AreEqual(0, inventory.GetAmount("coin"));
        }

        [Test]
        public void PurchaseRejectsReplayAndPeriodRollbackAfterReload()
        {
            var inventory = Open();
            Assert.IsTrue(inventory.TryAdd("coin", 50));
            var shop = new ShopService(inventory);
            bool Buy(int period, int order) =>
                shop.TryBuy("mine", "coin", "ore", 11, 2, period, order, 1, 50);
            Assert.IsTrue(Buy(1, 1));
            inventory = Open();
            shop = new ShopService(inventory);
            Assert.IsFalse(Buy(1, 1));
            Assert.IsFalse(Buy(1, 2));
            Assert.IsTrue(Buy(2, 1));
            inventory = Open();
            shop = new ShopService(inventory);
            Assert.IsFalse(Buy(0, 1));
            Assert.IsFalse(shop.TryBuy("mine", "coin", "ore", 11, 2, 1, 2, 3));
            Assert.IsFalse(Buy(1, 1));
            Assert.AreEqual(38, inventory.GetAmount("coin"));
            Assert.AreEqual(4, inventory.GetAmount("ore"));
            Assert.IsTrue(shop.TrySell("sale", "coin", "ore", 3, 2, 1, 1, 2));
            Assert.IsFalse(shop.TrySell("sale", "coin", "ore", 3, 2, 1, 1, 2));
            Assert.AreEqual(41, inventory.GetAmount("coin"));
            Assert.AreEqual(2, inventory.GetAmount("ore"));
        }

        [Test]
        public void ProgressionUsesCumulativeThresholdsAndLongXp()
        {
            var progress = new Progression(new[] { 10, 30, 60 }, 2);
            progress.AddXp(9);
            Assert.IsFalse(progress.IsUnlocked(2));
            progress.AddXp(1);
            Assert.AreEqual(2, progress.Level);
            Assert.IsTrue(progress.IsUnlocked(2));
            progress.AddXp(20);
            Assert.AreEqual(3, progress.Level);
            Assert.AreEqual(2, progress.Rank);
            progress.AddXp(int.MaxValue);
            Assert.AreEqual(4, progress.Level);
            Assert.AreEqual(30L + int.MaxValue, progress.Xp);
        }

        [Test]
        public void PityAppliesPerGroupAndResetsAfterRare()
        {
            var loot = new LootTable(123, 3,
                new LootTable.Entry("mine", "ore", 1000000),
                new LootTable.Entry("mine", "ruby", 1, true),
                new LootTable.Entry("wood", "oak", 1, true));
            for (int cycle = 0; cycle < 2; cycle++)
            {
                Assert.AreEqual("ore", loot.Roll("mine"));
                Assert.AreEqual("oak", loot.Roll("wood"));
                Assert.AreEqual("ore", loot.Roll("mine"));
                Assert.AreEqual("ruby", loot.Roll("mine"));
            }
        }
    }
}

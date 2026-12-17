using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class QuestProductionTests
    {
        string key;

        [SetUp]
        public void Setup() => key = "test.production." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void Cleanup() => PlayerPrefs.DeleteKey(key);

        InventoryService Open(int slots = 3) => new InventoryService(key, slots,
            new Dictionary<string, int> { ["coin"] = 100, ["ore"] = 100 });

        [Test]
        public void QuestChecksConditionsPrerequisiteAndBranchAcrossReload()
        {
            var inventory = Open();
            var quests = new QuestService(new WalletService(inventory));
            bool Left() => quests.TryComplete("left", "root", () => true, "coin", 3, "right");
            Assert.IsFalse(Left());
            Assert.IsFalse(quests.TryComplete("root", null, () => false, "coin", 1));
            Assert.IsFalse(quests.IsComplete("root"));
            Assert.IsTrue(quests.TryComplete("root", null, () => true, "coin", 1));
            Assert.IsTrue(Left());
            inventory = Open();
            quests = new QuestService(new WalletService(inventory));
            Assert.IsTrue(quests.IsComplete("left"));
            Assert.IsFalse(Left());
            Assert.IsFalse(quests.TryComplete("right", "root", () => true, "coin", 5, "left"));
            Assert.AreEqual(4, inventory.GetAmount("coin"));
        }

        [Test]
        public void OfflineCapDiscardsExcessAndRejectsClockRollback()
        {
            var inventory = Open();
            var offline = new OfflineRewardService(inventory, "mill", "coin", 2, 10);
            Assert.IsTrue(offline.TryClaim(100));
            Assert.AreEqual(0, inventory.GetAmount("coin"));
            Assert.IsFalse(offline.TryClaim(101));
            Assert.IsTrue(offline.MarkDeparture(102));
            Assert.IsTrue(offline.TryClaim(200));
            inventory = Open();
            offline = new OfflineRewardService(inventory, "mill", "coin", 2, 10);
            Assert.IsFalse(offline.TryClaim(200));
            Assert.IsFalse(offline.TryClaim(110));
            Assert.AreEqual(20, inventory.GetAmount("coin"));
            Assert.IsFalse(offline.TryClaim(201));
            Assert.AreEqual(20, inventory.GetAmount("coin"));
            Assert.IsTrue(offline.MarkDeparture(300));
            Assert.IsFalse(offline.MarkDeparture(280));
            Assert.IsTrue(offline.TryClaim(303));
            Assert.AreEqual(26, inventory.GetAmount("coin"));
        }

        [Test]
        public void FailedOfflineCreditCanRetryAtSameTime()
        {
            var inventory = Open(1);
            Assert.IsTrue(inventory.TryAdd("ore", 1));
            var offline = new OfflineRewardService(inventory, "mine", "coin", 1, 10);
            Assert.IsTrue(offline.TryClaim(99));
            Assert.IsTrue(offline.MarkDeparture(100));
            Assert.IsFalse(offline.TryClaim(105));
            Assert.IsFalse(offline.MarkDeparture(106));
            Assert.IsTrue(inventory.TrySpend("ore", 1));
            Assert.IsTrue(offline.TryClaim(105));
            Assert.AreEqual(5, inventory.GetAmount("coin"));
        }

        ProductionQueue CreateQueue(InventoryService inventory) =>
            new ProductionQueue(inventory, "mill", 2, new CraftRecipe("craft", 5,
                new Dictionary<string, int> { ["coin"] = 3 },
                new Dictionary<string, int> { ["ore"] = 1 }));

        [Test]
        public void QueueRestoresOnlyUncollectedOrdersAndKeepsSequentialDeadlines()
        {
            var inventory = Open();
            Assert.IsTrue(inventory.TryAdd("coin", 12));
            var queue = CreateQueue(inventory);
            Assert.IsTrue(queue.TryEnqueue("craft", 100));
            Assert.IsTrue(queue.TryEnqueue("craft", 100));
            Assert.IsFalse(queue.TryEnqueue("craft", 100));
            Assert.AreEqual(105, queue.ReadyAt);
            Assert.IsFalse(queue.TryCollect(99));
            Assert.IsFalse(queue.TryCollect(104));
            string saved = queue.Save();
            Assert.IsTrue(queue.TryCollect(105));
            inventory = Open();
            queue = CreateQueue(inventory);
            queue.Restore(saved);
            Assert.AreEqual(1, queue.Count);
            Assert.AreEqual(110, queue.ReadyAt);
            Assert.IsFalse(queue.TryCollect(109));
            Assert.IsTrue(queue.TryCollect(110));
            Assert.AreEqual(0, queue.Count);
            Assert.AreEqual(0, queue.ReadyAt);
            Assert.AreEqual(2, inventory.GetAmount("ore"));
            Assert.AreEqual(6, inventory.GetAmount("coin"));
        }

        [Test]
        public void TimedCraftRequiresQueueAndKnownItems()
        {
            var inventory = Open();
            inventory.TryAdd("coin", 1);
            CraftRecipe Make(int seconds, string output) => new CraftRecipe("craft", seconds,
                new Dictionary<string,int> { ["coin"] = 1 }, new Dictionary<string,int> { [output] = 1 });
            Assert.IsFalse(Make(5, "ore").TryCraft(inventory));
            Assert.Throws<ArgumentException>(() => new ProductionQueue(inventory, "q", 1, Make(5, "bad")));
            Assert.IsTrue(Make(0, "ore").TryCraft(inventory));
        }

        [Test]
        public void MissingFundsKeepOrderUntilSuccessfulCollection()
        {
            var inventory = Open();
            Assert.IsTrue(inventory.TryAdd("coin", 3));
            var queue = CreateQueue(inventory);
            Assert.IsTrue(queue.TryEnqueue("craft", 1));
            Assert.IsTrue(inventory.TrySpend("coin", 1));
            Assert.IsFalse(queue.TryCollect(6));
            Assert.AreEqual(1, queue.Count);
            Assert.AreEqual(0, inventory.GetAmount("ore"));
            Assert.IsTrue(inventory.TryAdd("coin", 1));
            Assert.IsTrue(queue.TryCollect(6));
            Assert.IsFalse(queue.TryCollect(6));
            Assert.AreEqual(1, inventory.GetAmount("ore"));
            Assert.AreEqual(0, inventory.GetAmount("coin"));
        }
    }
}

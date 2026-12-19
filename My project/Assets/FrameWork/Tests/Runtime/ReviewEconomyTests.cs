using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public sealed class ReviewEconomyTests
    {
        private GameObject host;
        private ScriptableObject config;
        private string key;
        private UnityEngine.Random.State random;

        [SetUp]
        public void SetUp()
        {
            random = UnityEngine.Random.state;
            key = Guid.NewGuid().ToString("N");
            host = new GameObject("ReviewEconomy", typeof(RectTransform));
            host.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            if (config != null) Object.DestroyImmediate(config);
            foreach (var suffix in new[] { "", ".pending", ".sequence", ".used", ".day", ".wallet" })
                PlayerPrefs.DeleteKey(key + suffix);
            UnityEngine.Random.state = random;
        }

        private static FieldInfo Field(object owner, string name) =>
            owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        private DailyLoginManager Login()
        {
            var settings = ScriptableObject.CreateInstance<DailyLoginConfig>();
            config = settings;
            settings.SaveKey = key;
            settings.Days.Add(new DailyLoginDay { Rewards = { new TaskReward { Key = "coin", Amount = 1 } } });
            var login = host.AddComponent<DailyLoginManager>();
            Field(login, "config").SetValue(login, settings);
            return login;
        }

        private DailyTaskManager Tasks(string reward = "coin", int amount = 1)
        {
            var settings = ScriptableObject.CreateInstance<DailyTaskConfig>();
            config = settings;
            settings.SaveKey = key;
            settings.SlotCount = 1;
            settings.Mode = TaskBoardMode.FixedMilestones;
            settings.RewardStarCost = 1;
            settings.RewardKey = reward;
            settings.RewardAmount = amount;
            settings.Tasks.Add(new TaskDefinition { Id = "walk", ProgressKey = "steps", RewardStars = 1,
                Rewards = { new TaskReward { Key = "coin", Amount = 1 } } });
            var tasks = host.AddComponent<DailyTaskManager>();
            Field(tasks, "config").SetValue(tasks, settings);
            return tasks;
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void ExistingUnreadableSaveNeverBecomesNewProfile(bool login, bool wrongType)
        {
            if (wrongType) PlayerPrefs.SetInt(key, 83);
            else PlayerPrefs.SetString(key, "");
            TestDelegate initialize;
            if (login) initialize = Login().Initialize;
            else initialize = Tasks().Initialize;
            for (int i = 0; i < 2; i++)
            {
                Assert.Throws<InvalidOperationException>(initialize);
                Assert.IsTrue(PlayerPrefs.HasKey(key));
                if (wrongType) Assert.AreEqual(83, PlayerPrefs.GetInt(key));
                else Assert.AreEqual("", PlayerPrefs.GetString(key, "missing"));
            }
        }

        [TestCase("", 1)]
        [TestCase("coin", 0)]
        public void InvalidExchangeDoesNotConsumeStarsOrCreatePending(string item, int amount)
        {
            var tasks = Tasks(item, amount);
            host.SetActive(true);
            int grants = 0;
            tasks.TaskRewardsClaimed += (_, items) => { };
            tasks.RewardClaimed += (_, count) => grants++;
            Assert.IsTrue(tasks.Service.AddProgress("steps"));
            Assert.IsTrue(tasks.ClaimTask(0, "walk"));
            string before = PlayerPrefs.GetString(key);
            Assert.IsFalse(tasks.ClaimReward());
            Assert.AreEqual(0, grants);
            Assert.AreEqual(1, tasks.Service.CaptureState().Stars);
            Assert.AreEqual(before, PlayerPrefs.GetString(key));
            Assert.IsFalse(PlayerPrefs.HasKey(key + ".pending"));
        }

        [Test]
        public void UnknownWalletItemDoesNotSpendStars()
        {
            var tasks = Tasks("unknown");
            host.SetActive(true);
            var wallet = new InventoryService(key + ".wallet", 2, new Dictionary<string, int> { ["coin"] = 10 });
            using var rewards = new RewardService(wallet);
            rewards.Bind(tasks);
            Assert.IsTrue(tasks.Service.AddProgress("steps"));
            Assert.IsTrue(tasks.ClaimTask(0, "walk"));
            Assert.IsFalse(tasks.ClaimReward());
            Assert.AreEqual(1, tasks.Service.CaptureState().Stars);
            Assert.IsFalse(tasks.HasPending);
        }

        [Test]
        public void MoneyWritesThroughPrefDataRemainVisibleAfterAwake()
        {
            Assert.IsTrue(DataController.Instance == null);
            bool existed = PlayerPrefs.HasKey("user_money");
            int old = PrefData.UserMoney;
            try
            {
                PrefData.UserMoney = 100;
                var data = host.AddComponent<DataController>();
                host.SetActive(true);
                Assert.AreSame(data, DataController.Instance);
                PrefData.UserMoney = 200;
                DataController.UserMoney++;
                Assert.AreEqual(201, PrefData.UserMoney);
            }
            finally
            {
                DataController.UserMoney = old;
                if (!existed) PlayerPrefs.DeleteKey("user_money");
            }
        }

        [Test]
        public void InventoryCapacityRejectionPreservesSaveEventsAndPartialStacks()
        {
            var limits = new Dictionary<string, int> { ["wood"] = 6, ["stone"] = 3 };
            var wallet = new InventoryService(key, 2, limits);
            Assert.IsTrue(wallet.TryAdd("wood", 5));
            Assert.IsTrue(wallet.TryAdd("stone", 2));
            int events = 0;
            wallet.Changed += () => events++;
            string saved = PlayerPrefs.GetString(key);
            int history = wallet.HistoryCount;

            Assert.IsFalse(wallet.TryAdd("wood", 2), "Do not partially accept a batch which needs another slot.");
            Assert.IsFalse(wallet.TryAdd("stone", 2));
            Assert.AreEqual(saved, PlayerPrefs.GetString(key));
            Assert.AreEqual(history, wallet.HistoryCount);
            Assert.AreEqual(0, events);
            Assert.AreEqual(2, wallet.UsedSlots);
            Assert.AreEqual(5, wallet.GetAmount("wood"));
            Assert.AreEqual(2, wallet.GetAmount("stone"));

            Assert.IsTrue(wallet.TryAdd("wood", 1), "A partly filled stack still has room.");
            Assert.IsTrue(wallet.TrySpend("stone", 2), "Spending still works in a full bag.");
            Assert.IsTrue(wallet.TryAdd("wood", 6), "After freeing a slot, retry succeeds.");
            Assert.AreEqual(3, events);
            var restored = new InventoryService(key, 2, limits);
            Assert.AreEqual(2, restored.UsedSlots);
            Assert.AreEqual(12, restored.GetAmount("wood"));
            Assert.AreEqual(0, restored.GetAmount("stone"));
        }

        [Test]
        public void InventoryCapacityRejectionHandlesIntMaxWithoutOverflow()
        {
            var limits = new Dictionary<string, int> { ["wood"] = 1, ["stone"] = 1 };
            var wallet = new InventoryService(key, int.MaxValue, limits);
            Assert.IsTrue(wallet.TryAdd("wood", int.MaxValue));
            Assert.IsFalse(wallet.TryAdd("stone", 1));
            Assert.IsFalse(wallet.TryAdd("wood", 1));
            Assert.AreEqual(int.MaxValue, wallet.GetAmount("wood"));
            Assert.AreEqual(int.MaxValue, wallet.UsedSlots);
            Assert.IsTrue(wallet.TrySpend("wood", 1));
            Assert.IsTrue(wallet.TryAdd("stone", 1));
            Assert.AreEqual(int.MaxValue, wallet.UsedSlots);
        }

        private DailyLoginManager InterruptedLogin()
        {
            var login = Login();
            host.SetActive(true);
            login.RewardsClaimed += (_, items) => throw new InvalidOperationException("offline");
            Assert.Throws<InvalidOperationException>(() => login.Claim(0));
            Assert.Greater(login.Pending.Id, 0);
            return login;
        }

        [Test]
        public void MissingSequencePreservesPendingForReconciliation()
        {
            var login = InterruptedLogin();
            string payload = PlayerPrefs.GetString(key + ".pending");
            PlayerPrefs.DeleteKey(key + ".sequence");
            Assert.Throws<InvalidOperationException>(() => { _ = login.Pending; });
            Assert.AreEqual(payload, PlayerPrefs.GetString(key + ".pending"));
            Assert.IsFalse(PlayerPrefs.HasKey(key + ".sequence"));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{")]
        public void InvalidJournalPreservesBothKeys(string payload)
        {
            var login = InterruptedLogin();
            int id = login.Pending.Id;
            PlayerPrefs.SetString(key + ".pending", payload);
            Assert.Throws<InvalidOperationException>(() => { _ = login.Pending; });
            Assert.AreEqual(payload, PlayerPrefs.GetString(key + ".pending", "missing"));
            Assert.AreEqual(id, PlayerPrefs.GetInt(key + ".sequence"));
        }

        [Test]
        public void ReceiptSurvivesInterruptionBeforeAcknowledgement()
        {
            var login = Login();
            host.SetActive(true);
            var limits = new Dictionary<string, int> { ["coin"] = 10 };
            using (var first = new RewardService(new InventoryService(key + ".wallet", 1, limits)))
            {
                login.RewardsClaimed += (_, items) =>
                {
                    Assert.AreEqual(GrantResult.Applied, first.TryGrant(key, login.Pending));
                    throw new InvalidOperationException("interrupted");
                };
                Assert.Throws<InvalidOperationException>(() => login.Claim(0));
            }
            var wallet = new InventoryService(key + ".wallet", 1, limits);
            using var restored = new RewardService(wallet);
            Assert.AreEqual(1, wallet.GetAmount("coin"));
            Assert.IsTrue(restored.Recover(login));
            Assert.IsTrue(restored.Recover(login));
            Assert.AreEqual(1, wallet.GetAmount("coin"));
            Assert.IsFalse(login.HasPending);
        }

        [Test]
        public void DisposedWalletRejectsLateDeliveryFromAnotherProfile()
        {
            var login = InterruptedLogin();
            var wallet = new InventoryService(key + ".wallet", 1, new Dictionary<string, int> { ["coin"] = 10 });
            var rewards = new RewardService(wallet);
            rewards.Dispose();
            var pending = login.Pending;
            Assert.Throws<ObjectDisposedException>(() => rewards.Recover(login));
            Assert.Throws<ObjectDisposedException>(() => rewards.TryGrant(key, pending));
            Assert.Throws<ObjectDisposedException>(() => rewards.Bind(login));
            Assert.AreEqual(pending.Id, login.Pending.Id);
            Assert.AreEqual(0, wallet.GetAmount("coin"));
        }

        [Test]
        public void TwoAdReceiversCannotOpenTwoAds()
        {
            var settings = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            config = settings;
            var wheel = RuntimeAllocationTests.CreateWheel(host, settings, 0, new TaskReward { Key = "coin", Amount = 1 });
            key = settings.SaveKey;
            int requests = 0;
            wheel.RewardsReady += (index, items) => { };
            void Request(int id) => requests++;
            wheel.AdRequested += Request;
            Assert.IsTrue(wheel.CanStartSpin);
            wheel.AdRequested += Request;
            Assert.IsFalse(wheel.CanStartSpin);
            wheel.Spin();
            Assert.IsFalse(wheel.IsBusy);
            Assert.AreEqual(0, requests);
        }

        [TestCase(true, "Task/DailyLogin")]
        [TestCase(false, "Task/DailyTask")]
        public void BadgeHidesClaimableRewardUntilAcknowledged(bool login, string badgeKey)
        {
            int old = Badge.GetCount(badgeKey);
            try
            {
                PlayerPrefs.SetInt(key + ".sequence", 1);
                PlayerPrefs.SetString(key + ".pending", JsonUtility.ToJson(new PendingReward
                {
                    Source = login ? "login" : "walk",
                    Rewards = new[] { new TaskReward { Key = "coin", Amount = 1 } }
                }));
                IRewardSource source;
                if (login)
                {
                    var manager = Login();
                    source = manager;
                    host.AddComponent<DailyLoginBadge>();
                    host.SetActive(true);
                    Assert.IsTrue(manager.Service.CanClaim);
                }
                else
                {
                    var manager = Tasks();
                    source = manager;
                    host.AddComponent<DailyTaskBadge>();
                    host.SetActive(true);
                    Assert.IsTrue(manager.Service.AddProgress("steps"));
                    Assert.IsTrue(manager.Service.CanClaim(0, "walk"));
                }
                Assert.IsFalse(Badge.IsActive(badgeKey));
                Assert.IsTrue(source.Acknowledge(1));
                Assert.AreEqual(1, Badge.GetCount(badgeKey));
            }
            finally
            {
                host.SetActive(false);
                Badge.SetCount(badgeKey, old);
            }
        }

        [Test]
        public void BrokenDayListenerDoesNotSuppressNewWeekOrMonth()
        {
            float scale = Time.timeScale;
            try
            {
                var controller = host.AddComponent<GameTimeController>();
                UnityEvent Event(string name) => (UnityEvent)Field(controller, name).GetValue(controller);
                int weeks = 0, months = 0;
                Event("onNewDay").AddListener(() => throw new InvalidOperationException("day listener failed"));
                Event("onNewWeek").AddListener(() => weeks++);
                Event("onNewMonth").AddListener(() => months++);
                host.SetActive(true);
                GameTime.Clock = new GameClock(() => new DateTime(2027, 2, 1, 12, 0, 0, DateTimeKind.Utc), offsetMinutes: 0);
                Field(controller, "observed").SetValue(controller, GameTime.Today.AddDays(-1));
                LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: day listener failed"));
                controller.SendMessage("Update");
                Field(controller, "nextCheck").SetValue(controller, 0f);
                controller.SendMessage("Update");
                Assert.AreEqual(1, weeks);
                Assert.AreEqual(1, months);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Time.timeScale = scale;
            }
        }

        [Test]
        public void ThirtyTwoSettledNotificationsAreValidButAnEndlessLoopFails()
        {
            var stats = new StatService();
            stats.Define("level", 0);
            int calls = 0;
            stats.Changed += (name, value) =>
            {
                if (++calls != 32) stats.SetBase(name, value + 1);
            };
            stats.SetBase("level", 1);
            Assert.AreEqual(32, calls);
            Assert.AreEqual(32f, stats.Get("level"));
            Assert.Throws<InvalidOperationException>(() => stats.SetBase("level", 33));
        }

        [TestCase(ConditionComparison.Equal, true)]
        [TestCase(ConditionComparison.NotEqual, false)]
        [TestCase(ConditionComparison.AtLeast, true)]
        [TestCase(ConditionComparison.AtMost, true)]
        public void DecimalThresholdUsesStatPrecision(ConditionComparison comparison, bool expected)
        {
            var set = ScriptableObject.CreateInstance<ConditionSet>();
            config = set;
            var stats = new StatService();
            stats.Define("speed", 0.1f);
            set.Mode = ConditionMode.All;
            set.Rules.Add(new ConditionRule { Source = ConditionSource.Stat, Key = "speed",
                Comparison = comparison, Value = 0.1 });
            Assert.AreEqual(expected, set.Evaluate(new ConditionContext { Stats = stats }));
        }
    }
}

using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public class RewardSafetyTests
    {
        private string key;
        private GameObject host;
        private ScriptableObject config;
        private UnityEngine.Random.State random;

        [SetUp]
        public void SetUp()
        {
            key = Guid.NewGuid().ToString("N");
            random = UnityEngine.Random.state;
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            if (config != null) Object.DestroyImmediate(config);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key + ".pending");
            PlayerPrefs.DeleteKey(key + ".sequence");
            PlayerPrefs.DeleteKey(key + ".used");
            PlayerPrefs.DeleteKey(key + ".day");
            UnityEngine.Random.state = random;
        }

        private T CreateManager<T>(bool activate = true) where T : MonoBehaviour
        {
            if (host != null) Object.DestroyImmediate(host);
            host = new GameObject("Reward safety");
            host.SetActive(false);
            var manager = host.AddComponent<T>();
            typeof(T).GetField("config", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, config);
            if (activate) host.SetActive(true);
            return manager;
        }

        private void ConfigureTasks()
        {
            var board = ScriptableObject.CreateInstance<DailyTaskConfig>();
            config = board;
            board.SaveKey = key;
            board.SlotCount = 1;
            board.Mode = TaskBoardMode.FixedMilestones;
            board.RewardStarCost = 1;
            board.Tasks.Add(new TaskDefinition
            {
                Id = "walk", ProgressKey = "steps", RewardStars = 1,
                Rewards = { new TaskReward { Key = "coin", Amount = 7 } }
            });
        }

        private void ConfigureLogin()
        {
            var login = ScriptableObject.CreateInstance<DailyLoginConfig>();
            config = login;
            login.SaveKey = key;
            login.Days.Add(new DailyLoginDay { Rewards = { new TaskReward { Key = "coin", Amount = 7 } } });
        }

        [Test]
        public void MoneyReadBeforeAwakeUsesStoredBalance()
        {
            Assert.IsTrue(DataController.Instance == null, "Run in an empty scene before DataController.Awake.");
            const string moneyKey = "user_money";
            bool existed = PlayerPrefs.HasKey(moneyKey);
            int original = PrefData.UserMoney;
            try
            {
                PrefData.UserMoney = 100;
                DataController.UserMoney += 5;
                Assert.AreEqual(105, PrefData.UserMoney);
            }
            finally
            {
                DataController.UserMoney = original;
                if (!existed) PlayerPrefs.DeleteKey(moneyKey);
            }
        }

        [UnityTest]
        public System.Collections.IEnumerator ProgressBurstDefersJsonUntilLateUpdateAndFlushesOnDisable()
        {
            ConfigureTasks();
            ((DailyTaskConfig)config).Tasks[0].Target = 2000;
            var manager = CreateManager<DailyTaskManager>();
            Assert.IsTrue(manager.Service.AddProgress("steps"));
            manager.Save();
            string initial = PlayerPrefs.GetString(key);
            int accepted = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
                if (manager.Service.AddProgress("steps")) accepted++;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(1000, accepted);
            Assert.AreEqual(0, bytes);
            Assert.AreEqual(initial, PlayerPrefs.GetString(key));
            yield return null;
            Assert.AreEqual(1001, JsonUtility.FromJson<DailyTaskState>(PlayerPrefs.GetString(key)).Progress[0].Amount);
            Assert.IsTrue(manager.Service.AddProgress("steps"));
            manager.enabled = false;
            Assert.AreEqual(1002, JsonUtility.FromJson<DailyTaskState>(PlayerPrefs.GetString(key)).Progress[0].Amount);
        }

        [Test]
        public void InactiveTaskManagersCannotInitializeWithTheSameSaveKey()
        {
            ConfigureTasks();
            var first = CreateManager<DailyTaskManager>(false);
            first.Initialize();
            var duplicate = host.AddComponent<DailyTaskManager>();
            typeof(DailyTaskManager).GetField("config", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(duplicate, config);
            Assert.Throws<InvalidOperationException>(duplicate.Initialize);
            Assert.IsTrue(first.Service.AddProgress("steps"));
            first.Save();
            Assert.AreEqual(1, JsonUtility.FromJson<DailyTaskState>(PlayerPrefs.GetString(key)).Progress[0].Amount);
        }

        [Test]
        public void MalformedTaskSaveSurvivesTwoLoadAttempts()
        {
            ConfigureTasks();
            const string corrupt = "{\"Stars\":17,";
            PlayerPrefs.SetString(key, corrupt);
            for (int i = 0; i < 2; i++)
            {
                var manager = CreateManager<DailyTaskManager>(false);
                Assert.Throws<InvalidOperationException>(manager.Initialize);
                manager.Save();
                Assert.AreEqual(corrupt, PlayerPrefs.GetString(key));
            }
        }

        private void AssertBlocked(Action attempt)
        {
            string sequence = key + ".sequence";
            PlayerPrefs.DeleteKey(sequence);
            PlayerPrefs.SetString(sequence, "bad");
            Assert.IsTrue(PlayerPrefs.HasKey(sequence), "Missing test sequence");
            Assert.AreEqual("bad", PlayerPrefs.GetString(sequence));
            attempt();
            Assert.AreEqual("bad", PlayerPrefs.GetString(sequence));
            Assert.IsFalse(PlayerPrefs.HasKey(key + ".pending"));
            PlayerPrefs.DeleteKey(sequence);
            foreach (int value in new[] { -1, 0, int.MaxValue })
            {
                PlayerPrefs.SetInt(sequence, value);
                attempt();
                Assert.AreEqual(value, PlayerPrefs.GetInt(sequence, 123));
                Assert.IsFalse(PlayerPrefs.HasKey(key + ".pending"));
            }
        }

        [Test]
        public void InvalidSequencePreservesLogin()
        {
            ConfigureLogin();
            var manager = CreateManager<DailyLoginManager>();
            int claims = 0;
            manager.RewardsClaimed += (_, rewards) => claims++;
            Assert.IsTrue(manager.Service.CanClaim);
            AssertBlocked(() => Assert.IsFalse(manager.Claim(0)));
            Assert.AreEqual(0, claims);
            Assert.IsTrue(manager.Service.CanClaim);
        }

        [Test]
        public void InvalidSequencePreservesCompletedTaskAndStars()
        {
            ConfigureTasks();
            var manager = CreateManager<DailyTaskManager>();
            int claims = 0;
            manager.TaskRewardsClaimed += (_, rewards) => claims++;
            manager.RewardClaimed += (_, amount) => claims++;
            Assert.IsTrue(manager.Service.AddProgress("steps"));
            AssertBlocked(() => Assert.IsFalse(manager.ClaimTask(0, "walk")));
            Assert.IsTrue(manager.Service.CanClaim(0, "walk"));
            PlayerPrefs.DeleteKey(key + ".sequence");
            Assert.IsTrue(manager.ClaimTask(0, "walk"));
            AssertBlocked(() => Assert.IsFalse(manager.ClaimReward()));
            Assert.AreEqual(1, claims);
            Assert.AreEqual(1, manager.Service.CaptureState().Stars);
        }

        [Test]
        public void InvalidWheelCountersBlockFreeAndAdSpinsWithoutOverwrite()
        {
            host = new GameObject("Wheel", typeof(RectTransform));
            var settings = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            config = settings;
            var wheel = RuntimeAllocationTests.CreateWheel(host, settings, 1, new TaskReward { Key = "coin", Amount = 1 });
            key = settings.SaveKey;
            int ads = 0;
            wheel.AdRequested += _ => ads++;
            wheel.RewardsReady += (_, items) => { };
            PlayerPrefs.SetInt(key + ".used", -1);
            Assert.AreEqual(0, wheel.RemainingFreeSpins);
            wheel.Spin();
            Assert.IsFalse(wheel.IsBusy);
            Assert.AreEqual(-1, PlayerPrefs.GetInt(key + ".used"));
            PlayerPrefs.DeleteKey(key + ".used");
            settings.ResetFreeSpinsDaily = true;
            PlayerPrefs.SetInt(key + ".day", 20260230);
            wheel.Spin();
            Assert.IsFalse(wheel.IsBusy);
            Assert.AreEqual(20260230, PlayerPrefs.GetInt(key + ".day"));
            Assert.AreEqual(0, ads);
            PlayerPrefs.DeleteKey(key + ".day");
            Assert.IsTrue(wheel.CanStartSpin);
        }

        [Test]
        public void InvalidSequencePreservesFreeSpin()
        {
            host = new GameObject("Wheel", typeof(RectTransform));
            var settings = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            config = settings;
            var wheel = RuntimeAllocationTests.CreateWheel(host, settings, 1, new TaskReward { Key = "coin", Amount = 1 });
            key = settings.SaveKey;
            int claims = 0;
            wheel.RewardsReady += (_, items) => claims++;
            Assert.IsTrue(wheel.CanStartSpin);
            AssertBlocked(() =>
            {
                wheel.Spin();
                Assert.IsFalse(wheel.CanStartSpin);
                Assert.IsFalse(wheel.IsBusy);
                Assert.AreEqual(1, wheel.RemainingFreeSpins);
            });
            Assert.AreEqual(0, claims);
        }

        private static void FailNotification() => throw new InvalidOperationException("broken reward UI");

        private static void ExpectNotificationFailure() =>
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: broken reward UI"));

        [Test]
        public void BrokenLoginUiCannotBlockOrDuplicateDelivery()
        {
            ConfigureLogin();
            var manager = CreateManager<DailyLoginManager>();
            int amount = 0;
            manager.Changed += FailNotification;
            manager.RewardsClaimed += (_, rewards) => amount += rewards[0].Amount;
            ExpectNotificationFailure();
            Assert.IsTrue(manager.Claim(0));
            Assert.AreEqual(7, amount);
            Assert.IsFalse(CreateManager<DailyLoginManager>().Service.CanClaim);
        }

        [Test]
        public void InterruptedDeliverySurvivesReloadAndAcknowledgesOnce()
        {
            ConfigureLogin();
            var manager = CreateManager<DailyLoginManager>();
            int interruptedId = 0;
            manager.RewardsClaimed += (_, rewards) =>
            {
                interruptedId = manager.Pending.Id;
                throw new InvalidOperationException("wallet unavailable");
            };
            Assert.Throws<InvalidOperationException>(() => manager.Claim(0));
            Assert.Greater(interruptedId, 0);

            var restored = CreateManager<DailyLoginManager>();
            var pending = restored.Pending;
            Assert.IsNotNull(pending);
            Assert.AreEqual(interruptedId, pending.Id);
            Assert.AreEqual("coin", pending.Rewards[0].Key);
            Assert.AreEqual(7, pending.Rewards[0].Amount);
            Assert.IsFalse(restored.Acknowledge(interruptedId + 1));
            Assert.IsTrue(restored.Acknowledge(interruptedId));
            Assert.IsFalse(restored.Acknowledge(interruptedId));
            Assert.IsNull(CreateManager<DailyLoginManager>().Pending);
        }

        [Test]
        public void BrokenTaskUiCannotBlockTaskOrStarRewards()
        {
            ConfigureTasks();
            var manager = CreateManager<DailyTaskManager>();
            Assert.IsTrue(manager.Service.AddProgress("steps"));
            int coins = 0, exchanges = 0;
            manager.Changed += FailNotification;
            manager.TaskRewardsClaimed += (_, rewards) => coins += rewards[0].Amount;
            manager.RewardClaimed += (_, amount) => exchanges++;
            ExpectNotificationFailure();
            Assert.IsTrue(manager.ClaimTask(0, "walk"));
            ExpectNotificationFailure();
            Assert.IsTrue(manager.ClaimReward());
            Assert.AreEqual(7, coins);
            Assert.AreEqual(1, exchanges);
            var restored = CreateManager<DailyTaskManager>();
            Assert.IsFalse(restored.Service.CanClaim(0, "walk"));
            Assert.AreEqual(0, restored.Service.CaptureState().Stars);
        }
    }
}

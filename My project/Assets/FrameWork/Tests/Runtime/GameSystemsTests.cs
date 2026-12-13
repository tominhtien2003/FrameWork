using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using FrameWork.Examples;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

namespace FrameWork.Tests
{
    public sealed class GameSystemsTests
    {
        // UTC+7, one second before the 05:00 Monday / February reset.
        private static readonly DateTime BeforeReset = new DateTime(2027, 1, 31, 21, 59, 59, DateTimeKind.Utc);

        [Test]
        public void ClockAppliesLocalOffsetAndResetAcrossDayWeekAndMonth()
        {
            var clock = new GameClock(() => BeforeReset, () => 0d, 420, 5);
            Assert.AreEqual(BeforeReset, clock.UtcNow);
            Assert.AreEqual(new DateTime(2027, 2, 1, 4, 59, 59), clock.Now);
            Assert.AreEqual(new DateTime(2027, 1, 31), clock.Today);
            Assert.AreEqual(20270131, clock.DayKey);
            Assert.AreEqual(new DateTime(2027, 1, 25), clock.WeekStart);
            Assert.AreEqual(new DateTime(2027, 1, 1), clock.MonthStart);
            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.AreEqual(20270201, clock.DayKey);
            Assert.AreEqual(new DateTime(2027, 2, 1), clock.Today);
            Assert.AreEqual(clock.Today, clock.WeekStart);
            Assert.AreEqual(clock.Today, clock.MonthStart);
        }

        [Test]
        public void ServerClockUsesElapsedTimeAndBoundsOfflineDuration()
        {
            var device = BeforeReset;
            double elapsed = 100d;
            var clock = new GameClock(() => device, () => elapsed, 0);
            var server = BeforeReset.AddHours(3);
            clock.SyncServer(server);
            Assert.AreEqual(server, clock.UtcNow);
            device = device.AddDays(20);
            elapsed += 90;
            Assert.AreEqual(server.AddSeconds(90), clock.UtcNow);
            var limit = TimeSpan.FromMinutes(5);
            Assert.AreEqual(TimeSpan.FromSeconds(90), clock.OfflineSince(server, limit));
            Assert.AreEqual(limit, clock.OfflineSince(server.AddHours(-2), limit));
            Assert.AreEqual(TimeSpan.Zero, clock.OfflineSince(server.AddHours(2), limit));
        }

        [Test]
        public void LocalClockDetectsDeviceRollback()
        {
            var device = BeforeReset;
            var clock = new GameClock(() => device, () => 0d, 0);
            var original = clock.UtcNow;
            Assert.IsFalse(clock.ClockRewound);
            device = device.AddDays(-1);
            Assert.AreEqual(original.AddDays(-1), clock.UtcNow);
            Assert.IsTrue(clock.ClockRewound);
        }

        [Test]
        public void PauseFreezesGameplayButNotCalendarAndResumeUsesLatestSpeed()
        {
            var previous = GameTime.Clock;
            float scale = Time.timeScale;
            float speed = GameTime.Speed;
            bool paused = GameTime.IsPaused;
            try
            {
                GameTime.Clock = new GameClock(() => BeforeReset, () => 0d, 420, 5);
                GameTime.Resume();
                GameTime.Speed = 2f;
                Assert.AreEqual(2f, Time.timeScale);
                GameTime.Pause();
                GameTime.Pause();
                GameTime.Speed = 0.5f;
                Assert.AreEqual(0f, Time.timeScale);
                GameTime.Clock.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(20270201, GameTime.DayKey);
                GameTime.Resume();
                Assert.AreEqual(0.5f, Time.timeScale);
                Assert.Throws<ArgumentOutOfRangeException>(() => GameTime.Speed = float.NaN);
            }
            finally
            {
                GameTime.Clock = previous;
                GameTime.Resume();
                GameTime.Speed = speed;
                if (paused) GameTime.Pause();
                Time.timeScale = scale;
            }
        }

        private static TaskDefinition[] Tasks() => new[]
        {
            new TaskDefinition { Id = "walk", ProgressKey = "steps", Target = 1, RewardStars = 3 }
        };

        private static DailyLoginDay[] LoginDays() => new[]
        {
            new DailyLoginDay { Rewards = { new TaskReward { Key = "coin", Amount = 4 } } }
        };

        [Test]
        public void ReloadUnderEarlierClockDoesNotReopenClaimsOrResetStars()
        {
            var previous = GameTime.Clock;
            try
            {
                GameTime.Clock = new GameClock(() => BeforeReset, () => 0d, 0);
                var tasks = new DailyTaskService(Tasks(), 1);
                var login = new DailyLoginService(LoginDays());
                Assert.IsTrue(tasks.AddProgress("steps"));
                Assert.IsTrue(tasks.Claim(0, "walk", out _));
                Assert.IsTrue(login.Claim(0, out _));
                var board = tasks.CaptureState();
                var loginSave = login.CaptureState();
                GameTime.Clock = new GameClock(() => BeforeReset.AddDays(-1), () => 0d, 0);
                var restored = new DailyTaskService(Tasks(), 1, board);
                var restoredLogin = new DailyLoginService(LoginDays(), loginSave);
                Assert.IsFalse(restored.RefreshDay());
                Assert.AreEqual("20270131", restored.DayKey);
                Assert.AreEqual(3, restored.Stars);
                Assert.IsTrue(restored.IsClaimed("walk"));
                Assert.IsFalse(restoredLogin.Claim(0, out _));
                GameTime.Clock.Advance(TimeSpan.FromDays(1));
                Assert.IsFalse(restored.RefreshDay());
                Assert.IsFalse(restoredLogin.CanClaim);
                GameTime.Clock.Advance(TimeSpan.FromDays(1));
                Assert.IsTrue(restored.RefreshDay());
                Assert.AreEqual(0, restored.Stars);
                Assert.IsFalse(restored.IsClaimed("walk"));
                Assert.IsTrue(restoredLogin.CanClaim);
            }
            finally { GameTime.Clock = previous; }
        }

        [Test]
        public void DailyFeaturesShareResetAndExplicitTodayHasPriority()
        {
            var previous = GameTime.Clock;
            var random = UnityEngine.Random.state;
            var host = new GameObject("Clock wheel", typeof(RectTransform));
            var config = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            try
            {
                GameTime.Clock = new GameClock(() => BeforeReset, () => 0d, 420, 5);
                var fixedDay = new DateTime(2026, 10, 12);
                var injectedBoard = new DailyTaskService(Tasks(), 1, today: () => fixedDay);
                var injectedLogin = new DailyLoginService(LoginDays(), today: () => fixedDay);
                var login = new DailyLoginService(LoginDays());
                var board = new DailyTaskService(Tasks(), 1);
                Assert.IsTrue(login.Claim(0, out _));
                Assert.IsTrue(injectedLogin.Claim(0, out _));
                Assert.IsTrue(board.AddProgress("steps"));
                var wheel = RuntimeAllocationTests.CreateWheel(host, config, 1,
                    new TaskReward { Key = "coin", Amount = 4 });
                config.ResetFreeSpinsDaily = true;
                wheel.RebuildSlots();
                int total = 0;
                wheel.RewardsReady += (_, rewards) => total += rewards[0].Amount;
                wheel.Spin();
                host.SetActive(false);
                Assert.AreEqual(4, total);
                Assert.AreEqual(0, wheel.RemainingFreeSpins);
                Assert.AreEqual("20270131", board.DayKey);
                GameTime.Clock.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(new DateTime(2027, 2, 1), GameTime.Today);
                Assert.AreEqual(1, wheel.RemainingFreeSpins);
                Assert.IsTrue(login.CanClaim);
                Assert.AreEqual("20270201", board.DayKey);
                Assert.AreEqual(0, board.GetProgress("walk"));
                Assert.AreEqual("20261012", injectedBoard.DayKey);
                Assert.IsFalse(injectedLogin.CanClaim);
                fixedDay = fixedDay.AddDays(1);
                Assert.IsTrue(injectedLogin.CanClaim);
                Assert.IsTrue(injectedBoard.RefreshDay());
            }
            finally
            {
                GameTime.Clock = previous;
                UnityEngine.Random.state = random;
                RuntimeAllocationTests.DestroyWheel(host, config);
            }
        }

        [Test]
        public void StatsApplyFlatPercentAndMultiplierBeforeClamping()
        {
            var stats = new StatService();
            stats.Define("attack", 100f, 0f, 250f);
            string changedKey = null;
            float changedValue = 0;
            stats.Changed += (key, value) => { changedKey = key; changedValue = value; };
            int multiplier = stats.Multiply("attack", 1.5f, "aura");
            stats.AddPercent("attack", 20f, "gear");
            stats.AddFlat("attack", 10f, "gear");
            Assert.AreEqual(198f, stats.Get("attack"), 0.001f);
            Assert.AreEqual("attack", changedKey);
            Assert.AreEqual(198f, changedValue, 0.001f);
            stats.SetBase("attack", 200f);
            Assert.AreEqual(250f, stats.Get("attack"));
            Assert.IsTrue(stats.Remove(multiplier));
            Assert.IsFalse(stats.Remove(multiplier));
            Assert.AreEqual(2, stats.ClearSource("gear"));
            Assert.AreEqual(0, stats.ClearSource("gear"));
            Assert.AreEqual(200f, stats.Get("attack"));
            stats.AddFlat("attack", -300f);
            Assert.AreEqual(0f, stats.Get("attack"));
        }

        [Test]
        public void TimedStatExpiryDoesNotRemovePermanentModifiersOrReuseOldHandles()
        {
            var stats = new StatService();
            stats.Define("speed", 10f);
            stats.AddFlat("speed", 5f, "gear");
            int temporary = stats.Multiply("speed", 2f, "boost", 1f);
            stats.Tick(0.75f);
            Assert.AreEqual(30f, stats.Get("speed"));
            stats.Tick(0.25f);
            Assert.AreEqual(15f, stats.Get("speed"));
            int next = stats.AddFlat("speed", 3f, "boost", 1f);
            Assert.IsFalse(stats.Remove(temporary));
            Assert.AreEqual(18f, stats.Get("speed"));
            Assert.IsTrue(stats.Remove(next));
            Assert.Throws<ArgumentOutOfRangeException>(() => stats.SetBase("speed", float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => stats.AddPercent("speed", float.NaN));
            Assert.AreEqual(15f, stats.Get("speed"));
        }

        [Test]
        public void TimedModifiersAndClockChecksReuseStorageAfterWarmup()
        {
            var stats = new StatService();
            stats.Define("speed", 10f);
            var clock = new GameClock(() => BeforeReset, () => 0d, 420, 5);
            int changes = 0;
            stats.Changed += (_, value) => changes++;
            bool Cycle()
            {
                stats.AddFlat("speed", 2f, "boost", 1f);
                stats.Tick(0.5f);
                bool active = stats.Get("speed") == 12f;
                stats.Tick(0.5f);
                return active && stats.Get("speed") == 10f && clock.DayKey == 20270131;
            }
            Assert.IsTrue(Cycle());
            int count = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
                if (Cycle()) count++;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(1000, count);
            Assert.AreEqual(2002, changes);
            Assert.AreEqual(0, bytes);
        }

        private static ConditionRule Group(ConditionSet set) =>
            new ConditionRule { Source = ConditionSource.Group, Group = set };

        [Test]
        public void NestedConditionsUseLiveValuesAndAllocateNothingAfterWarmup()
        {
            var all = ScriptableObject.CreateInstance<ConditionSet>();
            var any = ScriptableObject.CreateInstance<ConditionSet>();
            var not = ScriptableObject.CreateInstance<ConditionSet>();
            var key = "test.conditions." + Guid.NewGuid().ToString("N");
            try
            {
                var inventory = new InventoryService(key, 2, new Dictionary<string, int> { { "coin", 10 } });
                var stats = new StatService();
                stats.Define("level", 4);
                var context = new ConditionContext { Inventory = inventory, Stats = stats };
                context.Set("stage", 2);
                context.Set("blocked", 0);
                any.Mode = ConditionMode.Any;
                any.Rules.Add(new ConditionRule { Source = ConditionSource.Stat, Key = "level",
                    Comparison = ConditionComparison.AtLeast, Value = 5 });
                any.Rules.Add(new ConditionRule { Source = ConditionSource.Item, Key = "coin",
                    Comparison = ConditionComparison.AtLeast, Value = 3 });
                not.Mode = ConditionMode.Not;
                not.Rules.Add(new ConditionRule { Source = ConditionSource.Value, Key = "blocked",
                    Comparison = ConditionComparison.Equal, Value = 1 });
                all.Mode = ConditionMode.All;
                all.Rules.Add(Group(any));
                all.Rules.Add(Group(not));
                all.Rules.Add(new ConditionRule { Source = ConditionSource.Value, Key = "stage",
                    Comparison = ConditionComparison.Below, Value = 3 });
                Assert.IsFalse(all.Evaluate(context));
                Assert.IsTrue(inventory.TryAdd("coin", 3));
                Assert.IsTrue(all.Evaluate(context));
                int count = 0;
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++)
                    if (all.Evaluate(context)) count++;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.AreEqual(1000, count);
                Assert.AreEqual(0, bytes);
                Assert.IsTrue(inventory.TrySpend("coin", 1));
                Assert.IsFalse(all.Evaluate(context));
                stats.SetBase("level", 5);
                Assert.IsTrue(all.Evaluate(context));
                context.Set("blocked", 1);
                Assert.IsFalse(all.Evaluate(context));
            }
            finally
            {
                Object.DestroyImmediate(all);
                Object.DestroyImmediate(any);
                Object.DestroyImmediate(not);
                PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void MissingValuesAndCyclesNeverPassNegation()
        {
            var first = ScriptableObject.CreateInstance<ConditionSet>();
            var second = ScriptableObject.CreateInstance<ConditionSet>();
            try
            {
                var context = new ConditionContext();
                first.Mode = ConditionMode.Not;
                first.Rules.Add(new ConditionRule { Source = ConditionSource.Value, Key = "missing",
                    Comparison = ConditionComparison.Equal, Value = 1 });
                Assert.IsFalse(first.Evaluate(context));
                first.Rules.Clear();
                first.Rules.Add(Group(second));
                second.Mode = ConditionMode.All;
                second.Rules.Add(Group(first));
                Assert.IsFalse(first.Evaluate(context));
                Assert.IsFalse(second.Evaluate(context));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        private static FieldInfo Field(object component, string name)
        {
            var field = component.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, name);
            return field;
        }

        private static UnityEvent Event(object component, string name) =>
            (UnityEvent)Field(component, name).GetValue(component);

        [UnityTest]
        public IEnumerator GameTimeControllerNotifiesOnlyOnForwardResetBoundaries()
        {
            var previous = GameTime.Clock;
            float scale = Time.timeScale;
            float speed = GameTime.Speed;
            bool paused = GameTime.IsPaused;
            var host = new GameObject("Calendar events");
            host.SetActive(false);
            try
            {
                var controller = host.AddComponent<GameTimeController>();
                Field(controller, "offlineKey").SetValue(controller, string.Empty);
                int days = 0, weeks = 0, months = 0;
                Event(controller, "onNewDay").AddListener(() => days++);
                Event(controller, "onNewWeek").AddListener(() => weeks++);
                Event(controller, "onNewMonth").AddListener(() => months++);
                host.SetActive(true);
                var clock = new GameClock(() => BeforeReset, () => 0d, 420, 5);
                GameTime.Clock = clock;
                Field(controller, "observed").SetValue(controller, clock.Today);
                var nextCheck = Field(controller, "nextCheck");
                void Poll()
                {
                    nextCheck.SetValue(controller, 0f);
                    controller.SendMessage("Update");
                }

                controller.Pause();
                yield return null;
                Assert.AreEqual(0, days);
                clock.Advance(TimeSpan.FromSeconds(1));
                Poll();
                Poll();
                Assert.AreEqual(1, days);
                Assert.AreEqual(1, weeks);
                Assert.AreEqual(1, months);
                clock.Advance(TimeSpan.FromDays(-1));
                Poll();
                clock.Advance(TimeSpan.FromDays(1));
                Poll();
                Assert.AreEqual(1, days);
                clock.Advance(TimeSpan.FromDays(1));
                Poll();
                Assert.AreEqual(2, days);
                Assert.AreEqual(1, weeks);
                Assert.AreEqual(1, months);
            }
            finally
            {
                Object.DestroyImmediate(host);
                GameTime.Clock = previous;
                GameTime.Resume();
                GameTime.Speed = speed;
                if (paused) GameTime.Pause();
                Time.timeScale = scale;
            }
        }

        [UnityTest]
        public IEnumerator StatBlockDrivesTweenSpeedAndScanHealthAcrossEnableCycles()
        {
            var host = new GameObject("Stat bindings");
            host.SetActive(false);
            try
            {
                var backend = host.AddComponent<TweenMovement>();
                var controller = host.AddComponent<MovementController>();
                Assert.IsTrue(controller.SetSystem(backend));
                var target = host.AddComponent<ScanTarget>();
                var block = host.AddComponent<StatBlock>();
                Field(block, "definitions").SetValue(block, new[]
                {
                    new StatDefinition { Key = "speed", Base = 10f, Max = 50f },
                    new StatDefinition { Key = "hp", Base = 75f, Max = 150f }
                });
                Field(block, "movement").SetValue(block, controller);
                Field(block, "target").SetValue(block, target);
                host.SetActive(true);
                Assert.AreSame(backend, controller.ActiveSystem);
                Assert.AreEqual(1f, controller.SpeedMultiplier);
                Assert.AreEqual(0.75f, target.HealthFraction);
                Assert.IsTrue(controller.MoveTo(Vector3.right));
                int boost = block.Stats.AddPercent("speed", 50f);
                Assert.AreEqual(1.5f, controller.SpeedMultiplier);
                block.SetBase("hp", 125f);
                Assert.AreEqual(1f, target.HealthFraction);
                double deadline = Time.realtimeSinceStartupAsDouble + 3;
                while (controller.Status != MovementStatus.Arrived && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Assert.AreEqual(MovementStatus.Arrived, controller.Status);
                Assert.IsTrue(block.Stats.Remove(boost));
                Assert.AreEqual(1f, controller.SpeedMultiplier);
                block.enabled = false;
                block.SetBase("speed", 20f);
                block.SetBase("hp", 25f);
                Assert.AreEqual(1f, controller.SpeedMultiplier);
                Assert.AreEqual(1f, target.HealthFraction);
                block.enabled = true;
                Assert.AreEqual(2f, controller.SpeedMultiplier);
                Assert.AreEqual(0.25f, target.HealthFraction);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator ConditionGateFindsLocalStatsAndOnlyNotifiesOnTransitions()
        {
            var host = new GameObject("Condition gate");
            host.SetActive(false);
            var conditions = ScriptableObject.CreateInstance<ConditionSet>();
            try
            {
                var block = host.AddComponent<StatBlock>();
                var gate = host.AddComponent<ConditionGate>();
                conditions.Mode = ConditionMode.All;
                conditions.Rules.Add(new ConditionRule
                {
                    Source = ConditionSource.Stat, Key = "speed", Comparison = ConditionComparison.AtLeast, Value = 15
                });
                Field(gate, "conditions").SetValue(gate, conditions);
                Field(gate, "interval").SetValue(gate, 0f);
                int passed = 0, failed = 0;
                Event(gate, "onPassed").AddListener(() => passed++);
                Event(gate, "onFailed").AddListener(() => failed++);
                host.SetActive(true);
                yield return null;
                gate.Refresh();
                Assert.AreSame(block.Stats, gate.Context.Stats);
                Assert.IsFalse(gate.IsOpen);
                Assert.AreEqual(1, failed);
                Assert.AreEqual(0, passed);
                block.SetBase("speed", 15f);
                gate.Refresh();
                gate.Refresh();
                Assert.IsTrue(gate.IsOpen);
                Assert.AreEqual(1, passed);
                Assert.AreEqual(1, failed);
                block.SetBase("speed", 14f);
                gate.Refresh();
                gate.Refresh();
                Assert.IsFalse(gate.IsOpen);
                Assert.AreEqual(1, passed);
                Assert.AreEqual(2, failed);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(conditions);
            }
        }

#if UNITY_EDITOR
        [Test]
        public void SerializedGameSystemFieldsHaveVietnameseTooltips()
        {
            var types = new[]
            {
                typeof(GameTimeController), typeof(StatBlock), typeof(StatDefinition), typeof(ConditionGate),
                typeof(ConditionSet), typeof(ConditionRule),
                typeof(GameSystemsPlayground)
            };
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var type in types)
            {
                foreach (var field in type.GetFields(fields))
                {
                    if (field.IsInitOnly || field.IsDefined(typeof(NonSerializedAttribute))) continue;
                    if (!field.IsPublic && !field.IsDefined(typeof(SerializeField)) &&
                        !field.IsDefined(typeof(SerializeReference))) continue;
                    var name = type.Name + "." + field.Name;
                    var tooltip = field.GetCustomAttribute<TooltipAttribute>();
                    Assert.IsNotNull(tooltip, name);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(tooltip.tooltip), name);
                    StringAssert.IsMatch("[ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯưẠ-ỹ]", tooltip.tooltip, name);
                }
            }
        }
#endif
    }

#if UNITY_EDITOR
    public sealed class GameSystemsPlaygroundTests
    {
        private const string ScenePath = "Assets/FrameWork/SceneExample/Game Systems Playground.unity";
        private Scene scene;
        private GameClock previous;
        private float speed, scale;
        private bool paused;

        [UnityTearDown]
        public IEnumerator UnloadPlayground()
        {
            if (previous == null) yield break;
            try
            {
                if (scene.IsValid() && scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
            finally
            {
                GameTime.Clock = previous;
                GameTime.Resume();
                GameTime.Speed = speed;
                if (paused) GameTime.Pause();
                Time.timeScale = scale;
                previous = null;
            }
        }

        [UnityTest]
        public IEnumerator LevelGearBuffAndNextDayUnlockUntilRestart()
        {
            Assert.IsFalse(SceneManager.GetSceneByPath(ScenePath).isLoaded);
            previous = GameTime.Clock;
            scale = Time.timeScale;
            speed = GameTime.Speed;
            paused = GameTime.IsPaused;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            scene = SceneManager.GetSceneByPath(ScenePath);
            Assert.IsTrue(scene.isLoaded);
            yield return null;
            GameSystemsPlayground demo = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                demo = root.GetComponentInChildren<GameSystemsPlayground>();
                if (demo != null) break;
            }
            Assert.IsNotNull(demo);
            Assert.IsFalse(demo.Unlocked);
            Assert.AreEqual(10f, demo.Speed, 0.001f);
            demo.LevelUp();
            demo.Equip();
            demo.Buff();
            demo.NextDay();
            yield return null;
            Assert.AreEqual(18f, demo.Speed, 0.001f);
            Assert.IsTrue(demo.Unlocked);
            demo.RestartDemo();
            yield return null;
            Assert.AreEqual(10f, demo.Speed, 0.001f);
            Assert.IsFalse(demo.Unlocked);
        }
    }
#endif
}

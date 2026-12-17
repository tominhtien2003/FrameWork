using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Unity.Profiling;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public class RuntimeAllocationTests
    {
        internal sealed class AllocationProbe : IDisposable
        {
            private ProfilerRecorder recorder;
            private readonly long before;
            private readonly bool countEvents, countBytes;

            public AllocationProbe()
            {
                recorder = new ProfilerRecorder(ProfilerCategory.Memory, "GC.Alloc", 16,
                    ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
                long start = GC.GetAllocatedBytesForCurrentThread();
                if (recorder.Valid) recorder.Start();
                GC.KeepAlive(new byte[1024]);
                countEvents = recorder.Valid && recorder.Count > 0;
                countBytes = GC.GetAllocatedBytesForCurrentThread() - start >= 1024;
                // Làm nóng cả đường đọc kết quả trước khi đo để tách chi phí JIT của probe.
                Verify(true);
                if (countEvents)
                {
                    recorder.Reset();
                    recorder.Start();
                }
                before = GC.GetAllocatedBytesForCurrentThread();
            }

            public void Verify() => Verify(false);

            private void Verify(bool warmup)
            {
                int events = countEvents ? recorder.Count : -1;
                long bytes = countBytes ? GC.GetAllocatedBytesForCurrentThread() - before : -1;
                if (warmup) return;
                if (!countBytes && !countEvents) Assert.Inconclusive("GC positive control unavailable");
                if (countBytes) Assert.AreEqual(0L, bytes, "Managed bytes");
                if (countEvents) Assert.AreEqual(0, events, "GC.Alloc events");
            }

            public void Dispose() => recorder.Dispose();
        }

        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [Test]
        public void ProbeDetectsIntentionalAllocationAfterReset()
        {
            using var probe = new AllocationProbe();
            GC.KeepAlive(new byte[1024]);
            try { probe.Verify(); }
            catch (AssertionException) { return; }
            Assert.Fail("The allocation probe missed a known allocation.");
        }

        [Test]
        public void DailyChecksAndBadgeChangesReuseStorage()
        {
            var today = new DateTime(2026, 12, 13);
            var task = new TaskDefinition { Id = "test", ProgressKey = "test" };
            var board = new DailyTaskService(new[] { task }, 1, today: () => today);
            using var badges = new BadgeService(new[] { "Test" });
            int calls = 0;
            using var listener = badges.Subscribe("Test", _ => calls++, false);
            void Change()
            {
                board.RefreshDay();
                badges.Set("Test", true);
                badges.Set("Test", false);
            }
            Change();
            using var probe = new AllocationProbe();
            for (int i = 0; i < 1000; i++) Change();
            probe.Verify();
            Assert.AreEqual(2002, calls);
            today = today.AddDays(1);
            Assert.IsTrue(board.RefreshDay());
            Assert.AreEqual("20261214", board.DayKey);
        }

        [Test]
        public void TaskProgressDoesNotAllocateAndSavedCopiesStayIndependent()
        {
            var task = new TaskDefinition { Id = "test", ProgressKey = "steps", Target = 2000 };
            var today = new DateTime(2026, 12, 13);
            var board = new DailyTaskService(new[] { task }, 1, today: () => today);
            Assert.IsFalse(board.AddProgress("unknown"));
            Assert.IsTrue(board.AddProgress("steps"));
            var snapshot = board.CaptureState();
            using var probe = new AllocationProbe();
            for (int i = 0; i < 1000; i++) board.AddProgress("steps");
            probe.Verify();
            Assert.AreEqual(1, snapshot.Progress[0].Amount);
            Assert.AreEqual(1001, board.CaptureState().Progress[0].Amount);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator QueueCancelsOnlyThePendingBatch()
        {
            using var queue = new CommandQueue();
            int value = 0;
            queue.Enqueue(() =>
            {
                queue.Enqueue(() => { value += 100; });
                queue.Enqueue(() => { value += 100; });
                queue.ClearPending();
                queue.Enqueue(() => { value += 1; });
            });
            for (int frame = 0; frame < 10 && queue.IsRunning; frame++) yield return null;
            Assert.IsFalse(queue.IsRunning);
            Assert.AreEqual(1, value);
            Assert.AreEqual(0, queue.PendingCount);
        }

        [Test]
        public void BadgeCallbackCanUnsubscribeAndQueueAnotherChange()
        {
            using var badges = new BadgeService(new[] { "Test" });
            int calls = 0;
            IDisposable later = null;
            using var listener = badges.Subscribe("Test", _ =>
            {
                calls++;
                later.Dispose();
                badges.Set("Test", false);
            }, false);
            later = badges.Subscribe("Test", _ => calls += 100, false);
            badges.Set("Test", true);
            Assert.AreEqual(2, calls);
        }

        [Test]
        public void FeedbackReplaysEventsInOrderWithoutAllocating()
        {
            var go = new GameObject();
            try
            {
                var feedback = go.AddComponent<Feedback>();
                var first = new FeedbackEntry { Type = FeedbackType.Event };
                var second = new FeedbackEntry { Type = FeedbackType.Event };
                int order = 0;
                first.Action.AddListener(() => order = 1);
                second.Action.AddListener(() => order *= 2);
                Set(feedback, "entries", new List<FeedbackEntry> { first, second });
                Assert.IsTrue(feedback.TryPlay());
                Assert.AreEqual(2, order);
                using var probe = new AllocationProbe();
                for (int i = 0; i < 1000; i++) feedback.Play();
                probe.Verify();
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TweenPrepareReusesTracks()
        {
            var go = new GameObject();
            try
            {
                var tween = go.AddComponent<TweenAnimator>();
                Set(tween, "tracks", new List<TransformTweenTrack> { new TransformTweenTrack() });
                Assert.IsTrue(tween.Prepare());
                using var probe = new AllocationProbe();
                for (int i = 0; i < 1000; i++) tween.Prepare();
                probe.Verify();
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ReturningDuringOnGetRejectsTheLeaseAndKeepsTheSlotReusable()
        {
            var host = new GameObject("Self-return");
            try
            {
                var prefab = new GameObject("item").AddComponent<ReturnOnceOnGetItem>();
                prefab.transform.SetParent(host.transform);
                var pool = new ComponentPool<ReturnOnceOnGetItem>(prefab, host.transform, 1, 1);
                Assert.IsFalse(pool.TryGet(out var rejected));
                Assert.IsNull(rejected);
                Assert.AreEqual(0, pool.CountActive);
                Assert.IsTrue(pool.TryGet(out var accepted));
                Assert.IsTrue(pool.IsActive(accepted));
                accepted.ReturnToPool();
                Assert.AreEqual(0, pool.CountActive);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void CameraCacheReappliesAfterProjectionOrAspectChangesAndRestoresOriginal()
        {
            var host = new GameObject("Fitted camera");
            try
            {
                var camera = host.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                camera.aspect = 0.28125f;
                var fitter = host.AddComponent<CameraAspectFitter>();
                Assert.AreEqual(10f, camera.orthographicSize, 0.001f);
                camera.orthographicSize = 3f;
                fitter.Apply();
                Assert.AreEqual(10f, camera.orthographicSize, 0.001f);
                camera.aspect = 0.1875f;
                fitter.Apply();
                Assert.AreEqual(15f, camera.orthographicSize, 0.001f);
                fitter.enabled = false;
                Assert.AreEqual(5f, camera.orthographicSize, 0.001f);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(32)]
        [TestCase(256)]
        [TestCase(1000)]
        public void WarmPoolBurstsReuseEverySlot(int capacity)
        {
            const int rounds = 20;
            var host = new GameObject("pool benchmark");
            try
            {
                var prefab = new GameObject("item").AddComponent<ItemWheelLuckyView>();
                prefab.transform.SetParent(host.transform);
                var pool = new ComponentPool<ItemWheelLuckyView>(prefab, host.transform, capacity, capacity);
                int Burst()
                {
                    int acquired = 0;
                    for (int i = 0; i < capacity; i++)
                        if (pool.TryGet(out var item) && pool.IsActive(item)) acquired++;
                    pool.ReturnAll();
                    return acquired;
                }

                Assert.AreEqual(capacity, Burst());
                int count = 0;
                var stopwatch = new System.Diagnostics.Stopwatch();
                using var probe = new AllocationProbe();
                stopwatch.Start();
                for (int i = 0; i < rounds; i++) count += Burst();
                stopwatch.Stop();
                probe.Verify();
                Debug.Log($"POOL {capacity} x {rounds}, {stopwatch.Elapsed.TotalMilliseconds:F3} ms total");
                Assert.AreEqual(capacity * rounds, count);
                Assert.AreEqual(0, pool.CountActive);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator BotRegistersWhenDefaultManagerAppearsLater()
        {
            Assert.IsTrue(BotTickManager.Default == null, "Run in an empty scene.");
            var host = new GameObject("Late manager");
            try
            {
                var bot = host.AddComponent<TickProbeBrain>();
                yield return null;
                Assert.AreEqual(0, bot.ThinkCount);
                var manager = host.AddComponent<BotTickManager>();
                for (int i = 0; i < 5 && bot.ThinkCount == 0; i++) yield return null;
                Assert.AreEqual(1, manager.BotCount);
                Assert.Greater(bot.ThinkCount, 0);
                bot.enabled = false;
                Assert.AreEqual(0, manager.BotCount);
            }
            finally { Object.DestroyImmediate(host); }
        }

        internal static void DestroyWheel(GameObject go, LuckyWheelConfig config)
        {
            Object.DestroyImmediate(go);
            PlayerPrefs.DeleteKey(config.SaveKey + ".used");
            PlayerPrefs.DeleteKey(config.SaveKey + ".day");
            PlayerPrefs.DeleteKey(config.SaveKey + ".pending");
            PlayerPrefs.DeleteKey(config.SaveKey + ".sequence");
            Object.DestroyImmediate(config);
        }

        internal static PopupWheelLuckySimple CreateWheel(GameObject go, LuckyWheelConfig config, int freeSpins, TaskReward reward)
        {
            go.SetActive(false);
            config.SaveKey = Guid.NewGuid().ToString();
            config.FreeSpins = freeSpins;
            config.ResetFreeSpinsDaily = false;
            config.HasAds = true;
            config.Slots.Add(new LuckyWheelSlot { Rewards = new List<TaskReward> { reward } });
            var wheel = go.AddComponent<PopupWheelLuckySimple>();
            var root = new GameObject("root", typeof(RectTransform)).GetComponent<RectTransform>();
            var pointer = new GameObject("pointer", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(go.transform, false);
            pointer.SetParent(go.transform, false);
            pointer.localPosition = Vector3.up;
            Set(wheel, "config", config);
            Set(wheel, "wheelRoot", root);
            Set(wheel, "pointerRoot", pointer);
            Set(wheel, "spinButton", go.AddComponent<Button>());
            wheel.RebuildSlots();
            go.SetActive(true);
            return wheel;
        }

        [TestCase(0)]
        [TestCase(1)]
        public void WheelRequiresOneRewardReceiverBeforeSpendingOrRequestingAds(int freeSpins)
        {
            var go = new GameObject("wheel", typeof(RectTransform));
            var config = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            var random = UnityEngine.Random.state;
            try
            {
                var wheel = CreateWheel(go, config, freeSpins, new TaskReward { Key = "coin", Amount = 7 });
                int requests = 0, amount = 0;
                wheel.AdRequested += id => { requests++; wheel.ResolveAd(id, true); };
                void Receive(int index, ReadOnlySpan<WheelReward> rewards) => amount += rewards[0].Amount;
                void AssertBlocked()
                {
                    Assert.IsFalse(wheel.CanStartSpin);
                    wheel.Spin();
                    Assert.IsFalse(wheel.IsBusy);
                    Assert.AreEqual(-1, wheel.LastResultIndex);
                    Assert.AreEqual(freeSpins, wheel.RemainingFreeSpins);
                    Assert.AreEqual(0, requests);
                    Assert.AreEqual(0, amount);
                }

                AssertBlocked();
                wheel.RewardsReady += Receive;
                wheel.RewardsReady += Receive;
                AssertBlocked();
                wheel.RewardsReady -= Receive;
                wheel.RewardsClaimed += (_, rewards) => amount += rewards[0].Amount;
                AssertBlocked();
                wheel.RewardsReady -= Receive;
                Assert.IsTrue(wheel.CanStartSpin);
                wheel.Spin();
                Assert.AreEqual(0, wheel.RemainingFreeSpins);
                Assert.AreEqual(freeSpins == 0 ? 1 : 0, requests);
                go.SetActive(false);
                Assert.AreEqual(7, amount);
            }
            finally
            {
                DestroyWheel(go, config);
                UnityEngine.Random.state = random;
            }
        }

        [Test]
        public void WheelFailureRetainsOriginalPendingRewardUntilAcknowledged()
        {
            var go = new GameObject("wheel", typeof(RectTransform));
            var config = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            var random = UnityEngine.Random.state;
            try
            {
                var reward = new TaskReward { Key = "coin", Amount = 7 };
                var wheel = CreateWheel(go, config, 2, reward);
                int observed = 0;
                wheel.RewardsReady += (_, rewards) =>
                {
                    observed = rewards[0].Amount;
                    throw new InvalidOperationException("wallet unavailable");
                };
                wheel.Spin();
                int id = wheel.Pending.Id;
                reward.Amount = 99;
                UnityEngine.TestTools.LogAssert.Expect(LogType.Exception,
                    new System.Text.RegularExpressions.Regex("InvalidOperationException: wallet unavailable"));
                go.SetActive(false);
                go.SetActive(true);
                wheel.RebuildSlots();
                Assert.AreEqual(7, observed);
                Assert.AreEqual(id, wheel.Pending.Id);
                Assert.AreEqual(7, wheel.Pending.Rewards[0].Amount);
                Assert.IsFalse(wheel.CanStartSpin);
                wheel.Spin();
                Assert.AreEqual(1, wheel.RemainingFreeSpins);
                Assert.IsTrue(wheel.Acknowledge(id));
                Assert.IsNull(wheel.Pending);
                Assert.IsTrue(wheel.CanStartSpin);
            }
            finally
            {
                DestroyWheel(go, config);
                UnityEngine.Random.state = random;
            }
        }

        [Test]
        public void WheelRejectsStaleAdsAndPreservesRewardUntilDisable()
        {
            var go = new GameObject("wheel", typeof(RectTransform));
            var config = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            var random = UnityEngine.Random.state;
            try
            {
                var reward = new TaskReward { Key = "coin", Amount = 7 };
                var wheel = CreateWheel(go, config, 0, reward);
                wheel.Spin();
                Assert.IsFalse(wheel.IsBusy);
                int id = 0, amount = 0;
                wheel.AdRequested += request => id = request;
                wheel.RewardsReady += (_, rewards) => amount += rewards[0].Amount;
                wheel.Spin();
                int canceled = id;
                wheel.ResolveAd(id, false);
                wheel.Spin();
                wheel.ResolveAd(canceled, true);
                Assert.AreEqual(-1, wheel.LastResultIndex);
                wheel.ResolveAd(id, true);
                Assert.AreEqual(0, wheel.LastResultIndex);
                var complete = (Action)Delegate.CreateDelegate(typeof(Action), wheel, "CompleteSpin");
                complete();
                amount = 0;
                using var probe = new AllocationProbe();
                for (int i = 0; i < 1000; i++)
                {
                    wheel.Spin();
                    wheel.ResolveAd(id, true);
                    complete();
                }
                probe.Verify();
                Assert.AreEqual(7000, amount);
                amount = 0;
                wheel.Spin();
                wheel.ResolveAd(id, true);
                reward.Amount = 99;
                go.SetActive(false);
                Assert.AreEqual(7, amount);
            }
            finally
            {
                DestroyWheel(go, config);
                UnityEngine.Random.state = random;
            }
        }
    }
}

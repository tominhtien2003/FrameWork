using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace FrameWork.Tests
{
    public sealed class RoadmapPhase1Tests
    {
        [TestCase(10), TestCase(100), TestCase(1000)]
        public void InventorySnapshotRoundTrip(int size)
        {
            string key = Guid.NewGuid().ToString("N");
            try
            {
                var limits = new Dictionary<string, int>();
                var items = new TaskReward[size];
                for (int i = 0; i < size; i++)
                {
                    limits[i.ToString()] = 20;
                    items[i] = new TaskReward { Key = i.ToString(), Amount = 1 };
                }
                var inventory = new InventoryService(key, size, limits);
                using var rewards = new RewardService(inventory);
                Assert.AreEqual(GrantResult.Applied, rewards.TryGrant("test",
                    new PendingReward { Id = 1, Source = "test", Rewards = items }));
                inventory.TryAdd("0", 1);
                var check = GC.GetAllocatedBytesForCurrentThread();
                GC.KeepAlive(new byte[1024]);
                bool canMeasure = GC.GetAllocatedBytesForCurrentThread() > check;
                var watch = Stopwatch.StartNew();
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int n = 0; n < 10; n++) inventory.TryAdd("0", 1);
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                watch.Stop();
                Debug.Log($"Inventory {size} x10: {watch.Elapsed.TotalMilliseconds:F2} ms, {bytes} B, counter active={canMeasure}");
                Assert.AreEqual(12, new InventoryService(key, size, limits).GetAmount("0"));
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }

        [Test]
        public void StoppingOneShakePreservesOtherAxes()
        {
            var go = new GameObject("shake");
            var a = CameraShake.Play(go.transform, 10, Vector3.right);
            var b = CameraShake.Play(go.transform, 10, Vector3.up);
            try
            {
                typeof(CameraShake).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                var offset = go.transform.localPosition;
                a.Stop();
                Assert.AreEqual(offset.y, go.transform.localPosition.y);
                Assert.AreEqual(0, go.transform.localPosition.x, 0.00001);
            }
            finally { a.Stop(); b.Stop(); Object.DestroyImmediate(go); }
        }

        [UnityTest]
        public IEnumerator CannotWaitForOwnQueue()
        {
            using var queue = new CommandQueue();
            var task = queue.Enqueue(token => queue.WhenIdleAsync());
            var awaiter = task.GetAwaiter();
            for (int i = 0; i < 60 && !awaiter.IsCompleted; i++) yield return null;
            Assert.IsTrue(awaiter.IsCompleted);
            Assert.Throws<InvalidOperationException>(() => awaiter.GetResult());
        }

        public class Probe : MonoBehaviour, IGameService
        {
            public int Starts, Releases;
            public void Init() { }
            public void StartService() => Starts++;
            public void Release() => Releases++;
        }

        public sealed class RemovedProbe : Probe { }

        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [Test]
        public void DestroyedServiceFaultsStartAndRollsBackOnlyLiveDependencies()
        {
            var host = new GameObject("Bootstrap");
            host.SetActive(false);
            try
            {
                var bootstrap = host.AddComponent<GameBootstrap>();
                var dependency = host.AddComponent<Probe>();
                var removed = host.AddComponent<RemovedProbe>();
                Set(bootstrap, "services", new List<MonoBehaviour> { dependency, removed });
                bootstrap.Initialize();
                Object.DestroyImmediate(removed);
                Assert.Throws<InvalidOperationException>(bootstrap.StartServices);
                Assert.AreEqual(BootstrapState.Faulted, bootstrap.State);
                Assert.AreEqual(0, removed.Starts);
                Assert.AreEqual(0, removed.Releases);
                Assert.AreEqual(1, dependency.Releases);
                Assert.IsFalse(bootstrap.TryGet<Probe>(out _));
                bootstrap.Release();
                Assert.AreEqual(1, dependency.Releases);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void SecondsRejectsValuesOutsideTimeSpanBeforeScheduling()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                var result = AsyncWait.Seconds(float.MaxValue).GetAwaiter();
                Assert.IsTrue(result.IsCompleted, "Invalid duration was scheduled instead of rejected.");
                result.GetResult();
            });
        }

        [Test]
        public void IntegerPriorityWinsEvenWhenFloatScoresCollide()
        {
            var host = new GameObject("Scanner");
            try
            {
                var scanner = new GameObject("Observer").AddComponent<TargetScanner>();
                scanner.transform.SetParent(host.transform, false);
                ScanTarget Target(float distance, int priority)
                {
                    var target = new GameObject("Target").AddComponent<ScanTarget>();
                    target.transform.SetParent(host.transform, false);
                    target.transform.localPosition = Vector3.right * distance;
                    target.Priority = priority;
                    target.gameObject.AddComponent<BoxCollider>();
                    return target;
                }
                var near = Target(2f, 16777216);
                var far = Target(5f, 16777217);
                Physics.SyncTransforms();
                Assert.IsTrue(scanner.TryFindBest(TargetScanner.HighestPriority, out var hit));
                Assert.AreSame(far, hit.Marker);
                near.Priority = far.Priority;
                Assert.IsTrue(scanner.TryFindBest(TargetScanner.HighestPriority, out hit));
                Assert.AreSame(near, hit.Marker);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void DisabledCanvasCannotConsumeFloatingTextCapacity()
        {
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            host.SetActive(false);
            try
            {
                var canvas = host.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var manager = host.AddComponent<FloatingTextManager>();
                var template = new GameObject("Template", typeof(RectTransform));
                template.transform.SetParent(host.transform, false);
                template.SetActive(false);
                Set(manager, "prefab", template.AddComponent<FloatingTextView>());
                Set(manager, "capacity", 1);
                host.SetActive(true);
                canvas.enabled = false;
                Assert.IsFalse(manager.ShowScreen("1", Vector2.zero));
                Assert.AreEqual(0, manager.ActiveCount);
                canvas.enabled = true;
                Assert.IsTrue(manager.ShowScreen("2", Vector2.zero));
                Assert.AreEqual(1, manager.ActiveCount);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator TimerReplacementSurvivesThrowAndStaleHandle()
        {
            int cancelledCalls = 0, replacements = 0, created = -1, fired = -1;
            bool cancelled = false, staleCancelled = false;
            TimerHandle replacement = default;
            var victim = TimerService.Start(60, () => cancelledCalls++, true);
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: timer probe"));
            var trigger = TimerService.Start(0, () =>
            {
                created = Time.frameCount;
                cancelled = victim.Cancel();
                replacement = TimerService.Start(0, () => { fired = Time.frameCount; replacements++; }, true);
                staleCancelled = victim.Cancel();
                throw new InvalidOperationException("timer probe");
            }, true);
            try
            {
                for (int frame = 0; frame < 6; frame++) yield return null;
                Assert.IsTrue(cancelled);
                Assert.IsFalse(staleCancelled);
                Assert.AreEqual(0, cancelledCalls);
                Assert.AreEqual(1, replacements);
                Assert.Greater(fired, created);
                Assert.IsFalse(trigger.IsActive);
                Assert.IsFalse(replacement.IsActive);
            }
            finally { trigger.Cancel(); victim.Cancel(); replacement.Cancel(); }
        }

        [UnityTest]
        public IEnumerator ResetInsideRepeatNeverTicksTwiceInSameFrame()
        {
            int calls = 0, first = -1, second = -1;
            bool reset = false;
            TimerHandle timer = default;
            timer = TimerService.Repeat(0.000001f, () =>
            {
                if (++calls == 1) { first = Time.frameCount; reset = timer.Reset(); }
                else { second = Time.frameCount; timer.Cancel(); }
            }, unscaledTime: true);
            try
            {
                for (int i = 0; i < 10 && calls < 2; i++) yield return null;
                Assert.IsTrue(reset);
                Assert.AreEqual(2, calls);
                Assert.Greater(second, first);
                Assert.IsFalse(timer.IsActive);
            }
            finally { timer.Cancel(); }
        }

        [Test]
        public void StatsAndConditionsBenchmarkAfterWarmup()
        {
            var set = ScriptableObject.CreateInstance<ConditionSet>();
            try
            {
                var stats = new StatService();
                stats.Define("level", 0);
                var context = new ConditionContext { Stats = stats };
                set.Mode = ConditionMode.All;
                set.Rules.Add(new ConditionRule { Source = ConditionSource.Stat, Key = "level",
                    Comparison = ConditionComparison.AtLeast, Value = 1 });
                int Run(int count)
                {
                    int passed = 0;
                    for (int i = 0; i < count; i++)
                    {
                        stats.SetBase("level", i & 1);
                        if (set.Evaluate(context)) passed++;
                    }
                    return passed;
                }
                Assert.AreEqual(500, Run(1000));
                var watch = Stopwatch.StartNew();
                long before = GC.GetAllocatedBytesForCurrentThread();
                int passed = Run(100000);
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                watch.Stop();
                Debug.Log($"Stats.SetBase + Conditions.Evaluate x100000: {watch.Elapsed.TotalMilliseconds:F3} ms, {bytes} B");
                Assert.AreEqual(50000, passed);
                Assert.AreEqual(0L, bytes);
            }
            finally { Object.DestroyImmediate(set); }
        }
    }
}

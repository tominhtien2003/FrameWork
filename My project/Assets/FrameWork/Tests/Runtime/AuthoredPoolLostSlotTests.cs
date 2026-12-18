using System;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public sealed class AuthoredPoolLostSlotTests
    {
        private static byte[] _positive;

        private static AuthoredPoolTestItem CreateFixtureItem(Transform root)
        {
            var go = new GameObject("Authored slot fixture");
            go.transform.SetParent(root, false);
            go.SetActive(false);
            return go.AddComponent<AuthoredPoolTestItem>();
        }

        [Test]
        public void DestroyedInactiveSlotDoesNotHideSurvivingSlots()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var retired = CreateFixtureItem(host.transform);
                var survivor = CreateFixtureItem(host.transform);
                var pool = ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{retired, survivor});
                Object.DestroyImmediate(retired.gameObject);

                Assert.IsTrue(pool.TryGet(out var item), "Dropping one slot must not exhaust a pool with a surviving inactive item.");
                Assert.AreSame(survivor, item);
                Assert.IsFalse(pool.TryGet(out _));
                pool.Return(item);
                Assert.IsTrue(pool.TryGet(out item));
                Assert.AreSame(survivor, item);
                Assert.AreEqual(1, host.transform.childCount);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void DestroyedLeasedSlotDoesNotStayInActiveCount()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var retired = CreateFixtureItem(host.transform);
                var survivor = CreateFixtureItem(host.transform);
                var pool = ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{retired, survivor});
                Assert.AreSame(retired, pool.Get());
                Object.DestroyImmediate(retired.gameObject);

                Assert.AreSame(survivor, pool.Get());
                Assert.IsFalse(pool.TryGet(out _));
                pool.Return(survivor);
                Assert.AreEqual(0, pool.CountActive);
                Assert.AreSame(survivor, pool.Get());
                Assert.AreEqual(1, host.transform.childCount);
            }
            finally { Object.DestroyImmediate(host); }
        }


        [Test]
        public void ExhaustionRemovesEveryDestroyedLeaseInSkippedPrefix()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var retiredA = CreateFixtureItem(host.transform);
                var retiredB = CreateFixtureItem(host.transform);
                var survivor = CreateFixtureItem(host.transform);
                var pool = ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{retiredA, retiredB, survivor});
                Assert.AreSame(retiredA, pool.Get());
                Assert.AreSame(retiredB, pool.Get());
                Assert.AreSame(survivor, pool.Get());
                Object.DestroyImmediate(retiredA.gameObject);
                Object.DestroyImmediate(retiredB.gameObject);

                Assert.IsFalse(pool.TryGet(out _));
                Assert.AreEqual(1, pool.CountActive);
                pool.Return(survivor);
                Assert.AreEqual(0, pool.CountActive);
                Assert.AreSame(survivor, pool.Get());
                Assert.AreEqual(1, host.transform.childCount);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void SurvivingSlotReuseStaysAllocationFreeAfterWarmup()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var retired = CreateFixtureItem(host.transform);
                var survivor = CreateFixtureItem(host.transform);
                var pool = ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{retired, survivor});
                Object.DestroyImmediate(retired.gameObject);
                int misses = 0;
                for (int i = 0; i < 100; i++) ProbeOnce(pool, ref misses);
                Assert.AreEqual(0, misses);
                using var recorder = new ProfilerRecorder(ProfilerCategory.Memory, "GC.Alloc", 4096,
                    ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
                Assert.IsTrue(recorder.Valid);
                recorder.Start();
                _positive = new byte[4096];
                recorder.Stop();
                int positive = recorder.Count;
                Assert.Greater(positive, 0);
                recorder.Reset();
                recorder.Start();
                long start = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++) ProbeOnce(pool, ref misses);
                long delta = GC.GetAllocatedBytesForCurrentThread() - start;
                recorder.Stop();
                int events = recorder.Count;
                Debug.Log($"PREPLACED_GC loops=1000 misses={misses} events={events} bytes={delta} positive={positive}");
                Assert.AreEqual(0, misses);
                Assert.AreEqual(0, events);
                Assert.AreEqual(0, delta);
                Assert.AreEqual(1, host.transform.childCount);
            }
            finally { _positive = null; Object.DestroyImmediate(host); }
        }

        private static void ProbeOnce(ComponentPool<AuthoredPoolTestItem> pool, ref int misses)
        {
            if (pool.TryGet(out AuthoredPoolTestItem item)) pool.Return(item);
            else misses++;
        }
    }
}

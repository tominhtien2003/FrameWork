using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public sealed class AuthoredPoolTests
    {
        private static AuthoredPoolTestItem Add(GameObject host)
        {
            var go = new GameObject("Authored item fixture");
            go.transform.SetParent(host.transform, false);
            go.SetActive(false);
            return go.AddComponent<AuthoredPoolTestItem>();
        }

        [Test]
        public void ExhaustionAndTrimNeverGrowOrDestroyExistingInstances()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var manager = host.AddComponent<AuthoredPoolTestManager>();
                var a = Add(host);
                var b = Add(host);
                var pool = manager.CreatePreplaced(new[]{a,b});
                for (int i = 0; i < 100; i++)
                {
                    Assert.AreSame(a, pool.Get());
                    Assert.AreSame(b, pool.Get());
                    Assert.IsFalse(pool.TryGet(out _));
                    pool.Return(b);
                    pool.Return(a);
                }

                Assert.AreEqual(0, pool.TrimInactive());
                pool.Warmup(100);
                pool.ScheduleWarmup(100);
                pool.UpdateAutoReturns(Time.time);
                Assert.AreEqual(2, host.transform.childCount);
                Assert.AreEqual(2, pool.Count);
                Assert.AreEqual(2, pool.PeakActive);
                Assert.AreEqual(100, pool.ExhaustionCount);
                Assert.AreEqual(1, a.Initialized);
                Assert.AreEqual(1, b.Initialized);
                Assert.IsFalse(a.gameObject.activeSelf);
                Assert.IsFalse(b.gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void DuplicateAndActiveItemsAreRejectedBeforeOnInit()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var a = Add(host);
                var b = Add(host);
                Assert.Throws<ArgumentException>(() => ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{a,a}));
                b.gameObject.SetActive(true);
                Assert.Throws<ArgumentException>(() => ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{a,b}));
                Assert.Zero(a.Initialized);
                Assert.Zero(b.Initialized);
                b.gameObject.SetActive(false);
                var pool = ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{a,b});
                Assert.AreEqual(2, pool.Count);
                Assert.Throws<ArgumentException>(() => ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{a,b}));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void FailedOnInitReleasesOwnershipIncludingTheFailedItem()
        {
            var host = new GameObject("Pool fixture");
            try
            {
                var a = Add(host);
                var b = Add(host);
                b.ThrowOnInit = true;
                Assert.Throws<InvalidOperationException>(() => ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{a,b}));
                Assert.IsFalse(a.HasOwner);
                Assert.IsFalse(b.HasOwner);
                b.ThrowOnInit = false;
                var pool = ComponentPool<AuthoredPoolTestItem>.FromPreplaced(new[]{a,b});
                Assert.AreSame(a, pool.Get());
                Assert.AreSame(b, pool.Get());
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}


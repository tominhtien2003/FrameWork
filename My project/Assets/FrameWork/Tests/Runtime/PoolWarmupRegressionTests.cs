using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class PoolWarmupRegressionTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void WarmupRestoresTrimmedHolesWithoutReplacingActiveLease(bool scheduled)
        {
            var root = new GameObject("Pool warmup probe");
            try
            {
                var prefab = new GameObject("Item").AddComponent<ItemWheelLuckyView>();
                prefab.transform.SetParent(root.transform);
                var pool = new ComponentPool<ItemWheelLuckyView>(prefab, root.transform, 3, 3);
                var a = pool.Get();
                var b = pool.Get();
                var retained = pool.Get();
                ulong lease = pool.LeaseId(retained);
                pool.Return(a);
                pool.Return(b);
                Assert.AreEqual(2, pool.TrimInactive());
                Assert.AreEqual(1, pool.Count);
                int children = root.transform.childCount;
                if (scheduled)
                {
                    pool.ScheduleWarmup(3, 1);
                    pool.UpdateAutoReturns(Time.time);
                    Assert.AreEqual(2, pool.Count);
                    Assert.AreEqual(children + 1, root.transform.childCount);
                    pool.UpdateAutoReturns(Time.time);
                }
                else pool.Warmup(3);
                Assert.AreEqual(3, pool.Count);
                Assert.AreEqual(children + 2, root.transform.childCount);
                Assert.IsNotNull(pool.Get());
                Assert.IsNotNull(pool.Get());
                Assert.AreEqual(children + 2, root.transform.childCount);
                Assert.AreNotEqual(0UL, lease);
                Assert.AreEqual(lease, pool.LeaseId(retained));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace FrameWork.Tests
{
    public sealed class RoadmapPhase3Tests
    {
        private GameObject root;
        private string key;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Roadmap Phase 3");
            key = "test.craft." + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            PlayerPrefs.DeleteKey(key);
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            return go;
        }

        [Test]
        public void TrimRetainsActiveLeasesAndPoolCanRegrowToCapacity()
        {
            var prefab = Child("Item").AddComponent<ItemWheelLuckyView>();
            var pool = new ComponentPool<ItemWheelLuckyView>(prefab, root.transform, 5, 5);
            var first = pool.Get();
            var second = pool.Get();
            var third = pool.Get();
            pool.Return(first);
            Assert.AreEqual(2, pool.TrimInactive(1));
            Assert.AreEqual(3, pool.Count);
            Assert.AreEqual(2, pool.CountActive);
            Assert.IsTrue(pool.IsActive(second));
            Assert.IsTrue(pool.IsActive(third));
            Assert.AreEqual(0, pool.TrimInactive(1));
            var leases = new HashSet<ItemWheelLuckyView> { second, third };
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(pool.TryGet(out var item));
                Assert.IsTrue(leases.Add(item));
            }
            Assert.AreEqual(5, pool.CountActive);
            pool.ReturnAll();
            Assert.AreEqual(5, pool.TrimInactive(0));
            Assert.AreEqual(0, pool.Count);
            Assert.IsTrue(pool.TryGet(out _));
        }

        private sealed class Context { public bool Ready; }
        private sealed class State : HfsmState<Context> { }

        [Test]
        public void AutomaticTransitionRequiresGuardAndMatchingSource()
        {
            var context = new Context();
            var machine = new Hfsm<Context>(context);
            var idle = new State();
            var moving = new State();
            machine.AddState(idle);
            machine.AddState(moving);
            int calls = 0;
            machine.AddTransition(idle, moving, value => { calls++; return value.Ready; }, "ready");
            machine.Start(idle);
            machine.Update(0.01f);
            Assert.AreSame(idle, machine.CurrentState);
            context.Ready = true;
            machine.Update(0.01f);
            Assert.AreSame(moving, machine.CurrentState);
            Assert.AreEqual("ready", machine.LastTransitionReason);
            int before = calls;
            machine.Update(0.01f);
            Assert.AreEqual(before, calls);
        }

        [Test]
        public void SpatialGridMatchesBruteForceAfterMovesAndRemovals()
        {
            var grid = new SpatialGrid<int>(2f);
            var positions = new Dictionary<int, Vector3>();
            void Put(int id, Vector3 position)
            {
                positions[id] = position;
                grid.Upsert(id, position);
            }
            for (int i = 0; i < 1000; i++)
                Put(i, new Vector3(i % 40 - 20, 0, i / 40 - 12));
            var results = new List<int>(1000);
            var expected = new List<int>();
            void Check(Vector3 center)
            {
                const float radius = 5.25f;
                expected.Clear();
                foreach (var pair in positions)
                    if ((pair.Value - center).sqrMagnitude <= radius * radius) expected.Add(pair.Key);
                results.Clear();
                Assert.AreEqual(expected.Count, grid.Query(center, radius, results));
                CollectionAssert.AreEquivalent(expected, results);
            }
            Check(Vector3.zero);
            for (int i = 0; i < 1000; i += 3) Put(i, new Vector3(-0.25f, 0, 0.25f));
            for (int i = 0; i < 1000; i += 5)
            {
                grid.Remove(i);
                positions.Remove(i);
            }
            Check(Vector3.zero);
            Check(new Vector3(-12.5f, 0, -9.25f));
            Check(Vector3.right * 100f);
            int Query()
            {
                results.Clear();
                return grid.Query(Vector3.zero, 5.25f, results);
            }
            int count = Query(), total = 0;
            var timer = Stopwatch.StartNew();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) total += Query();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            timer.Stop();
            Debug.Log($"SpatialGrid 1000 queries after churn: {timer.Elapsed.TotalMilliseconds:F3} ms, {bytes} B");
            Assert.AreEqual(count * 1000, total);
        }

        [Test]
        public void DerivedStatTracksBaseAndModifierChanges()
        {
            var stats = new StatService();
            stats.Define("base", 5);
            stats.Define("gear", 2);
            stats.DefineDerived("attack", new[] { "base", "gear" }, s => s.Get("base") + s.Get("gear"));
            Assert.AreEqual(7f, stats.Get("attack"));
            stats.SetBase("base", 10);
            Assert.AreEqual(12f, stats.Get("attack"));
            int handle = stats.AddFlat("gear", 3);
            Assert.AreEqual(15f, stats.Get("attack"));
            stats.Remove(handle);
            Assert.AreEqual(12f, stats.Get("attack"));
        }

        [Test]
        public void CraftReusesFreedSlotAndRejectsPartialCommits()
        {
            var limits = new Dictionary<string, int> { ["ore"] = 10, ["bar"] = 1 };
            var inventory = new InventoryService(key, 1, limits);
            Assert.IsTrue(inventory.TryAdd("ore", 3));
            var cost = new Dictionary<string, int> { ["ore"] = 2 };
            var output = new Dictionary<string, int> { ["bar"] = 1 };
            string before = PlayerPrefs.GetString(key);
            int updates = 0;
            inventory.Changed += () => updates++;
            Assert.IsFalse(inventory.TryCraft(cost, output));
            cost["ore"] = 4;
            Assert.IsFalse(inventory.TryCraft(cost, output));
            Assert.AreEqual(0, updates);
            Assert.AreEqual(before, PlayerPrefs.GetString(key));
            Assert.AreEqual(3, inventory.GetAmount("ore"));
            cost["ore"] = 3;
            Assert.IsTrue(inventory.TryCraft(cost, output));
            Assert.AreEqual(1, updates);
            var saved = new InventoryService(key, 1, limits);
            Assert.AreEqual(0, saved.GetAmount("ore"));
            Assert.AreEqual(1, saved.GetAmount("bar"));
        }

        [Test]
        public void LocalizationFormatsTranslationAndPreservesMissingKey()
        {
            LocalizationManager.Warmup();
            var active = typeof(LocalizationManager).GetField("active", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = active.GetValue(null);
            try
            {
                active.SetValue(null, new Dictionary<string, string> { [key] = "{1} +{0}" });
                Assert.AreEqual("Gold +25", LocalizationManager.Format(key, 25, "Gold"));
                Assert.AreEqual(key + ".missing", LocalizationManager.Format(key + ".missing", 25));
            }
            finally { active.SetValue(null, previous); }
        }

        [UnityTest]
        public IEnumerator DashNormalizesDirectionAndUsesCurrentPosition()
        {
            var tween = root.AddComponent<TweenMovement>();
            var controller = root.AddComponent<MovementController>();
            Assert.IsTrue(controller.SetSystem(tween));
            var start = new Vector3(3, 0, 2);
            Assert.IsTrue(controller.Warp(start));
            Assert.IsFalse(controller.Dash(Vector3.zero, 2));
            Assert.IsTrue(controller.Dash(Vector3.right * 5, 2));
            var expected = start + Vector3.right * 2;
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (Vector3.Distance(expected, controller.Position) > 0.001f &&
                   Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.Less(Vector3.Distance(expected, controller.Position), 0.001f);
        }

        [Test]
        public void InstanceCannotOccupyTwoSlotsOrEquipWhenBroken()
        {
            var item = new ItemInstance("sword", 1);
            var gear = new Equipment();
            Assert.IsTrue(gear.TryEquip("right",item));
            Assert.IsFalse(gear.TryEquip("left",item));
            gear.Unequip("right").Damage(5);
            Assert.AreEqual(0,item.Durability);
            Assert.IsFalse(gear.TryEquip("right",item));
        }

        [Test]
        public void SnapReservationKeepsAnchorAndReleasesCell()
        {
            var grid = root.AddComponent<PlacementGrid>();
            var controller = root.AddComponent<PlacementController>();
            controller.Configure(grid);
            var anchor = Child("snap").transform;
            anchor.position = new Vector3(0.5f, 4, 0.5f);
            Assert.IsTrue(controller.Begin(Vector2Int.one));
            Assert.AreEqual(PlacementStatus.Available, controller.AimSnap(anchor));
            Assert.IsTrue(controller.TryReserveCurrent(out var reservation, out var pose));
            Assert.AreEqual(anchor.position, pose.position);
            Assert.AreEqual(PlacementStatus.Occupied, controller.Status);
            Assert.IsTrue(reservation.Release());
        }

        [UnityTest]
        public IEnumerator BudgetRotatesAcrossCandidates()
        {
            var manager = Child("Observer").AddComponent<IndicatorManager>();
            manager.Observer = manager.transform;
            manager.RayBudget = 1;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(IndicatorManager).GetField("targetSwitchDelay", flags).SetValue(manager,0f);
            typeof(IndicatorManager).GetField("requireLineOfSight", flags).SetValue(manager,true);
            typeof(IndicatorManager).GetField("selectionInterval", flags).SetValue(manager,0f);
            IndicatorTarget last = null;
            for (int i = 0; i < 5; i++)
            {
                var item = Child("candidate");
                item.transform.position = Vector3.forward * (1.5f - i * 0.3f);
                item.AddComponent<IndicatorAction>();
                last = item.AddComponent<IndicatorTarget>();
            }
            for (int n = 0; n < 30; n++)
            {
                manager.SendMessage("LateUpdate");
                Assert.LessOrEqual(manager.RaysThisFrame,1);
                yield return null;
                Assert.LessOrEqual(manager.RaysThisFrame,1);
            }
            Assert.AreSame(last,manager.CurrentTarget);
        }

        [UnityTest]
        public IEnumerator IndicatorReplacesDisabledNearestAmongFiveHundredTargets()
        {
            var manager = Child("Observer").AddComponent<IndicatorManager>();
            manager.Observer = manager.transform;
            typeof(IndicatorManager).GetField("selectionInterval", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(manager, 0f);
            var targets = new IndicatorTarget[500];
            for (int i = 0; i < targets.Length; i++)
            {
                var item = Child("Candidate");
                item.transform.position = Vector3.forward * (1.5f - i * 0.002f);
                item.AddComponent<IndicatorAction>();
                targets[i] = item.AddComponent<IndicatorTarget>();
            }
            yield return null;
            yield return null;
            Assert.AreSame(targets[499], manager.CurrentTarget);
            targets[499].gameObject.SetActive(false);
            yield return null;
            Assert.AreSame(targets[498], manager.CurrentTarget);
        }
    }
}

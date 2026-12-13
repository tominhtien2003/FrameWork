using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public sealed class FrameworkFeatureTests
    {
        private string inventoryKey;
        private GameObject root;
        private DailyLoginConfig loginConfig;

        [SetUp]
        public void SetUp()
        {
            inventoryKey = "test.inventory." + Guid.NewGuid().ToString("N");
            root = new GameObject("Framework feature tests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            if (loginConfig != null)
            {
                PlayerPrefs.DeleteKey(loginConfig.SaveKey);
                PlayerPrefs.DeleteKey(loginConfig.SaveKey + ".pending");
                PlayerPrefs.DeleteKey(loginConfig.SaveKey + ".sequence");
                Object.DestroyImmediate(loginConfig);
            }
            PlayerPrefs.DeleteKey(inventoryKey);
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            return child;
        }

        private InventoryService OpenInventory() => new InventoryService(inventoryKey, 2,
            new Dictionary<string, int> { { "coin", 10 }, { "gem", 3 } });

        private DailyLoginManager CreateLogin()
        {
            if (loginConfig == null)
            {
                loginConfig = ScriptableObject.CreateInstance<DailyLoginConfig>();
                loginConfig.SaveKey = inventoryKey + ".login";
                loginConfig.Days.Add(new DailyLoginDay
                {
                    Rewards = { new TaskReward { Key = "gem", Amount = 2 } }
                });
            }
            var host = Child("Daily login");
            host.SetActive(false);
            var login = host.AddComponent<DailyLoginManager>();
            typeof(DailyLoginManager).GetField("config",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(login, loginConfig);
            host.SetActive(true);
            return login;
        }

        [Test]
        public void InventoryUsesStackBoundariesAndPersistsOnlyAcceptedChanges()
        {
            var inventory = OpenInventory();
            Assert.AreEqual(0, inventory.UsedSlots);
            Assert.IsTrue(inventory.TryAdd("coin", 10));
            Assert.AreEqual(1, inventory.UsedSlots);
            Assert.IsTrue(inventory.TryAdd("coin", 1));
            Assert.AreEqual(2, inventory.UsedSlots);
            Assert.IsFalse(inventory.TryAdd("gem", 1));
            Assert.IsFalse(inventory.TrySpend("coin", 12));
            Assert.AreEqual(11, inventory.GetAmount("coin"));
            Assert.IsTrue(inventory.TrySpend("coin", 1));
            Assert.AreEqual(1, inventory.UsedSlots);
            Assert.IsTrue(inventory.TryAdd("gem", 3));
            var loaded = OpenInventory();
            Assert.AreEqual(10, loaded.GetAmount("coin"));
            Assert.AreEqual(3, loaded.GetAmount("gem"));
            Assert.AreEqual(2, loaded.UsedSlots);
            Assert.IsTrue(loaded.TrySpend("gem", 3));
            Assert.AreEqual(1, OpenInventory().UsedSlots);
        }

        [Test]
        public void StaleWritersAndOverflowCannotOverwriteLatestInventory()
        {
            var limits = new Dictionary<string, int> { { "coin", int.MaxValue } };
            var first = new InventoryService(inventoryKey, 1, limits);
            var stale = new InventoryService(inventoryKey, 1, limits);
            Assert.IsTrue(first.TryAdd("coin", int.MaxValue));
            Assert.IsFalse(first.TryAdd("coin", 1));
            Assert.IsFalse(stale.TryAdd("coin", 10));
            Assert.IsFalse(first.TrySpend("coin", -1));
            Assert.IsFalse(first.TryAdd("unknown", 1));
            Assert.AreEqual(int.MaxValue, new InventoryService(inventoryKey, 1, limits).GetAmount("coin"));
        }

        [Test]
        public void MalformedInventoryIsPreserved()
        {
            const string broken = "{\"items\":[";
            PlayerPrefs.SetString(inventoryKey, broken);
            Assert.Throws<InvalidOperationException>(() => OpenInventory());
            Assert.AreEqual(broken, PlayerPrefs.GetString(inventoryKey));
        }

        [Test]
        public void GrantIsAtomicRetryableAndDeduplicatedBySaveKeyAfterReload()
        {
            var inventory = OpenInventory();
            Assert.IsTrue(inventory.TryAdd("coin", 10));
            var rewards = new RewardService(inventory);
            var pending = new PendingReward
            {
                Id = 1, Source = "login", Index = 0,
                Rewards = new[]
                {
                    new TaskReward { Key = "coin", Amount = 2 },
                    new TaskReward { Key = "gem", Amount = 1 }
                }
            };
            Assert.AreEqual(GrantResult.Rejected, rewards.TryGrant("login-a", pending));
            Assert.AreEqual(10, inventory.GetAmount("coin"));
            Assert.AreEqual(0, inventory.GetAmount("gem"));
            Assert.IsTrue(inventory.TrySpend("coin", 4));
            Assert.AreEqual(GrantResult.Applied, rewards.TryGrant("login-a", pending));
            inventory = OpenInventory();
            rewards = new RewardService(inventory);
            Assert.AreEqual(GrantResult.AlreadyApplied, rewards.TryGrant("login-a", pending));
            pending.Rewards[0].Amount = 1;
            Assert.AreEqual(GrantResult.Rejected, rewards.TryGrant("login-a", pending));
            pending.Rewards[0].Amount = 2;
            Assert.AreEqual(8, inventory.GetAmount("coin"));
            Assert.AreEqual(1, inventory.GetAmount("gem"));
            Assert.AreEqual(GrantResult.Applied, rewards.TryGrant("login-b", pending));
            Assert.AreEqual(10, inventory.GetAmount("coin"));
            Assert.AreEqual(2, inventory.GetAmount("gem"));
        }

        [Test]
        public void DisposingRewardsDetachesLoginAndRebindingOnlyGrantsOnce()
        {
            var inventory = OpenInventory();
            var login = CreateLogin();
            using (var old = new RewardService(inventory)) old.Bind(login);
            Assert.IsFalse(login.Claim(0));
            Assert.IsTrue(login.Service.CanClaim);
            using var current = new RewardService(inventory);
            current.Bind(login);
            current.Bind(login);
            Assert.IsTrue(login.Claim(0));
            Assert.IsNull(login.Pending);
            Assert.IsFalse(login.Claim(0));
            Assert.AreEqual(2, OpenInventory().GetAmount("gem"));
        }

        [Test]
        public void FullInventoryKeepsLoginPendingAcrossReloadUntilSpaceIsAvailable()
        {
            var inventory = OpenInventory();
            Assert.IsTrue(inventory.TryAdd("coin", 20));
            var login = CreateLogin();
            using (var rewards = new RewardService(inventory))
            {
                rewards.Bind(login);
                Assert.Throws<InvalidOperationException>(() => login.Claim(0));
                Assert.IsNotNull(login.Pending);
                Assert.AreEqual(0, inventory.GetAmount("gem"));
            }
            int id = login.Pending.Id;
            Object.DestroyImmediate(login.gameObject);
            login = CreateLogin();
            inventory = OpenInventory();
            using var restored = new RewardService(inventory);
            Assert.IsFalse(restored.Recover(login));
            Assert.AreEqual(id, login.Pending.Id);
            Assert.IsTrue(inventory.TrySpend("coin", 10));
            Assert.IsTrue(restored.Recover(login));
            Assert.IsNull(login.Pending);
            Assert.IsTrue(restored.Recover(login));
            Assert.AreEqual(2, OpenInventory().GetAmount("gem"));
            Assert.IsFalse(login.Service.CanClaim);
        }

        [Test]
        public void WheelBlocksEarlyRecoveryAndKeepsPendingWhenWalletDisconnects()
        {
            var host = new GameObject("Wheel", typeof(RectTransform));
            var config = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            var random = UnityEngine.Random.state;
            try
            {
                var wheel = RuntimeAllocationTests.CreateWheel(host, config, 1,
                    new TaskReward { Key = "coin", Amount = 7 });
                var inventory = OpenInventory();
                using (var rewards = new RewardService(inventory))
                {
                    rewards.Bind(wheel);
                    wheel.Spin();
                    Assert.IsTrue(wheel.IsBusy);
                    Assert.IsFalse(rewards.Recover(wheel));
                    Assert.AreEqual(0, inventory.GetAmount("coin"));
                }
                int id = wheel.Pending.Id;
                LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex(
                    @"InvalidOperationException: Wallet disconnected\. Reward remains pending\."));
                host.SetActive(false);
                Assert.IsFalse(wheel.IsBusy);
                Assert.AreEqual(id, wheel.Pending.Id);
                Assert.AreEqual(0, inventory.GetAmount("coin"));
                using var replacement = new RewardService(OpenInventory());
                Assert.IsTrue(replacement.Recover(wheel));
                Assert.IsNull(wheel.Pending);
                Assert.IsTrue(replacement.Recover(wheel));
                Assert.AreEqual(7, OpenInventory().GetAmount("coin"));
            }
            finally
            {
                RuntimeAllocationTests.DestroyWheel(host, config);
                UnityEngine.Random.state = random;
            }
        }

        [Test]
        public void FeedbackPresetCanBeSharedAndStoppedIndependently()
        {
            var preset = ScriptableObject.CreateInstance<FeedbackPreset>();
            try
            {
                int calls = 0;
                var entry = new FeedbackEntry { Type = FeedbackType.Event };
                entry.Action.AddListener(() => calls++);
                preset.Entries.Add(entry);
                preset.Entries.Add(new FeedbackEntry { Type = FeedbackType.Event, Delay = 10f });
                var first = Child("First").AddComponent<Feedback>();
                var second = Child("Second").AddComponent<Feedback>();
                first.Preset = preset;
                second.Preset = preset;
                Assert.IsTrue(first.TryPlay());
                Assert.IsTrue(second.TryPlay());
                Assert.AreEqual(2, calls);
                Assert.AreEqual(1, first.PendingCount);
                first.Stop();
                Assert.AreEqual(0, first.PendingCount);
                Assert.AreEqual(1, second.PendingCount);
                Assert.AreEqual(2, preset.Entries.Count);
                second.Stop();
            }
            finally { Object.DestroyImmediate(preset); }
        }

        [Test]
        public void ScheduledWarmupGrowsByTheTickBudgetAndStopsAtTheTarget()
        {
            var prefab = Child("Scheduled item").AddComponent<ItemWheelLuckyView>();
            var pool = new ComponentPool<ItemWheelLuckyView>(prefab, root.transform, 1, 8);
            pool.ScheduleWarmup(6, 2);
            Assert.AreEqual(1, pool.Count);
            foreach (int expected in new[] { 3, 5, 6, 6 })
            {
                pool.UpdateAutoReturns(Time.time);
                Assert.AreEqual(expected, pool.Count);
                Assert.AreEqual(0, pool.CountActive);
            }
            Assert.AreEqual(0, pool.PeakActive);
            Assert.AreEqual(0, pool.ExhaustionCount);
        }

        [Test]
        public void PoolWarmupIsATargetAndCountersSurviveReturns()
        {
            var prefab = Child("Pool item").AddComponent<ItemWheelLuckyView>();
            var pool = new ComponentPool<ItemWheelLuckyView>(prefab, root.transform, 1, 3);
            pool.Warmup(2);
            pool.Warmup(2);
            Assert.AreEqual(2, pool.Count);
            Assert.AreEqual(0, pool.PeakActive);
            Assert.AreEqual(0, pool.ExhaustionCount);
            for (int i = 0; i < 3; i++) Assert.IsTrue(pool.TryGet(out _));
            Assert.IsFalse(pool.TryGet(out _));
            pool.ReturnAll();
            Assert.AreEqual(0, pool.CountActive);
            Assert.AreEqual(3, pool.PeakActive);
            Assert.AreEqual(1, pool.ExhaustionCount);
            Assert.IsTrue(pool.TryGet(out _));
            Assert.AreEqual(1, pool.ExhaustionCount);
        }

        [UnityTest]
        public IEnumerator TweenPauseFreezesPositionAndResumeFinishesTheSameMove()
        {
            var tween = root.AddComponent<TweenMovement>();
            var movement = root.AddComponent<MovementController>();
            Assert.IsTrue(movement.SetSystem(tween));
            Assert.IsTrue(movement.MoveTo(Vector3.right));
            movement.Pause();
            Assert.IsTrue(movement.IsPaused);
            var held = movement.Position;
            movement.SpeedMultiplier = 2f;
            yield return null;
            yield return null;
            Assert.AreEqual(held, movement.Position);
            Assert.AreEqual(2f, movement.SpeedMultiplier);
            movement.Resume();
            Assert.IsFalse(movement.IsPaused);
            double timeout = Time.realtimeSinceStartupAsDouble + 3;
            while (movement.Status != MovementStatus.Arrived && Time.realtimeSinceStartupAsDouble < timeout)
                yield return null;
            Assert.AreEqual(MovementStatus.Arrived, movement.Status);
            Assert.Less(Vector3.Distance(Vector3.right, movement.Position), 0.0001f);
        }

        [UnityTest]
        public IEnumerator ReattachedTweenUsesPauseSetWhileDetachedBeforeStartingANewMove()
        {
            var backend = root.AddComponent<TweenMovement>();
            var movement = root.AddComponent<MovementController>();
            Assert.IsTrue(movement.SetSystem(backend));
            Assert.IsTrue(movement.MoveTo(Vector3.left));
            Assert.IsTrue(movement.SetSystem(null));
            Assert.AreEqual(MovementStatus.Unavailable, movement.Status);
            Assert.IsFalse(backend.MoveTo(Vector3.up));
            movement.Pause();
            movement.SpeedMultiplier = 2f;
            Assert.IsTrue(movement.SetSystem(backend));
            Assert.AreEqual(MovementStatus.Idle, movement.Status);
            var held = movement.Position;
            Assert.IsTrue(movement.MoveTo(Vector3.right));
            yield return null;
            yield return null;
            Assert.IsTrue(movement.IsPaused);
            Assert.AreEqual(held, movement.Position);
            movement.Resume();
            double timeout = Time.realtimeSinceStartupAsDouble + 3;
            while (movement.Status != MovementStatus.Arrived && Time.realtimeSinceStartupAsDouble < timeout)
                yield return null;
            Assert.AreEqual(MovementStatus.Arrived, movement.Status);
            Assert.Less(Vector3.Distance(Vector3.right, movement.Position), 0.0001f);
        }

        [UnityTest]
        public IEnumerator NavMeshPauseResumeAndStopRetainBaseSpeedAndClearThePath()
        {
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.Translate(new Vector3(0f, -0.1f, 0f)),
                    size = new Vector3(16f, 0.2f, 16f),
                    area = 0
                }
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources,
                new Bounds(Vector3.zero, new Vector3(18f, 8f, 18f)), Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(data);
            NavMeshDataInstance instance = default;
            GameObject host = null;
            try
            {
                instance = NavMesh.AddNavMeshData(data);
                Assert.IsTrue(instance.valid);
                Assert.IsTrue(NavMesh.SamplePosition(Vector3.zero, out var start, 1f, NavMesh.AllAreas));
                host = Child("NavMesh agent");
                host.transform.position = start.position;
                var agent = host.AddComponent<NavMeshAgent>();
                agent.speed = 2f;
                var backend = host.AddComponent<NavMeshMovement>();
                var controller = host.AddComponent<MovementController>();
                Assert.IsTrue(controller.SetSystem(backend));
                Assert.IsTrue(agent.Warp(start.position));
                Assert.IsTrue(controller.MoveTo(start.position + Vector3.right * 5f));
                controller.SpeedMultiplier = 2f;
                Assert.AreEqual(4f, agent.speed);
                controller.Pause();
                Assert.IsTrue(agent.isStopped);
                var paused = controller.Position;
                yield return null;
                yield return null;
                Assert.Less(Vector3.Distance(paused, controller.Position), 0.001f);
                controller.SpeedMultiplier = 1.5f;
                Assert.AreEqual(3f, agent.speed);
                Assert.IsTrue(agent.isStopped);
                controller.Resume();
                Assert.IsFalse(agent.isStopped);
                double timeout = Time.realtimeSinceStartupAsDouble + 3;
                while (controller.Position.x <= paused.x + 0.01f && Time.realtimeSinceStartupAsDouble < timeout)
                    yield return null;
                Assert.Greater(controller.Position.x, paused.x + 0.01f);
                controller.Stop();
                Assert.AreEqual(MovementStatus.Idle, controller.Status);
                Assert.IsTrue(agent.isStopped);
                Assert.IsFalse(agent.hasPath);
                Assert.AreEqual(2f, agent.speed);
            }
            finally
            {
                if (host != null) Object.DestroyImmediate(host);
                if (instance.valid) instance.Remove();
                Object.DestroyImmediate(data);
            }
        }

        private sealed class State : HfsmState<int> { }

        [Test]
        public void HfsmHistoryIsBoundedNewestFirstAndExcludesRejectedTransitions()
        {
            var machine = new Hfsm<int>(0);
            var idle = new State();
            var walk = new State();
            machine.AddState(idle);
            machine.AddState(walk);
            machine.EnableHistory(2);
            machine.Start(idle, "start");
            Assert.IsTrue(machine.ChangeState(walk, "move"));
            Assert.IsTrue(machine.ChangeState(idle, "arrived"));
            Assert.IsTrue(machine.ChangeState(walk, "follow"));
            Assert.IsFalse(machine.ChangeState(walk, "ignored"));
            Assert.AreEqual(2, machine.HistoryCount);
            Assert.AreEqual("follow", machine.GetHistory(0).Reason);
            Assert.AreEqual("arrived", machine.GetHistory(1).Reason);
        }

        [Test]
        public void BuiltInScoresUseHealthAndPriorityAndSkipNaN()
        {
            var scanner = Child("Scanner").AddComponent<TargetScanner>();
            var strong = Child("High priority").AddComponent<ScanTarget>();
            strong.transform.position = Vector3.right * 2f;
            strong.gameObject.AddComponent<BoxCollider>();
            strong.HealthFraction = 0.9f;
            strong.Priority = 10;
            var weak = Child("Low health").AddComponent<ScanTarget>();
            weak.transform.position = Vector3.right * 5f;
            weak.gameObject.AddComponent<BoxCollider>();
            weak.HealthFraction = 0.1f;
            weak.Priority = 2;
            Physics.SyncTransforms();
            Assert.IsTrue(scanner.TryFindBest(TargetScanner.LowestHealth, out var hit));
            Assert.AreSame(weak, hit.Marker);
            Assert.IsTrue(scanner.TryFindBest(TargetScanner.HighestPriority, out hit));
            Assert.AreSame(strong, hit.Marker);
            weak.HealthFraction = float.NaN;
            Assert.IsTrue(scanner.TryFindBest(TargetScanner.LowestHealth, out hit));
            Assert.AreSame(strong, hit.Marker);
            Assert.IsFalse(scanner.TryFindBest(_ => float.NaN, out hit));
            Assert.IsNull(hit.Target);
        }

        [Test]
        public void TargetScoreCanPreferFartherCandidateAndStillRespectsAvailability()
        {
            var scanner = Child("Scanner").AddComponent<TargetScanner>();
            var near = Child("Near");
            near.transform.position = Vector3.right * 2f;
            near.AddComponent<BoxCollider>();
            var far = Child("Far");
            far.transform.position = Vector3.right * 5f;
            far.AddComponent<BoxCollider>();
            var marker = far.AddComponent<ScanTarget>();
            Physics.SyncTransforms();
            Assert.IsTrue(scanner.TryFindBest(hit => hit.SqrDistance, out var best));
            Assert.AreSame(far.transform, best.Target);
            marker.SetTargetable(false);
            Assert.IsTrue(scanner.TryFindBest(hit => hit.SqrDistance, out best));
            Assert.AreSame(near.transform, best.Target);
        }

        [Test]
        public void FailedLayoutImportsAndRemoveUndoPreserveExternalReservations()
        {
            var grid = root.AddComponent<PlacementGrid>();
            var layout = new PlacementLayout(grid, Child("Parent").transform,
                new Dictionary<string, PlacementObject> { { "chair", Child("Chair").AddComponent<PlacementObject>() } });
            var externalCell = Vector2Int.right;
            var currentCell = Vector2Int.zero;
            Assert.IsTrue(layout.TryPlace("chair", externalCell, Vector2Int.one));
            var conflict = layout.SaveJson();
            Assert.IsTrue(layout.TryMove(0, currentCell, 0));
            var saved = layout.SaveJson();
            var original = layout.GetObject(0);
            Assert.IsTrue(grid.Board.TryReserve(externalCell, Vector2Int.one, out var external));
            try
            {
                Assert.IsFalse(layout.LoadJson("{\"version\":1}"));
                Assert.IsFalse(layout.LoadJson(conflict));
                Assert.AreEqual(saved, layout.SaveJson());
                Assert.AreSame(original, layout.GetObject(0));
                Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(currentCell, Vector2Int.one));
                Assert.IsTrue(layout.TryRemove(0));
                Assert.AreEqual(0, layout.Count);
                Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(currentCell, Vector2Int.one));
                Assert.IsTrue(layout.Undo());
                Assert.AreEqual(saved, layout.SaveJson());
                Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(currentCell, Vector2Int.one));
                Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(externalCell, Vector2Int.one));
            }
            finally { external.Release(); }
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(externalCell, Vector2Int.one));
        }

        [Test]
        public void PlacementMoveUndoRedoAndJsonRestoreRotatedOccupancy()
        {
            var grid = root.AddComponent<PlacementGrid>();
            var prefabs = new Dictionary<string, PlacementObject>
            {
                { "bench", Child("Bench").AddComponent<PlacementObject>() }
            };
            var layout = new PlacementLayout(grid, Child("Placed").transform, prefabs);
            var size = new Vector2Int(2, 1);
            var start = Vector2Int.zero;
            var end = new Vector2Int(3, 3);
            Assert.IsTrue(layout.TryPlace("bench", start, size, 0));
            Assert.IsFalse(layout.TryPlace("bench", Vector2Int.right, size, 0));
            Assert.AreEqual(1, layout.Count);
            Assert.IsTrue(layout.TryMove(0, end, 1));
            Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(end + Vector2Int.up, Vector2Int.one));
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(start, size));
            Assert.IsTrue(layout.Undo());
            Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(Vector2Int.right, Vector2Int.one));
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(end, Vector2Int.one));
            Assert.IsTrue(layout.Redo());
            var saved = layout.SaveJson();
            Assert.IsTrue(layout.TryMove(0, start, 0));
            Assert.IsTrue(layout.LoadJson(saved));
            Assert.IsFalse(layout.LoadJson("{"));
            Assert.AreEqual(1, layout.Count);
            Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(end + Vector2Int.up, Vector2Int.one));
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(start, size));
        }
    }
}

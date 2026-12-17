using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FrameWork.Tests
{
    public sealed class ReviewGameplayTests
    {
        private GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("Review tests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        private GameObject Child(string name, Transform parent = null)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent != null ? parent : root.transform, false);
            return child;
        }

        private static FieldInfo Field(object owner, string name) =>
            owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        [Test]
        public void ReturnAllRejectsNewLeasesOnlyDuringCleanup()
        {
            var pool = new ComponentPool<ReviewCallbackItem>(
                Child("prefab").AddComponent<ReviewCallbackItem>(), root.transform, 2, 2);
            var first = pool.Get();
            int attempts = 0;
            void RentAgain()
            {
                // Bound the callback even if ReturnAll regresses.
                if (++attempts < 5 && pool.TryGet(out var next)) next.Returned = RentAgain;
            }
            first.Returned = RentAgain;
            pool.ReturnAll();
            Assert.AreEqual(1, attempts);
            Assert.AreEqual(0, pool.CountActive);
            Assert.IsTrue(pool.TryGet(out _));
        }

        [Test]
        public void ForEachActiveSkipsReturnedAndReusedSlots()
        {
            var pool = new ComponentPool<ReviewCallbackItem>(
                Child("prefab").AddComponent<ReviewCallbackItem>(), root.transform, 2, 2);
            pool.Get();
            pool.Get();
            int calls = 0;
            pool.ForEachActive(item =>
            {
                calls++;
                pool.ReturnAll();
                pool.Get();
            });
            Assert.AreEqual(1, calls);
            Assert.AreEqual(1, pool.CountActive);
            pool.Get();
            pool.ForEachActive(item => pool.ReturnAll());
            Assert.AreEqual(0, pool.CountActive);
        }

        [Test]
        public void ReselectingInsideSelectedStillBindsIndicator()
        {
            var manager = root.AddComponent<IndicatorManager>();
            manager.Observer = root.transform;
            var view = Child("view").AddComponent<IndicatorContainerView>();
            Field(manager, "view").SetValue(manager, view);
            var item = Child("target");
            item.AddComponent<IndicatorAction>();
            var target = item.AddComponent<IndicatorTarget>();
            ((UnityEvent)Field(target, "onSelected").GetValue(target)).AddListener(() => manager.Display(target));
            manager.Display(target);
            Assert.AreSame(target, manager.CurrentTarget);
            Assert.AreSame(target, view.Target);
        }

        private sealed class State : HfsmState<int>
        {
            public bool Fail;
            public int Updates;
            protected override void Enter(Hfsm<int> machine)
            {
                if (Fail) throw new InvalidOperationException("enter failed");
            }
            protected override void Update(Hfsm<int> machine, float deltaTime) => Updates++;
        }

        [Test]
        public void FailedChildEnterCannotReceiveUpdates()
        {
            var machine = new Hfsm<int>(0);
            var parent = new State();
            var child = new State { Fail = true };
            machine.AddState(parent);
            machine.AddState(child, parent);
            machine.EnableHistory();
            machine.Start(parent);
            var error = Assert.Throws<InvalidOperationException>(() => machine.ChangeState(child));
            Assert.AreEqual("enter failed", error.Message);
            Assert.IsFalse(machine.IsInState(child));
            machine.Update(0.1f);
            Assert.AreEqual(0, child.Updates);
            for (int i = 0; i < machine.HistoryCount; i++)
                Assert.AreNotSame(child, machine.GetHistory(i).To);
        }

        [Test]
        public void PausingAtCheckpointKeepsOwnershipUntilResume()
        {
            var backend = root.AddComponent<TweenMovement>();
            var controller = root.AddComponent<MovementController>();
            Assert.IsTrue(controller.SetSystem(backend));
            var follower = root.AddComponent<RouteFollower>();
            follower.ManualTick = true;
            follower.Mode = WaypointRouteMode.Once;
            var route = Child("checkpoint").AddComponent<WaypointRoute>();
            route.AddWaypoint(route.transform);
            follower.SetRoute(route);
            Assert.IsTrue(follower.Play());
            follower.Tick(1);
            Assert.AreEqual(RouteFollowerStatus.Waiting, follower.Status);
            Assert.IsTrue(follower.Pause());
            Assert.IsTrue(follower.Resume());
            follower.Tick(1);
            Assert.AreEqual(RouteFollowerStatus.Completed, follower.Status);
        }

        [UnityTest]
        public IEnumerator ExternalMovementCannotCompleteAnOldCheckpoint()
        {
            var backend = root.AddComponent<TweenMovement>();
            var controller = root.AddComponent<MovementController>();
            Assert.IsTrue(controller.SetSystem(backend));
            var follower = root.AddComponent<RouteFollower>();
            follower.ManualTick = true;
            var route = Child("route").AddComponent<WaypointRoute>();
            route.transform.position = Vector3.right * 10;
            route.AddWaypoint(route.transform);
            follower.SetRoute(route);
            int reached = 0;
            follower.WaypointReached += (_, __) => reached++;
            Assert.IsTrue(follower.Play());
            Assert.IsTrue(controller.MoveTo(Vector3.left));
            Assert.IsFalse(controller.FollowTarget(root.transform, float.PositiveInfinity));
            double timeout = Time.realtimeSinceStartupAsDouble + 3;
            while (controller.Status != MovementStatus.Arrived && Time.realtimeSinceStartupAsDouble < timeout)
                yield return null;
            Assert.AreEqual(MovementStatus.Arrived, controller.Status);
            follower.Tick(1);
            Assert.AreEqual(0, reached);
            Assert.AreEqual(RouteFailure.MovementInterrupted, follower.Failure);
        }

        [Test]
        public void MoveAndUndoRestoreHiddenLayoutItems()
        {
            var grid = root.AddComponent<PlacementGrid>();
            var prefab = Child("chair").AddComponent<PlacementObject>();
            var layout = new PlacementLayout(grid, root.transform,
                new Dictionary<string, PlacementObject> { { "chair", prefab } });
            Assert.IsTrue(layout.TryPlace("chair", Vector2Int.zero, Vector2Int.one));
            var original = layout.GetObject(0);
            original.gameObject.SetActive(false);
            Assert.IsTrue(layout.TryMove(0, Vector2Int.right, 1));
            Assert.IsTrue(original.gameObject.activeInHierarchy);
            original.gameObject.SetActive(false);
            Assert.IsTrue(layout.Undo());
            Assert.AreSame(original, layout.GetObject(0));
            Assert.IsTrue(original.gameObject.activeInHierarchy);
            Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(Vector2Int.zero, Vector2Int.one));
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(Vector2Int.right, Vector2Int.one));
        }

        [Test]
        public void LayoutRollsBackWhenRemovalDisablesParent()
        {
            var grid = root.AddComponent<PlacementGrid>();
            var parent = Child("parent");
            var prefab = Child("chair").AddComponent<PlacementObject>();
            var layout = new PlacementLayout(grid, parent.transform,
                new Dictionary<string, PlacementObject> { { "chair", prefab } });
            Assert.IsTrue(layout.TryPlace("chair", Vector2Int.zero, Vector2Int.one));
            var before = layout.SaveJson();
            var original = layout.GetObject(0);
            var probe = original.gameObject.AddComponent<ReviewCallbackItem>();
            probe.Disabled = () => parent.SetActive(false);
            Assert.IsFalse(layout.TryRemove(0));
            Assert.IsFalse(parent.activeSelf);
            probe.Disabled = null;
            parent.SetActive(true);
            Assert.AreEqual(before, layout.SaveJson());
            Assert.AreSame(original, layout.GetObject(0));
            Assert.AreSame(parent.transform, original.transform.parent);
            Assert.IsTrue(original.gameObject.activeInHierarchy);
            Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(Vector2Int.zero, Vector2Int.one));
            Assert.IsTrue(layout.Undo());
            Assert.AreEqual(0, layout.Count);
        }

        [Test]
        public void RestoreStopsClockAndRetainsOriginalBaseline()
        {
            var tween = root.AddComponent<TweenAnimator>();
            Field(tween, "tracks").SetValue(tween, new List<TransformTweenTrack>
            {
                new TransformTweenTrack { To = Vector3.right, Duration = 1 }
            });
            tween.Play();
            Assert.IsTrue(tween.IsPlaying);
            tween.Evaluate(0.5f);
            Assert.Greater(root.transform.localPosition.x, 0);
            Assert.IsFalse(tween.Prepare());
            tween.Restore();
            Assert.IsFalse(tween.IsPlaying);
            Assert.AreEqual(Vector3.zero, root.transform.localPosition);
        }

        [TestCase(false, AudioDataLoadState.Loading, true)]
        [TestCase(false, AudioDataLoadState.Failed, false)]
        [TestCase(false, AudioDataLoadState.Loaded, false)]
        [TestCase(true, AudioDataLoadState.Loaded, true)]
        public void FeedbackWaitsOnlyForPendingOrPlayingAudio(bool playing, AudioDataLoadState state, bool expected)
        {
            var method = typeof(AudioManager).GetMethod("KeepsFeedbackAlive", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { playing, state }));
        }

        [Test]
        public void DestroyedLoopSourceDoesNotBlockReplay()
        {
            var previous = AudioManager.Instance;
            var clip = AudioClip.Create("test", 4410, 1, 44100, false);
            try
            {
                var first = Child("first").AddComponent<AudioSource>();
                var second = Child("second").AddComponent<AudioSource>();
                var host = Child("manager");
                host.SetActive(false);
                var manager = host.AddComponent<AudioManager>();
                manager.loopSources = new[] { first, second };
                host.SetActive(true);
                manager.PlayLoop(clip);
                Assert.AreSame(clip, first.clip);
                Object.DestroyImmediate(first);
                manager.PlayLoop(clip);
                Assert.AreSame(clip, second.clip);
                manager.StopLoop(clip);
            }
            finally
            {
                Object.DestroyImmediate(clip);
                AudioManager.Instance = previous;
            }
        }

        [UnityTest]
        public IEnumerator HiddenNestedCanvasCancelsArrivals()
        {
            var canvas = Child("overlay").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var nested = Child("nested", canvas.transform).AddComponent<Canvas>();
            var target = (RectTransform)Child("target", nested.transform).transform;
            var host = Child("manager", canvas.transform);
            host.SetActive(false);
            var manager = host.AddComponent<RewardFlyManager>();
            Field(manager, "capacity").SetValue(manager, 1);
            Field(manager, "prefab").SetValue(manager, Child("icon").AddComponent<RewardFlyView>());
            host.SetActive(true);
            int arrivals = 0;
            manager.IconArrived += _ => arrivals++;
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            try
            {
                Assert.AreEqual(1, manager.ShowScreen(Vector2.zero, target, sprite, 1));
                nested.enabled = false;
                double timeout = Time.realtimeSinceStartupAsDouble + 3;
                while (manager.ActiveCount > 0 && Time.realtimeSinceStartupAsDouble < timeout)
                    yield return null;
                Assert.AreEqual(0, manager.ActiveCount);
                Assert.AreEqual(0, arrivals);
                Assert.AreEqual(0, manager.ShowScreen(Vector2.zero, target, sprite, 1));
            }
            finally { Object.DestroyImmediate(sprite); }
        }

        [UnityTest]
        public IEnumerator ReenabledScalerUsesCurrentAspectThreshold()
        {
            var host = Child("canvas");
            host.SetActive(false);
            var fitter = host.AddComponent<CanvasScalerFitter>();
            var scaler = host.GetComponent<CanvasScaler>();
            fitter.width = 1;
            fitter.height = 100000;
            host.SetActive(true);
            yield return null;
            Assert.AreEqual(1f, scaler.matchWidthOrHeight);
            host.SetActive(false);
            fitter.width = 100000;
            fitter.height = 1;
            host.SetActive(true);
            yield return null;
            Assert.AreEqual(0f, scaler.matchWidthOrHeight);
        }

        [Test]
        public void ThrowingLanguageListenerCannotSkipNextListener()
        {
            const string key = "FrameWork.Localization.Language";
            var hadPreference = PlayerPrefs.HasKey(key);
            var preference = PlayerPrefs.GetInt(key);
            var previous = LocalizationManager.CurrentLanguage;
            var next = previous == SystemLanguage.English ? SystemLanguage.French : SystemLanguage.English;
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var type = typeof(LocalizationManager);
            var translations = type.GetField("translations", flags);
            var active = type.GetField("active", flags);
            var oldTable = translations.GetValue(null);
            var oldActive = active.GetValue(null);
            int calls = 0;
            void Fail(SystemLanguage _) => throw new InvalidOperationException("Review language failure");
            void Count(SystemLanguage _) => calls++;
            try
            {
                translations.SetValue(null, new Dictionary<SystemLanguage, Dictionary<string, string>>
                {
                    [next] = new Dictionary<string, string>()
                });
                LocalizationManager.LanguageChanged += Fail;
                LocalizationManager.LanguageChanged += Count;
                LogAssert.Expect(LogType.Exception, new Regex("Review language failure"));
                Assert.IsTrue(LocalizationManager.SetLanguage(next));
                Assert.AreEqual(1, calls);
            }
            finally
            {
                LocalizationManager.LanguageChanged -= Fail;
                LocalizationManager.LanguageChanged -= Count;
                translations.SetValue(null, oldTable);
                active.SetValue(null, oldActive);
                type.GetField("currentLanguage", flags).SetValue(null, previous);
                if (hadPreference) PlayerPrefs.SetInt(key, preference);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}

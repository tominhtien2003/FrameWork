using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class CoreBaseStage1Tests
    {
        private sealed class FakeSaveContributor : ISaveContributor
        {
            public string SaveKey { get; }
            public int SaveVersion { get; }
            public string State { get; set; }
            public int LastRestoredVersion { get; private set; }
            public bool WasReset { get; private set; }
            public Func<string> CustomCapture { get; set; }

            public FakeSaveContributor(string key, int version = 1, string initial = "")
            {
                SaveKey = key;
                SaveVersion = version;
                State = initial;
            }

            public string CaptureState() => CustomCapture != null ? CustomCapture() : State;

            public void RestoreState(string payload, int version)
            {
                State = payload;
                LastRestoredVersion = version;
                WasReset = false;
            }

            public void ResetState()
            {
                State = string.Empty;
                WasReset = true;
            }
        }

        private sealed class RecordingFlowListener : IGameFlowListener
        {
            public int CallCount { get; private set; }
            public GameFlowState LastPrev { get; private set; }
            public GameFlowState LastCurr { get; private set; }
            public Action<GameFlowState, GameFlowState> OnChanged { get; set; }

            public void OnGameFlowStateChanged(GameFlowState previous, GameFlowState current)
            {
                CallCount++;
                LastPrev = previous;
                LastCurr = current;
                OnChanged?.Invoke(previous, current);
            }
        }

        private sealed class DummyDamageable : IDamageable
        {
            public float MaxHp { get; }
            public float CurrentHp { get; private set; }
            public bool IsAlive => CurrentHp > 0f;

            public DummyDamageable(float maxHp)
            {
                MaxHp = maxHp;
                CurrentHp = maxHp;
            }

            public float TakeDamage(in DamageInfo damage)
            {
                if (!IsAlive || damage.Amount <= 0f) return 0f;
                float effective = damage.IsCritical ? damage.Amount * 2f : damage.Amount;
                float lost = Mathf.Min(CurrentHp, effective);
                CurrentHp -= lost;
                return lost;
            }
        }

        [Test]
        public void ManualTimeSource_AdvancesAndValidates()
        {
            var time = new ManualTimeSource(initialUtcSeconds: 1000, initialElapsedTime: 0);
            time.Advance(1.5f, timeScale: 2f);
            Assert.AreEqual(1.5f, time.UnscaledDeltaTime, 0.0001f);
            Assert.AreEqual(3.0f, time.DeltaTime, 0.0001f);
            Assert.AreEqual(3.0, time.ElapsedTime, 0.0001);
            Assert.AreEqual(1001L, time.UtcNowSeconds);

            Assert.Throws<ArgumentOutOfRangeException>(() => time.Advance(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => time.Advance(1f, -1f));
        }

        [Test]
        public void SeededGameRandom_IsDeterministic()
        {
            var a = new SeededGameRandom(123456);
            var b = new SeededGameRandom(123456);

            for (int i = 0; i < 64; i++)
            {
                Assert.AreEqual(a.NextInt(0, 1000), b.NextInt(0, 1000));
                Assert.AreEqual(a.NextFloat(), b.NextFloat());
            }

            Assert.AreEqual(a.State, b.State);
            Assert.IsFalse(a.Chance(0f));
            Assert.IsTrue(a.Chance(1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => a.NextInt(5, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => a.Range(10f, 5f));
        }

        [Test]
        public void DamageInfo_AppliesCriticalAndClampsHp()
        {
            IDamageable target = new DummyDamageable(100f);
            float lost1 = target.TakeDamage(new DamageInfo(30f, isCritical: true, sourceId: 1));
            Assert.AreEqual(60f, lost1, 0.0001f);
            Assert.AreEqual(40f, target.CurrentHp, 0.0001f);
            Assert.IsTrue(target.IsAlive);

            float lost2 = target.TakeDamage(new DamageInfo(99f));
            Assert.AreEqual(40f, lost2, 0.0001f);
            Assert.IsFalse(target.IsAlive);
            Assert.AreEqual(0f, target.TakeDamage(new DamageInfo(10f)));
        }

        [Test]
        public void SaveContributorHost_CapturesRestoresAndMigratesOnMemoryStore()
        {
            var store = new MemoryKeyValueStore();
            var walletV1 = new FakeSaveContributor("wallet", version: 1, initial: "{\"gold\":50}");
            var hostV1 = new SaveContributorHost();
            hostV1.Register(walletV1);
            hostV1.CaptureAll(store);

            Assert.AreEqual("1", store.GetString("wallet" + SaveContributorHost.VersionSuffix));

            var migrations = new SaveMigrationPipeline()
                .Register("wallet", 1, 2, p => p.Replace("\"gold\"", "\"coins\""))
                .Register("wallet", 2, 3, p => p + "|v3");

            var walletV3 = new FakeSaveContributor("wallet", version: 3);
            var settings = new FakeSaveContributor("settings", version: 1, initial: "default");
            var hostV3 = new SaveContributorHost(migrations);
            hostV3.Register(walletV3);
            hostV3.Register(settings);

            hostV3.RestoreAll(store);

            Assert.AreEqual("{\"coins\":50}|v3", walletV3.State);
            Assert.AreEqual(3, walletV3.LastRestoredVersion);
            Assert.IsTrue(settings.WasReset);
        }

        [Test]
        public void SaveContributorHost_RejectsDowngradeMissingMigrationAndBadKeys()
        {
            var store = new MemoryKeyValueStore();
            var hostV3 = new SaveContributorHost();
            hostV3.Register(new FakeSaveContributor("meta", version: 3, initial: "v3"));
            hostV3.CaptureAll(store);

            var hostV2 = new SaveContributorHost();
            hostV2.Register(new FakeSaveContributor("meta", version: 2));
            Assert.Throws<InvalidOperationException>(() => hostV2.RestoreAll(store));

            var hostV4NoPipeline = new SaveContributorHost();
            hostV4NoPipeline.Register(new FakeSaveContributor("meta", version: 4));
            Assert.Throws<InvalidDataException>(() => hostV4NoPipeline.RestoreAll(store));

            Assert.Throws<ArgumentException>(() => hostV3.Register(new FakeSaveContributor("bad.__ver", 1)));
            Assert.Throws<InvalidOperationException>(() => hostV3.Register(new FakeSaveContributor("meta", 1)));

            var nullContributor = new FakeSaveContributor("null_test", 1) { CustomCapture = () => null };
            var nullHost = new SaveContributorHost();
            nullHost.Register(nullContributor);
            Assert.Throws<InvalidDataException>(() => nullHost.CaptureAll(store));
        }

        [Test]
        public async Task SaveContributorHost_PersistsWithSaveService()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "fw_stage1_" + Guid.NewGuid().ToString("N"));
            try
            {
                var save = new SaveService(tempRoot, "stage1_test");
                await save.LoadAsync();

                var progress = new FakeSaveContributor("progress", version: 1, initial: "level=5");
                var host = new SaveContributorHost();
                host.Register(progress);
                host.CaptureAll(save);
                await save.SaveAsync();

                var reload = new SaveService(tempRoot, "stage1_test");
                await reload.LoadAsync();
                var loadedProgress = new FakeSaveContributor("progress", version: 1);
                var reloadHost = new SaveContributorHost();
                reloadHost.Register(loadedProgress);
                reloadHost.RestoreAll(reload);

                Assert.AreEqual("level=5", loadedProgress.State);
            }
            finally
            {
                if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            }
        }

        [Test]
        public void GameFlowController_EnforcesValidTransitionsAndTracksState()
        {
            var flow = new GameFlowController();
            var listener = new RecordingFlowListener();
            flow.AddListener(listener);

            Assert.AreEqual(GameFlowState.Boot, flow.CurrentState);
            Assert.IsFalse(flow.TryTransitionTo(GameFlowState.Win));
            Assert.Throws<InvalidOperationException>(() => flow.TransitionTo(GameFlowState.Pause));

            flow.ReturnToMenu();
            flow.StartLevel(2);
            flow.BeginCountdown();
            flow.Tick(1.2f);
            Assert.AreEqual(1.2f, flow.ElapsedInState, 0.0001f);

            flow.BeginPlaying();
            Assert.AreEqual(0f, flow.ElapsedInState, 0.0001f);
            flow.Pause();
            flow.Tick(5f);
            Assert.AreEqual(0f, flow.ElapsedInState, 0.0001f);

            flow.Resume();
            flow.CompleteLose();
            flow.RequestRevive();
            Assert.AreEqual(1, flow.ReviveCount);

            flow.BeginPlaying();
            flow.CompleteWin();
            flow.AdvanceNextLevel();
            Assert.AreEqual(3, flow.CurrentLevel);
            Assert.AreEqual(GameFlowState.NextLevel, listener.LastCurr);
            Assert.AreEqual(GameFlowState.Win, listener.LastPrev);
        }

        [Test]
        public void GameFlowController_AllowsListenerRemovalDuringNotification()
        {
            var flow = new GameFlowController();
            var listener = new RecordingFlowListener();
            listener.OnChanged = (_, __) => flow.RemoveListener(listener);
            flow.AddListener(listener);

            flow.ReturnToMenu();
            Assert.AreEqual(1, listener.CallCount);
            flow.StartLevel(0);
            Assert.AreEqual(1, listener.CallCount);
        }

        [Test]
        public void ManualInputReader_PollsAndResetsSnapshot()
        {
            IInputReader reader = new ManualInputReader(InputProfile.TapDragSwipe);
            var manual = (ManualInputReader)reader;
            var swipe = new SwipeEvent(Vector2.zero, new Vector2(100f, 0f), SwipeDirection.Right, 100f, 0.2f);
            manual.SetNext(new InputSnapshot(
                new Vector2(0.5f, -0.5f),
                new PointerSample(true, false, false, new Vector2(10f, 20f), new Vector2(2f, 3f)),
                swipe,
                hasSwipe: true,
                confirmPressed: true,
                cancelPressed: false,
                pausePressed: false));

            reader.Poll(0.016f);
            Assert.IsTrue(reader.Current.HasSwipe);
            Assert.AreEqual(SwipeDirection.Right, reader.Current.Swipe.Direction);
            Assert.IsTrue(reader.Current.ConfirmPressed);

            reader.ResetState();
            Assert.IsFalse(reader.Current.HasSwipe);
            Assert.IsFalse(reader.Current.ConfirmPressed);
            Assert.AreEqual(Vector2.zero, reader.Current.Move);
        }

        [Test]
        public void UnityInputReader_ResetsVirtualMoveSafely()
        {
            var reader = new UnityInputReader(InputProfile.Joystick);
            reader.VirtualMove = new Vector2(3f, 4f);
            reader.Poll(0.016f);
            Assert.AreEqual(1f, reader.Current.Move.magnitude, 0.0001f);

            reader.ResetState();
            Assert.AreEqual(Vector2.zero, reader.VirtualMove);
            Assert.AreEqual(Vector2.zero, reader.Current.Move);
        }
    }
}

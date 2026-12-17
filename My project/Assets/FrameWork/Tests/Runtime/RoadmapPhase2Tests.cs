using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class RoadmapPhase2Tests
    {
        private string root;
        private sealed class Cloud : ICloudProfile
        {
            public string Snapshot;
            public Task UploadAsync(string profile, string snapshot, long revision, System.Threading.CancellationToken token)
                => throw new NotSupportedException();
            public Task<string> DownloadAsync(string profile, System.Threading.CancellationToken token)
                => Task.FromResult(Snapshot);
        }

        [Test]
        public async Task RestoreRequiresExplicitCloudProfileBeforeReplacingLocalData()
        {
            var save = Open();
            await save.LoadAsync();
            save.Set("level", "5");
            await save.SaveAsync();
            var before = File.ReadAllText(save.FilePath);
            var cloud = new Cloud { Snapshot = "{\"version\":1,\"revision\":9,\"items\":[]}" };
            await ExpectFailure<InvalidOperationException>(() => save.RestoreCloudAsync(cloud));
            Assert.AreEqual(before, File.ReadAllText(save.FilePath));
            Assert.AreEqual("5", save.Get("level"));
            Assert.IsFalse(save.Dirty);
            cloud.Snapshot = "{\"version\":2,\"profile\":\"alice\",\"revision\":9,\"items\":[{\"key\":\"level\",\"value\":\"8\"}]}";
            await save.RestoreCloudAsync(cloud);
            var loaded = Open();
            await loaded.LoadAsync();
            Assert.AreEqual(9, loaded.Revision);
            Assert.AreEqual("8", loaded.Get("level"));
        }
        [Test]
        public async Task FailedCloudCommitPreservesLiveProfile()
        {
            var save = Open();
            await save.LoadAsync();
            save.Set("level", "5");
            await save.SaveAsync();
            var other = Open();
            await other.LoadAsync();
            other.Set("level", "6");
            await other.SaveAsync();
            var cloud = new Cloud { Snapshot = "{\"version\":2,\"profile\":\"alice\",\"revision\":9,\"items\":[]}" };
            await ExpectFailure<InvalidOperationException>(() => save.RestoreCloudAsync(cloud));
            Assert.AreEqual(1, save.Revision);
            Assert.AreEqual("5", save.Get("level"));
            Assert.IsFalse(save.Dirty);
            await save.LoadAsync();
            Assert.AreEqual("6", save.Get("level"));
        }

        private SaveService Open(string profile = "alice") => new SaveService(root, profile);

        [SetUp]
        public void CreateTemporaryRoot()
        {
            root = Path.Combine(Application.temporaryCachePath, "fw-save-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
        }

        [TearDown]
        public void RemoveTemporaryRoot()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        // Await through Unity's synchronization context, including calls that fail before returning a Task.
        private static async Task ExpectFailure<T>(Func<Task> action) where T : Exception
        {
            try { await action(); }
            catch (T) { return; }
            Assert.Fail("Expected " + typeof(T).Name);
        }

        [TestCase("../bob")]
        [TestCase("alice/bob")]
        [TestCase("")]
        public void RejectsInvalidProfileIds(string id)
        {
            Assert.Throws<ArgumentException>(() => Open(id));
        }

        [Test]
        public async Task FirstRunAndRoundTripIsolateProfilesAndReset()
        {
            var alice = Open();
            var bob = Open("bob");
            await alice.LoadAsync();
            await bob.LoadAsync();
            Assert.AreNotEqual(alice.FilePath, bob.FilePath);
            Assert.AreEqual("none", alice.Get("label", "none"));
            Assert.IsFalse(alice.Recovered);
            const string value = "Đăng nhập\n\"ngày 1\"";
            alice.Set("label", value);
            Assert.IsTrue(alice.Dirty);
            await alice.SaveAsync();
            Assert.IsFalse(alice.Dirty);
            bob.Set("label", "other");
            await bob.SaveAsync();
            var restored = Open();
            await restored.LoadAsync();
            Assert.AreEqual(value, restored.Get("label"));
            restored.Reset();
            Assert.IsNull(restored.Get("label"));
            await restored.SaveAsync();
            var empty = Open();
            await empty.LoadAsync();
            Assert.IsNull(empty.Get("label"));
            var second = Open("bob");
            await second.LoadAsync();
            Assert.AreEqual("other", second.Get("label"));
        }

        [Test]
        public async Task AutoSaveWaitsForIntervalAndSkipsCleanProfile()
        {
            var save = Open();
            await save.LoadAsync();
            save.Set("stage", "7");
            Assert.IsFalse(await save.AutoSaveAsync(0.25f, 1f));
            Assert.IsTrue(save.Dirty);
            Assert.IsTrue(await save.AutoSaveAsync(0.75f, 1f));
            Assert.IsFalse(save.Dirty);
            Assert.IsFalse(await save.AutoSaveAsync(2f, 1f));
            var restored = Open();
            await restored.LoadAsync();
            Assert.AreEqual("7", restored.Get("stage"));
        }

        [Test]
        public async Task StaleWriterCannotReplaceNewerRevision()
        {
            var writer = Open();
            await writer.LoadAsync();
            writer.Set("level", "1");
            await writer.SaveAsync();
            var stale = Open();
            await stale.LoadAsync();
            writer.Set("level", "2");
            await writer.SaveAsync();
            stale.Set("level", "3");
            await ExpectFailure<InvalidOperationException>(() => stale.SaveAsync());
            Assert.IsTrue(stale.Dirty);
            var restored = Open();
            await restored.LoadAsync();
            Assert.AreEqual("2", restored.Get("level"));
        }

        [Test]
        public async Task CorruptPrimaryRecoversPreviousCompleteSnapshot()
        {
            var writer = Open();
            await writer.LoadAsync();
            writer.Set("level", "10");
            await writer.SaveAsync();
            writer.Set("level", "11");
            await writer.SaveAsync();
            Assert.IsTrue(File.Exists(writer.FilePath + ".bak"));
            File.WriteAllText(writer.FilePath, "{");
            var restored = Open();
            await restored.LoadAsync();
            Assert.IsTrue(restored.Recovered);
            Assert.AreEqual("10", restored.Get("level"));
            restored.Set("level", "12");
            await restored.SaveAsync();
            var reopened = Open();
            await reopened.LoadAsync();
            Assert.AreEqual("12", reopened.Get("level"));
            Assert.IsFalse(reopened.Recovered);
        }

        [Test]
        public async Task CorruptPrimaryAndBackupArePreserved()
        {
            var save = Open();
            File.WriteAllText(save.FilePath, "{");
            File.WriteAllText(save.FilePath + ".bak", "[");
            await ExpectFailure<InvalidDataException>(() => save.LoadAsync());
            Assert.AreEqual("{", File.ReadAllText(save.FilePath));
            Assert.AreEqual("[", File.ReadAllText(save.FilePath + ".bak"));
        }

        [Serializable]
        private sealed class Header
        {
            public int version = 0;
            public string profile = null;
        }

        [Test]
        public async Task VersionOneUpgradesOnNextWriteWithoutLosingValues()
        {
            var save = Open();
            File.WriteAllText(save.FilePath,
                "{\"version\":1,\"revision\":3,\"items\":[{\"key\":\"level\",\"value\":\"19\"}]}");
            await save.LoadAsync();
            Assert.AreEqual("19", save.Get("level"));
            save.Set("money", "200");
            await save.SaveAsync();
            var header = JsonUtility.FromJson<Header>(File.ReadAllText(save.FilePath));
            Assert.AreEqual(2, header.version);
            Assert.AreEqual("alice", header.profile);
            var restored = Open();
            await restored.LoadAsync();
            Assert.AreEqual("19", restored.Get("level"));
            Assert.AreEqual("200", restored.Get("money"));
        }

        [Test]
        public async Task FutureSchemaCannotBeSilentlyDowngraded()
        {
            var save = Open();
            const string future = "{\"version\":3,\"profile\":\"alice\",\"revision\":9,\"items\":[]}";
            File.WriteAllText(save.FilePath, future);
            await ExpectFailure<InvalidOperationException>(() => save.LoadAsync());
            Assert.AreEqual(future, File.ReadAllText(save.FilePath));
        }

        [Test]
        public async Task ImportLegacyCopiesWithoutRemovingOriginalPreferences()
        {
            var save = Open();
            await save.LoadAsync();
            string prefix = Guid.NewGuid().ToString("N") + ".";
            string money = prefix + "user_money", level = prefix + "user_level", coin = prefix + "coin";
            try
            {
                PlayerPrefs.SetInt(money, 817);
                PlayerPrefs.SetInt(coin, 1);
                PlayerPrefs.SetString(level, "invalid");
                Assert.Throws<InvalidDataException>(() => save.ImportLegacy(prefix));
                Assert.IsNull(save.Get("money"));
                Assert.IsNull(save.Get("level"));
                Assert.IsFalse(save.Dirty);
                Assert.AreEqual("invalid", PlayerPrefs.GetString(level));
                PlayerPrefs.SetString(level, "bad");
                Assert.Throws<InvalidDataException>(() => save.ImportLegacy(prefix));
                Assert.IsFalse(save.Dirty);
                PlayerPrefs.DeleteKey(level);
                PlayerPrefs.SetInt(level, 27);
                save.ImportLegacy(prefix);
                Assert.AreEqual("817", save.Get("money"));
                Assert.AreEqual("27", save.Get("level"));
                Assert.AreEqual(817, PlayerPrefs.GetInt(money));
                Assert.AreEqual(27, PlayerPrefs.GetInt(level));
                PlayerPrefs.DeleteKey(money);
                save.ImportLegacy(prefix);
                await save.SaveAsync();
                var loaded = Open();
                await loaded.LoadAsync();
                Assert.AreEqual("817", loaded.Get("money"));
                var fallback = Open("bob");
                await fallback.LoadAsync();
                fallback.ImportLegacy(prefix);
                Assert.AreEqual("1", fallback.Get("money"));
            }
            finally
            {
                PlayerPrefs.DeleteKey(money);
                PlayerPrefs.DeleteKey(level);
                PlayerPrefs.DeleteKey(coin);
            }
        }

        [Test]
        public void InvalidConfigDoesNotReplacePreviouslyAppliedValues()
        {
            var store = new ConfigStore();
            Assert.IsTrue(store.Apply("{\"items\":[{\"key\":\"season\",\"value\":\"spring\"}]}"));
            Assert.AreEqual("spring", store.Get("season"));
            Assert.AreEqual("fallback", store.Get("missing", "fallback"));
            Assert.IsFalse(store.Apply("{"));
            Assert.AreEqual("spring", store.Get("season"));
        }

        [Test]
        public async Task MissingSceneIsRejectedBeforeChangingActiveScene()
        {
            var scenes = new SceneService();
            var before = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            await ExpectFailure<ArgumentException>(() => scenes.LoadAsync("fw-missing-" + Guid.NewGuid().ToString("N"), true));
            Assert.AreEqual(before, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        [Test]
        public async Task ResourceCacheRetainsSharedAssetUntilLastLeaseIsDisposed()
        {
            var service = new ResourceService();
            var first = await service.LoadAsync<BadgeCatalog>(BadgeCatalog.ResourcePath);
            try
            {
                using (var second = await service.LoadAsync<BadgeCatalog>(BadgeCatalog.ResourcePath))
                {
                    Assert.IsTrue(first.Value != null);
                    Assert.AreSame(first.Value, second.Value);
                    Assert.AreEqual(1, service.Count);
                    first.Dispose();
                    Assert.AreEqual(1, service.Count);
                    Assert.IsTrue(second.Value != null);
                }
                Assert.AreEqual(0, service.Count);
            }
            finally { first.Dispose(); }
        }

        [Test]
        public async Task MissingResourceDoesNotLeaveCacheEntry()
        {
            var service = new ResourceService();
            await ExpectFailure<KeyNotFoundException>(() =>
                service.LoadAsync<BadgeCatalog>("fw-missing-" + Guid.NewGuid().ToString("N")));
            Assert.AreEqual(0, service.Count);
        }
    }
}

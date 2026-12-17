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
            const string money = "user_money", level = "user_level";
            bool hadMoney = PlayerPrefs.HasKey(money), hadLevel = PlayerPrefs.HasKey(level);
            int oldMoney = PlayerPrefs.GetInt(money), oldLevel = PlayerPrefs.GetInt(level);
            try
            {
                PlayerPrefs.SetInt(money, 817);
                PlayerPrefs.SetInt(level, 27);
                save.ImportLegacy();
                Assert.AreEqual("817", save.Get("money"));
                Assert.AreEqual("27", save.Get("level"));
                Assert.AreEqual(817, PlayerPrefs.GetInt(money));
                Assert.AreEqual(27, PlayerPrefs.GetInt(level));
            }
            finally
            {
                if (hadMoney) PlayerPrefs.SetInt(money, oldMoney);
                else PlayerPrefs.DeleteKey(money);
                if (hadLevel) PlayerPrefs.SetInt(level, oldLevel);
                else PlayerPrefs.DeleteKey(level);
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

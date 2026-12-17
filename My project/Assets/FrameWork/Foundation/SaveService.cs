using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FrameWork
{
    public interface ICloudProfile
    {
        Task UploadAsync(string profile, string snapshot, long expectedRevision, CancellationToken token);
        Task<string> DownloadAsync(string profile, CancellationToken token);
    }

    /// <summary>Mỗi instance thuộc một profile. Gọi API trên main thread, I/O chạy nền.</summary>
    public sealed class SaveService
    {
        [Serializable] private sealed class Row { public string key, value; }
        [Serializable] private sealed class Document
        {
            public int version;
            public string profile;
            public long revision;
            public Row[] items;
        }

        private static readonly object Disk = new object();
        private readonly SemaphoreSlim operations = new SemaphoreSlim(1, 1);
        private Dictionary<string, string> values = new Dictionary<string, string>();
        private string observed, backup;
        private bool ready, loading;
        private long changes;
        private float elapsed;
        public string FilePath { get; }
        public string Profile { get; }
        public long Revision { get; private set; }
        public bool Dirty { get; private set; }
        public bool Recovered { get; private set; }

        public SaveService(string profile) : this(Path.Combine(Application.persistentDataPath, "Profiles"), profile) { }

        public SaveService(string root, string profile)
        {
            if (string.IsNullOrWhiteSpace(root)) throw new ArgumentException(nameof(root));
            if (string.IsNullOrEmpty(profile) || profile.Length > 80) throw new ArgumentException(nameof(profile));
            foreach (char c in profile)
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_') throw new ArgumentException(nameof(profile));
            Profile = profile;
            FilePath = Path.Combine(Path.GetFullPath(root), "profile-" + profile + ".json");
        }

        private static string Read(string path)
        {
            try { return File.ReadAllText(path); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        private Document Parse(string json, out Dictionary<string,string> result)
        {
            result = new Dictionary<string,string>();
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Empty profile");
            Document doc;
            try { doc = JsonUtility.FromJson<Document>(json); }
            catch (ArgumentException ex) { throw new InvalidDataException("Invalid profile", ex); }
            if (doc != null && doc.version > 2) throw new InvalidOperationException("Newer profile version");
            if (doc == null || doc.version < 1 || doc.revision < 0 || doc.items == null)
                throw new InvalidDataException("Invalid profile schema");
            if ((doc.version >= 2 || !string.IsNullOrEmpty(doc.profile)) && doc.profile != Profile)
                throw new InvalidOperationException("Different profile");
            foreach (var item in doc.items)
                if (item == null || string.IsNullOrWhiteSpace(item.key) || item.value == null ||
                    !result.TryAdd(item.key, item.value)) throw new InvalidDataException("Invalid profile entry");
            return doc;
        }

        public async Task LoadAsync()
        {
            await operations.WaitAsync();
            try
            {
                if (Dirty) throw new InvalidOperationException("Save unsaved changes before reload.");
                loading = true;
                var pair = await Task.Run(() =>
                {
                    lock (Disk) return (main: Read(FilePath), copy: Read(FilePath + ".bak"));
                });
                bool recovered = false;
                var next = new Dictionary<string,string>();
                Document doc = null;
                if (pair.main != null || pair.copy != null)
                {
                    try { doc = Parse(pair.main, out next); }
                    catch (InvalidDataException) when (pair.copy != null)
                    {
                        doc = Parse(pair.copy, out next);
                        recovered = true;
                    }
                }
                observed = pair.main;
                backup = pair.copy;
                Revision = doc?.revision ?? 0;
                values = next;
                ready = true;
                elapsed = 0;
                Recovered = recovered;
                Dirty = recovered || doc?.version == 1;
            }
            finally { loading = false; operations.Release(); }
        }

        private void RequireLoaded()
        {
            if (!ready || loading) throw new InvalidOperationException("Await LoadAsync first.");
        }

        public string Get(string key, string fallback = null)
        {
            RequireLoaded();
            return values.TryGetValue(key, out var value) ? value : fallback;
        }

        public void Set(string key, string value)
        {
            RequireLoaded();
            if (string.IsNullOrWhiteSpace(key) || value == null) throw new ArgumentException(nameof(key));
            if (Get(key) == value) return;
            values[key] = value;
            Dirty = true;
            changes++;
        }

        public void Reset()
        {
            RequireLoaded();
            values.Clear();
            Dirty = true;
            changes++;
        }

        public void ImportLegacy()
        {
            RequireLoaded();
            foreach (string key in new[] { "user_money", "user_level", "setting_music", "setting_sfx", "setting_vibrate" })
            {
                string target = key.StartsWith("user_", StringComparison.Ordinal) ? key.Substring(5) : key;
                if (!values.ContainsKey(target) && PlayerPrefs.HasKey(key)) Set(target, PlayerPrefs.GetInt(key).ToString());
            }
            if (!values.ContainsKey("money") && PlayerPrefs.HasKey("coin")) Set("money", PlayerPrefs.GetInt("coin").ToString());
        }

        public async Task<bool> AutoSaveAsync(float delta, float interval)
        {
            if (!(delta >= 0) || !(interval > 0) || float.IsInfinity(delta + interval)) throw new ArgumentOutOfRangeException();
            if (!Dirty || (elapsed += delta) < interval) return false;
            await SaveAsync();
            return true;
        }

        private string Snapshot(long revision)
        {
            var rows = new Row[values.Count];
            int i = 0;
            foreach (var item in values) rows[i++] = new Row { key = item.Key, value = item.Value };
            return JsonUtility.ToJson(new Document { version = 2, revision = revision, profile = Profile, items = rows });
        }

        public async Task SaveAsync()
        {
            await operations.WaitAsync();
            try
            {
                RequireLoaded();
                if (!Dirty) return;
                long captured = changes, revision = checked(Revision + 1);
                string json = Snapshot(revision);
                await Task.Run(() =>
                {
                    lock (Disk)
                    {
                        if (Read(FilePath) != observed || Read(FilePath + ".bak") != backup)
                            throw new InvalidOperationException("Profile changed on disk.");
                        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                        string temp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                        try
                        {
                            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            {
                                var bytes = System.Text.Encoding.UTF8.GetBytes(json);
                                stream.Write(bytes, 0, bytes.Length);
                                stream.Flush(true);
                            }
                            if (observed == null) File.Move(temp, FilePath);
                            else File.Replace(temp, FilePath, Recovered ? null : FilePath + ".bak");
                        }
                        finally { if (File.Exists(temp)) File.Delete(temp); }
                    }
                });
                if (!Recovered && observed != null) backup = observed;
                observed = json;
                Revision = revision;
                Recovered = false;
                elapsed = 0;
                Dirty = changes != captured;
            }
            finally { operations.Release(); }
        }

        public async Task UploadAsync(ICloudProfile cloud, long remoteRevision, CancellationToken token = default)
        {
            await SaveAsync();
            if (observed == null || Dirty) throw new InvalidOperationException("No stable snapshot");
            await cloud.UploadAsync(Profile, observed, remoteRevision, token);
        }

        public async Task RestoreCloudAsync(ICloudProfile cloud, CancellationToken token = default)
        {
            RequireLoaded();
            long revision = Revision;
            var json = await cloud.DownloadAsync(Profile, token);
            token.ThrowIfCancellationRequested();
            var doc = Parse(json, out var next);
            if (Dirty || loading || revision != Revision || doc.revision <= Revision)
                throw new InvalidOperationException("Cloud conflict");
            values = next;
            Revision = doc.revision - 1;
            changes++;
            Dirty = true;
            await SaveAsync();
        }
    }
}

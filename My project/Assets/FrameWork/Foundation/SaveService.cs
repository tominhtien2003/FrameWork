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

        public void ImportLegacy() => ImportLegacy(string.Empty);

        public void ImportLegacy(string sourcePrefix)
        {
            RequireLoaded();
            if (sourcePrefix == null) throw new ArgumentNullException(nameof(sourcePrefix));
            var pending = new Dictionary<string, string>();
            void Stage(string source, string target)
            {
                string key = sourcePrefix + source;
                if (values.ContainsKey(target) || pending.ContainsKey(target) || !PlayerPrefs.HasKey(key)) return;
                int value = PlayerPrefs.GetInt(key, int.MinValue);
                if (value != PlayerPrefs.GetInt(key, int.MaxValue) || !string.IsNullOrEmpty(PlayerPrefs.GetString(key, "")))
                    throw new InvalidDataException("Expected integer PlayerPrefs key: " + key);
                pending.Add(target, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            Stage("user_money", "money");
            Stage("coin", "money");
            Stage("user_level", "level");
            Stage("setting_music", "setting_music");
            Stage("setting_sfx", "setting_sfx");
            Stage("setting_vibrate", "setting_vibrate");
            foreach (var pair in pending) Set(pair.Key, pair.Value);
        }

        public async Task<bool> AutoSaveAsync(float delta, float interval)
        {
            if (!(delta >= 0) || !(interval > 0) || float.IsInfinity(delta + interval)) throw new ArgumentOutOfRangeException();
            if (!Dirty || (elapsed += delta) < interval) return false;
            await SaveAsync();
            return true;
        }

        private string Snapshot(long revision, Dictionary<string, string> source)
        {
            var rows = new Row[source.Count];
            int i = 0;
            foreach (var item in source) rows[i++] = new Row { key = item.Key, value = item.Value };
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
                await PersistAsync(Snapshot(revision, values), revision);
                Dirty = changes != captured;
            }
            finally { operations.Release(); }
        }

        private async Task PersistAsync(string json, long revision)
        {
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
            await operations.WaitAsync(token);
            try
            {
                if (doc.profile != Profile || Dirty || revision != Revision || doc.revision <= Revision)
                    throw new InvalidOperationException("Cloud conflict");
                // Chỉ công bố dữ liệu cloud sau khi ghi thành công. Không nhận chỉnh sửa trong lúc thay profile.
                loading = true;
                await PersistAsync(Snapshot(doc.revision, next), doc.revision);
                values = next;
                changes++;
            }
            finally { loading = false; operations.Release(); }
        }
    }
}

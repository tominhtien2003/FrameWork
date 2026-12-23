using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace FrameWork
{
    /// <summary>
    /// Điều phối các ISaveContributor cùng ghi/đọc trên một SaveService duy nhất,
    /// kèm kiểm tra version và chạy SaveMigrationPipeline trước khi Restore.
    /// </summary>
    public sealed class SaveContributorHost
    {
        public const string VersionSuffix = ".__ver";

        private readonly List<ISaveContributor> _contributors = new List<ISaveContributor>();
        private readonly HashSet<string> _keys = new HashSet<string>(StringComparer.Ordinal);
        private readonly SaveMigrationPipeline _migrations;

        public int Count => _contributors.Count;

        public SaveContributorHost(SaveMigrationPipeline migrations = null)
        {
            _migrations = migrations;
        }

        public void Register(ISaveContributor contributor)
        {
            if (contributor == null) throw new ArgumentNullException(nameof(contributor));
            if (string.IsNullOrWhiteSpace(contributor.SaveKey))
                throw new ArgumentException("Contributor SaveKey must not be empty.", nameof(contributor));
            if (contributor.SaveKey.EndsWith(VersionSuffix, StringComparison.Ordinal))
                throw new ArgumentException($"Contributor SaveKey must not end with reserved suffix '{VersionSuffix}'.", nameof(contributor));
            if (contributor.SaveVersion < 1)
                throw new ArgumentOutOfRangeException(nameof(contributor), "SaveVersion must be >= 1.");
            if (!_keys.Add(contributor.SaveKey))
                throw new InvalidOperationException($"Duplicate SaveContributor key: '{contributor.SaveKey}'.");

            _contributors.Add(contributor);
        }

        public bool Unregister(ISaveContributor contributor)
        {
            if (contributor == null) return false;
            if (!_keys.Remove(contributor.SaveKey)) return false;
            for (int i = 0; i < _contributors.Count; i++)
            {
                if (ReferenceEquals(_contributors[i], contributor))
                {
                    _contributors.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public void CaptureAll(SaveService save)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            for (int i = 0; i < _contributors.Count; i++)
            {
                var c = _contributors[i];
                string payload = c.CaptureState();
                if (payload == null)
                    throw new InvalidDataException($"Contributor '{c.SaveKey}' returned null state payload.");
                save.Set(c.SaveKey, payload);
                save.Set(c.SaveKey + VersionSuffix, c.SaveVersion.ToString(CultureInfo.InvariantCulture));
            }
        }

        public void RestoreAll(SaveService save)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            for (int i = 0; i < _contributors.Count; i++)
            {
                var c = _contributors[i];
                string payload = save.Get(c.SaveKey);
                if (payload == null)
                {
                    c.ResetState();
                    continue;
                }

                int storedVersion = ReadVersion(c.SaveKey, save.Get(c.SaveKey + VersionSuffix));
                if (storedVersion > c.SaveVersion)
                    throw new InvalidOperationException($"Stored version v{storedVersion} for '{c.SaveKey}' is newer than supported v{c.SaveVersion}.");

                if (storedVersion < c.SaveVersion)
                {
                    if (_migrations == null)
                        throw new InvalidDataException($"No SaveMigrationPipeline provided to migrate '{c.SaveKey}' from v{storedVersion} to v{c.SaveVersion}.");
                    payload = _migrations.Migrate(c.SaveKey, payload, storedVersion, c.SaveVersion);
                }

                c.RestoreState(payload, c.SaveVersion);
            }
        }

        public void ResetAll()
        {
            for (int i = 0; i < _contributors.Count; i++)
                _contributors[i].ResetState();
        }

        public void CaptureAll(IKeyValueStore store)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            for (int i = 0; i < _contributors.Count; i++)
            {
                var c = _contributors[i];
                string payload = c.CaptureState();
                if (payload == null)
                    throw new InvalidDataException($"Contributor '{c.SaveKey}' returned null state payload.");
                store.SetString(c.SaveKey, payload);
                store.SetString(c.SaveKey + VersionSuffix, c.SaveVersion.ToString(CultureInfo.InvariantCulture));
            }
        }

        public void RestoreAll(IKeyValueStore store)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            for (int i = 0; i < _contributors.Count; i++)
            {
                var c = _contributors[i];
                string payload = store.GetString(c.SaveKey);
                if (payload == null)
                {
                    c.ResetState();
                    continue;
                }

                int storedVersion = ReadVersion(c.SaveKey, store.GetString(c.SaveKey + VersionSuffix));
                if (storedVersion > c.SaveVersion)
                    throw new InvalidOperationException($"Stored version v{storedVersion} for '{c.SaveKey}' is newer than supported v{c.SaveVersion}.");

                if (storedVersion < c.SaveVersion)
                {
                    if (_migrations == null)
                        throw new InvalidDataException($"No SaveMigrationPipeline provided to migrate '{c.SaveKey}' from v{storedVersion} to v{c.SaveVersion}.");
                    payload = _migrations.Migrate(c.SaveKey, payload, storedVersion, c.SaveVersion);
                }

                c.RestoreState(payload, c.SaveVersion);
            }
        }

        private static int ReadVersion(string saveKey, string raw)
        {
            if (string.IsNullOrEmpty(raw)) return 1;
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int version) || version < 1)
                throw new InvalidDataException($"Invalid stored version '{raw}' for '{saveKey}'.");
            return version;
        }
    }
}

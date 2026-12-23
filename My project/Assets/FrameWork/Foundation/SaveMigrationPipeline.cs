using System;
using System.Collections.Generic;
using System.IO;

namespace FrameWork
{
    /// <summary>
    /// Pipeline nâng cấp payload theo từng bước version cho từng SaveKey.
    /// Đảm bảo không bỏ bước, không lặp vô hạn và báo lỗi rõ khi thiếu step.
    /// </summary>
    public sealed class SaveMigrationPipeline
    {
        private readonly struct StepKey : IEquatable<StepKey>
        {
            public readonly string SaveKey;
            public readonly int FromVersion;

            public StepKey(string saveKey, int fromVersion)
            {
                SaveKey = saveKey;
                FromVersion = fromVersion;
            }

            public bool Equals(StepKey other) =>
                FromVersion == other.FromVersion && string.Equals(SaveKey, other.SaveKey, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is StepKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked { return ((SaveKey != null ? StringComparer.Ordinal.GetHashCode(SaveKey) : 0) * 397) ^ FromVersion; }
            }
        }

        private sealed class Step
        {
            public int ToVersion;
            public Func<string, string> Migrate;
        }

        private readonly Dictionary<StepKey, Step> _steps = new Dictionary<StepKey, Step>();

        public SaveMigrationPipeline Register(string saveKey, int fromVersion, int toVersion, Func<string, string> migrate)
        {
            if (string.IsNullOrWhiteSpace(saveKey)) throw new ArgumentException("saveKey must not be empty.", nameof(saveKey));
            if (fromVersion < 1) throw new ArgumentOutOfRangeException(nameof(fromVersion));
            if (toVersion <= fromVersion) throw new ArgumentOutOfRangeException(nameof(toVersion), "toVersion must be greater than fromVersion.");
            if (migrate == null) throw new ArgumentNullException(nameof(migrate));

            var key = new StepKey(saveKey, fromVersion);
            if (_steps.ContainsKey(key))
                throw new InvalidOperationException($"Duplicate migration step for '{saveKey}' from v{fromVersion}.");

            _steps.Add(key, new Step { ToVersion = toVersion, Migrate = migrate });
            return this;
        }

        public string Migrate(string saveKey, string payload, int fromVersion, int targetVersion)
        {
            if (string.IsNullOrWhiteSpace(saveKey)) throw new ArgumentException(nameof(saveKey));
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            if (fromVersion > targetVersion)
                throw new InvalidOperationException($"Cannot downgrade '{saveKey}' from v{fromVersion} to v{targetVersion}.");
            if (fromVersion == targetVersion) return payload;

            int currentVersion = fromVersion;
            string currentPayload = payload;
            const int maxHops = 128;

            for (int hop = 0; hop < maxHops && currentVersion < targetVersion; hop++)
            {
                if (!_steps.TryGetValue(new StepKey(saveKey, currentVersion), out var step))
                    throw new InvalidDataException($"Missing migration step for '{saveKey}' from v{currentVersion} towards v{targetVersion}.");

                if (step.ToVersion > targetVersion)
                    throw new InvalidDataException($"Migration step for '{saveKey}' v{currentVersion}->v{step.ToVersion} overshoots target v{targetVersion}.");

                string nextPayload = step.Migrate(currentPayload);
                if (nextPayload == null)
                    throw new InvalidDataException($"Migration step for '{saveKey}' v{currentVersion}->v{step.ToVersion} returned null.");

                currentPayload = nextPayload;
                currentVersion = step.ToVersion;
            }

            if (currentVersion != targetVersion)
                throw new InvalidDataException($"Migration for '{saveKey}' exceeded step limit before reaching v{targetVersion}.");

            return currentPayload;
        }
    }
}

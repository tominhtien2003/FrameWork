using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Backend lưu trữ key-value tối giản, cho phép chuyển đổi giữa PlayerPrefs, SaveService và Memory.</summary>
    public interface IKeyValueStore
    {
        bool HasKey(string key);
        string GetString(string key, string fallback = null);
        void SetString(string key, string value);
        void DeleteKey(string key);
        void Flush();
    }

    /// <summary>Adapter PlayerPrefs cho game nhỏ hoặc giai đoạn chuyển tiếp.</summary>
    public sealed class PlayerPrefsKeyValueStore : IKeyValueStore
    {
        public bool HasKey(string key) => !string.IsNullOrEmpty(key) && PlayerPrefs.HasKey(key);

        public string GetString(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key) || !PlayerPrefs.HasKey(key)) return fallback;
            return PlayerPrefs.GetString(key, fallback);
        }

        public void SetString(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key) || value == null) throw new ArgumentException(nameof(key));
            PlayerPrefs.SetString(key, value);
        }

        public void DeleteKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            PlayerPrefs.DeleteKey(key);
        }

        public void Flush() => PlayerPrefs.Save();
    }

    /// <summary>Store trong RAM phục vụ unit test và mô phỏng sạch.</summary>
    public sealed class MemoryKeyValueStore : IKeyValueStore
    {
        private readonly Dictionary<string, string> _data = new Dictionary<string, string>(StringComparer.Ordinal);
        public int FlushCount { get; private set; }

        public bool HasKey(string key) => key != null && _data.ContainsKey(key);

        public string GetString(string key, string fallback = null)
        {
            if (key == null) return fallback;
            return _data.TryGetValue(key, out var value) ? value : fallback;
        }

        public void SetString(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key) || value == null) throw new ArgumentException(nameof(key));
            _data[key] = value;
        }

        public void DeleteKey(string key)
        {
            if (key == null) return;
            _data.Remove(key);
        }

        public void Flush() => FlushCount++;
    }
}

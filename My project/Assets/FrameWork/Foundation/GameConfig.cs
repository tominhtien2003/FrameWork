using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(menuName = "FrameWork/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Tooltip("Các giá trị mặc định. Mỗi mã chỉ xuất hiện một lần.")]
        public ConfigStore.Item[] items = Array.Empty<ConfigStore.Item>();
        public ConfigStore CreateStore()
        {
            var store = new ConfigStore();
            if (!store.Apply(JsonUtility.ToJson(new ConfigStore.Data { items = items })))
                throw new InvalidOperationException("Invalid config");
            return store;
        }
    }

    public sealed class ConfigStore
    {
        [Serializable] public sealed class Item
        {
            [Tooltip("Mã cấu hình duy nhất.")] public string key;
            [Tooltip("Giá trị lưu dạng chuỗi.")] public string value;
        }
        [Serializable] internal sealed class Data { public Item[] items; }
        private Dictionary<string,string> values = new Dictionary<string,string>();
        public string Get(string key, string fallback = null) => values.TryGetValue(key, out var result) ? result : fallback;
        public bool Apply(string json, Func<string,string,bool> validate = null)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            Data data;
            try { data = JsonUtility.FromJson<Data>(json); }
            catch (ArgumentException) { return false; }
            if (data?.items == null) return false;
            var next = new Dictionary<string,string>(values);
            var seen = new HashSet<string>();
            foreach (var row in data.items)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.key) || row.value == null || !seen.Add(row.key)
                    || (validate != null && !validate(row.key, row.value))) return false;
                next[row.key] = row.value;
            }
            values = next;
            return true;
        }
    }
}

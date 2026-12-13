using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>One inventory profile. All operations run on Unity's main thread.</summary>
    public sealed class InventoryService
    {
        [Serializable] private sealed class Receipt
        {
            public string source;
            public int id;
            public string payload;
        }

        [Serializable] private sealed class Snapshot
        {
            public int version;
            public List<TaskReward> items;
            public List<Receipt> receipts;
        }

        private readonly string key;
        private readonly Dictionary<string, int> limits = new Dictionary<string, int>(StringComparer.Ordinal);
        private Dictionary<string, int> balances = new Dictionary<string, int>(StringComparer.Ordinal);
        private Dictionary<string, Receipt> receipts = new Dictionary<string, Receipt>(StringComparer.Ordinal);
        private string saved;
        private bool notifying;
        public int Capacity { get; }
        public int UsedSlots { get; private set; }
        public event Action Changed;

        public InventoryService(string saveKey, int capacity, IReadOnlyDictionary<string, int> stackLimits)
        {
            if (string.IsNullOrWhiteSpace(saveKey)) throw new ArgumentException(nameof(saveKey));
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (stackLimits == null) throw new ArgumentNullException(nameof(stackLimits));
            key = saveKey;
            Capacity = capacity;
            foreach (var pair in stackLimits)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value <= 0) throw new ArgumentException(nameof(stackLimits));
                limits.Add(pair.Key, pair.Value);
            }
            if (!PlayerPrefs.HasKey(key)) return;
            saved = PlayerPrefs.GetString(key);
            var snapshot = new Snapshot();
            try { JsonUtility.FromJsonOverwrite(saved, snapshot); }
            catch (ArgumentException error) { throw new InvalidOperationException("Invalid inventory JSON.", error); }
            if (snapshot.version != 1 || snapshot.items == null || snapshot.receipts == null)
                throw new InvalidOperationException("Unsupported inventory snapshot.");
            foreach (var item in snapshot.items)
                if (item == null || item.Amount <= 0 || string.IsNullOrEmpty(item.Key) ||
                    !limits.ContainsKey(item.Key) || !balances.TryAdd(item.Key, item.Amount))
                    throw new InvalidOperationException("Invalid inventory item.");
            foreach (var entry in snapshot.receipts)
                if (entry == null || string.IsNullOrWhiteSpace(entry.source) || entry.id <= 0 ||
                    string.IsNullOrEmpty(entry.payload) || !receipts.TryAdd(entry.source, entry))
                    throw new InvalidOperationException("Invalid reward receipt.");
            long slots = CountSlots(balances);
            if (slots > Capacity) throw new InvalidOperationException("Saved inventory exceeds configured capacity.");
            UsedSlots = (int)slots;
        }

        internal bool ContainsDefinition(string key) => limits.ContainsKey(key);
        public int GetAmount(string item) => item != null && balances.TryGetValue(item, out int value) ? value : 0;

        public bool TryAdd(string item, int amount) => amount > 0 && Change(item, amount);
        public bool TrySpend(string item, int amount) => amount > 0 && Change(item, -amount);

        private bool Change(string item, int delta)
        {
            if (item == null || !limits.ContainsKey(item)) return false;
            long sum = (long)GetAmount(item) + delta;
            if (sum < 0 || sum > int.MaxValue) return false;
            var next = new Dictionary<string, int>(balances);
            if (sum == 0) next.Remove(item);
            else next[item] = (int)sum;
            return Commit(next, receipts);
        }

        private long CountSlots(Dictionary<string, int> items)
        {
            long slots = 0;
            foreach (var item in items) slots += 1L + (item.Value - 1) / limits[item.Key];
            return slots;
        }

        internal GrantResult Grant(string source, PendingReward pending)
        {
            if (string.IsNullOrWhiteSpace(source) || source == key || pending == null ||
                pending.Id <= 0 || pending.Rewards == null || !IsCurrent()) return GrantResult.Rejected;
            foreach (var item in pending.Rewards)
                if (item == null || item.Amount <= 0 || item.Key == null || !limits.ContainsKey(item.Key))
                    return GrantResult.Rejected;

            string payload = JsonUtility.ToJson(pending);
            if (receipts.TryGetValue(source, out var last) && pending.Id <= last.id)
                return pending.Id == last.id && payload == last.payload ? GrantResult.AlreadyApplied : GrantResult.Rejected;

            var next = new Dictionary<string, int>(balances);
            foreach (var item in pending.Rewards)
            {
                next.TryGetValue(item.Key, out int current);
                if (item.Amount > int.MaxValue - current) return GrantResult.Rejected;
                next[item.Key] = current + item.Amount;
            }
            var updated = new Dictionary<string, Receipt>(receipts)
            {
                [source] = new Receipt { source = source, id = pending.Id, payload = payload }
            };
            return Commit(next, updated) ? GrantResult.Applied : GrantResult.Rejected;
        }

        // Reject stale writers instead of overwriting a newer profile.
        private bool IsCurrent() => saved == null ? !PlayerPrefs.HasKey(key) : saved == PlayerPrefs.GetString(key);

        private bool Commit(Dictionary<string, int> next, Dictionary<string, Receipt> updated)
        {
            long slots = CountSlots(next);
            if (notifying || slots > Capacity || !IsCurrent()) return false;
            var snapshot = new Snapshot
            {
                version = 1, items = new List<TaskReward>(next.Count), receipts = new List<Receipt>(updated.Values)
            };
            foreach (var item in next) snapshot.items.Add(new TaskReward { Key = item.Key, Amount = item.Value });
            string json = JsonUtility.ToJson(snapshot);
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
            saved = json;
            balances = next;
            receipts = updated;
            UsedSlots = (int)slots;
            notifying = true;
            try { RewardJournal.Notify(Changed); }
            finally { notifying = false; }
            return true;
        }
    }
}

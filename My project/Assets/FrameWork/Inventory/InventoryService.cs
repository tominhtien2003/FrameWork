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
            public int period;
            public long offlineUtc;
            public bool away;
        }

        [Serializable] private sealed class Snapshot
        {
            public int version;
            public List<TaskReward> items;
            public List<Receipt> receipts;
            public List<LedgerEntry> history;
        }

        [Serializable] public struct LedgerEntry
        {
            public string source, item;
            public int delta, balance;
        }

        private List<LedgerEntry> history = new List<LedgerEntry>();
        public int HistoryCount => history.Count;
        public LedgerEntry GetHistory(int newestFirst) => history[history.Count - 1 - newestFirst];
        public bool HasReceipt(string source) => receipts.ContainsKey(source);
        private readonly string key;
        private readonly Dictionary<string, int> limits = new Dictionary<string, int>(StringComparer.Ordinal);
        private Dictionary<string, int> balances = new Dictionary<string, int>(StringComparer.Ordinal);
        private Dictionary<string, Receipt> receipts = new Dictionary<string, Receipt>(StringComparer.Ordinal);
        private readonly Snapshot buffer = new Snapshot { version = 1, items = new List<TaskReward>(), receipts = new List<Receipt>() };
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
                    string.IsNullOrEmpty(entry.payload) || (entry.payload == "offline.v1" && entry.offlineUtc <= 0) ||
                    (entry.payload == "exchange.v1" && entry.period < 0) || !receipts.TryAdd(entry.source, entry))
                    throw new InvalidOperationException("Invalid reward receipt.");
            if (snapshot.history != null) history = snapshot.history;
            long slots = CountSlots(balances);
            if (slots > Capacity) throw new InvalidOperationException("Saved inventory exceeds configured capacity.");
            UsedSlots = (int)slots;
        }

        public bool ContainsDefinition(string key) => key != null && limits.ContainsKey(key);
        public int GetAmount(string item) => item != null && balances.TryGetValue(item, out int value) ? value : 0;

        public bool TryAdd(string item, int amount) => amount > 0 && Change(item, amount);
        public bool TrySpend(string item, int amount) => amount > 0 && Change(item, -amount);

        public bool TryCraft(IReadOnlyDictionary<string,int> cost, IReadOnlyDictionary<string,int> output)
            => Exchange(null, 0, cost, output, 0);

        private const string ExchangePrefix = "fw.exchange/";
        private const string OfflinePrefix = "fw.offline/";

        public long LastOfflineUtc(string source) =>
            receipts.TryGetValue(OfflinePrefix + source, out var receipt) ? receipt.offlineUtc : 0L;

        public bool TryCreditOffline(string source, long expectedUtc, long nowUtc, string item, int amount)
        {
            if (string.IsNullOrWhiteSpace(source) || expectedUtc < 0 || nowUtc <= expectedUtc ||
                item == null || !limits.ContainsKey(item) || (expectedUtc == 0 ? amount != 0 : amount < 0)) return false;
            string name = OfflinePrefix + source;
            if (receipts.TryGetValue(name, out var previous) && previous.payload != "offline.v1") return false;
            if ((previous?.offlineUtc ?? 0L) != expectedUtc) return false;
            if (previous != null && previous.away != (amount > 0)) return false;
            int current = GetAmount(item);
            if (amount > int.MaxValue - current) return false;
            var next = new Dictionary<string, int>(balances);
            if (amount > 0) next[item] = current + amount;
            var updated = new Dictionary<string, Receipt>(receipts)
            {
                [name] = new Receipt { source = name, id = 1, offlineUtc = nowUtc, payload = "offline.v1",
                    away = previous != null && amount == 0 }
            };
            return Commit(next, updated, name);
        }

        public int LastExchange(string source, int period = 0) =>
            receipts.TryGetValue(ExchangePrefix + source, out var entry) && entry.payload == "exchange.v1" &&
            entry.period == period ? entry.id : 0;

        public bool TryExchange(string source, int id, IReadOnlyDictionary<string,int> cost, IReadOnlyDictionary<string,int> output, int period = 0)
        {
            if (string.IsNullOrWhiteSpace(source) || period < 0 || id <= 0 || LastExchange(source, period) != id - 1) return false;
            if (receipts.TryGetValue(ExchangePrefix + source, out var prior) &&
                (prior.payload != "exchange.v1" || period < prior.period)) return false;
            return Exchange(ExchangePrefix + source, id, cost, output, period);
        }

        private bool Exchange(string source, int id, IReadOnlyDictionary<string,int> cost, IReadOnlyDictionary<string,int> output, int period)
        {
            var initial = balances;
            if (cost == null || output == null || cost.Count == 0 || output.Count == 0) return false;
            var next = new Dictionary<string,int>(balances);
            foreach (var pair in cost)
            {
                if (pair.Key == null || pair.Value <= 0 || !next.TryGetValue(pair.Key, out int current) || current < pair.Value) return false;
                if (current == pair.Value) next.Remove(pair.Key);
                else next[pair.Key] = current - pair.Value;
            }
            foreach (var pair in output)
            {
                if (pair.Key == null || !limits.ContainsKey(pair.Key) || pair.Value <= 0) return false;
                next.TryGetValue(pair.Key, out int current);
                if (current > int.MaxValue - pair.Value) return false;
                next[pair.Key] = current + pair.Value;
            }
            if (initial != balances) return false;
            if (source == null) return Commit(next, receipts);
            var updated = new Dictionary<string, Receipt>(receipts)
            {
                [source] = new Receipt { source = source, id = id, period = period, payload = "exchange.v1" }
            };
            return Commit(next, updated, source);
        }

        private bool Change(string item, int delta)
        {
            if (item == null || !limits.TryGetValue(item, out int stackLimit)) return false;
            int current = GetAmount(item);
            long sum = (long)current + delta;
            if (sum < 0 || sum > int.MaxValue) return false;

            // Reject an add that needs too many slots before copying the profile.
            if (delta > 0 && UsedSlots + StackSlots((int)sum, stackLimit) - StackSlots(current, stackLimit) > Capacity)
                return false;

            var next = new Dictionary<string, int>(balances);
            if (sum == 0) next.Remove(item);
            else next[item] = (int)sum;
            return Commit(next, receipts);
        }

        private long CountSlots(Dictionary<string, int> items)
        {
            long slots = 0;
            foreach (var item in items) slots += StackSlots(item.Value, limits[item.Key]);
            return slots;
        }

        private static long StackSlots(int amount, int stackLimit) => amount == 0 ? 0L : 1L + (amount - 1) / stackLimit;

        internal GrantResult Grant(string source, PendingReward pending)
        {
            if (string.IsNullOrWhiteSpace(source) || source == key || pending == null ||
                pending.Id <= 0 || pending.Rewards == null || !IsCurrent()) return GrantResult.Rejected;
            foreach (var item in pending.Rewards)
                if (item == null || item.Amount <= 0 || item.Key == null || !limits.ContainsKey(item.Key))
                    return GrantResult.Rejected;

            string payload = JsonUtility.ToJson(pending);
            if (receipts.TryGetValue(source, out var last) &&
                (last.payload == "exchange.v1" || last.payload == "offline.v1")) return GrantResult.Rejected;
            if (last != null && pending.Id <= last.id)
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
            return Commit(next, updated, source) ? GrantResult.Applied : GrantResult.Rejected;
        }

        // Reject stale writers instead of overwriting a newer profile.
        private bool IsCurrent() => saved == null ? !PlayerPrefs.HasKey(key) : saved == PlayerPrefs.GetString(key);

        private bool Commit(Dictionary<string, int> next, Dictionary<string, Receipt> updated, string source = "inventory")
        {
            long slots = CountSlots(next);
            if (notifying || slots > Capacity || !IsCurrent()) return false;
            buffer.receipts.Clear();
            buffer.receipts.AddRange(updated.Values);
            int index = 0;
            foreach (var item in next)
            {
                if (index == buffer.items.Count) buffer.items.Add(new TaskReward());
                var row = buffer.items[index++];
                row.Key = item.Key;
                row.Amount = item.Value;
            }
            if (index < buffer.items.Count) buffer.items.RemoveRange(index, buffer.items.Count - index);
            var ledger = buffer.history ??= new List<LedgerEntry>(101);
            ledger.Clear();
            ledger.AddRange(history);
            foreach (var item in next)
            {
                int delta = item.Value - GetAmount(item.Key);
                if (delta != 0) ledger.Add(new LedgerEntry { source = source, item = item.Key, delta = delta, balance = item.Value });
            }
            foreach (var item in balances)
                if (!next.ContainsKey(item.Key)) ledger.Add(new LedgerEntry { source = source, item = item.Key, delta = -item.Value });
            if (ledger.Count > 100) ledger.RemoveRange(0, ledger.Count - 100);
            string json = JsonUtility.ToJson(buffer);
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
            saved = json;
            buffer.history = history;
            history = ledger;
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

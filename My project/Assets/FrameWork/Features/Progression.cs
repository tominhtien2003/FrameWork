using System;
using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>Ngưỡng XP tích lũy bắt đầu từ cấp 2.</summary>
    public sealed class Progression
    {
        readonly int[] thresholds;
        readonly int levelsPerRank;
        public long Xp { get; private set; }
        public int Level { get; private set; } = 1;
        public int Rank => 1 + (Level - 1) / levelsPerRank;

        public Progression(int[] thresholds, int levelsPerRank = 5)
        {
            if (thresholds == null) throw new ArgumentNullException(nameof(thresholds));
            if (levelsPerRank <= 0) throw new ArgumentOutOfRangeException(nameof(levelsPerRank));
            this.levelsPerRank = levelsPerRank;
            this.thresholds = (int[])thresholds.Clone();
            int previous = 0;
            foreach (int value in thresholds)
            {
                if (value <= previous) throw new ArgumentException("XP thresholds must increase", nameof(thresholds));
                previous = value;
            }
        }

        public void AddXp(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Xp = checked(Xp + amount);
            while (Level <= thresholds.Length && Xp >= thresholds[Level - 1]) Level++;
        }

        public bool IsUnlocked(int level) => level > 0 && Level >= level;
    }

    /// <summary>Dành một item chỉ tăng cho mỗi nhánh nâng cấp. Gửi lại cùng expectedLevel sẽ bị từ chối.</summary>
    public sealed class UpgradeService
    {
        readonly InventoryService inventory;
        public UpgradeService(InventoryService inventory) =>
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

        public bool TryUpgrade(string levelItem, int expectedLevel, string currency, int cost, int maxLevel)
        {
            if (string.IsNullOrWhiteSpace(levelItem) || string.IsNullOrWhiteSpace(currency) ||
                currency == levelItem || expectedLevel < 0 || expectedLevel >= maxLevel || cost <= 0 ||
                inventory.GetAmount(levelItem) != expectedLevel) return false;
            return inventory.TryCraft(new Dictionary<string,int> { [currency] = cost },
                new Dictionary<string,int> { [levelItem] = 1 });
        }
    }

    public sealed class LootTable
    {
        public readonly struct Entry
        {
            public readonly string Group, Item;
            public readonly int Weight;
            public readonly bool Rare;
            public Entry(string group, string item, int weight, bool rare = false)
            {
                Group = group;
                Item = item;
                Weight = weight;
                Rare = rare;
            }
        }

        sealed class Pool
        {
            public readonly List<Entry> Entries = new List<Entry>();
            public int Total, RareTotal, Misses;
        }

        readonly Random random;
        readonly int pity;
        readonly Dictionary<string, Pool> groups = new Dictionary<string, Pool>(StringComparer.Ordinal);

        /// <summary>pity bằng 0 tắt bảo đảm. Mỗi nhóm đếm số lần trượt riêng trong phiên.</summary>
        public LootTable(int seed, int pity, params Entry[] entries)
        {
            if (pity < 0) throw new ArgumentOutOfRangeException(nameof(pity));
            if (entries == null || entries.Length == 0) throw new ArgumentException(nameof(entries));
            random = new Random(seed);
            this.pity = pity;
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Group) || string.IsNullOrWhiteSpace(entry.Item) || entry.Weight <= 0)
                    throw new ArgumentException(nameof(entries));
                if (!groups.TryGetValue(entry.Group, out var pool)) groups.Add(entry.Group, pool = new Pool());
                pool.Total = checked(pool.Total + entry.Weight);
                if (entry.Rare) pool.RareTotal += entry.Weight;
                pool.Entries.Add(entry);
            }
            foreach (var pool in groups.Values)
                if (pity > 0 && pool.RareTotal == 0) throw new ArgumentException("Pity requires rare items in each group");
        }

        public string Roll(string group)
        {
            if (!groups.TryGetValue(group, out var pool)) throw new ArgumentException(nameof(group));
            bool forced = pity > 0 && pool.Misses >= pity - 1;
            int roll = random.Next(forced ? pool.RareTotal : pool.Total);
            foreach (var entry in pool.Entries)
            {
                if (forced && !entry.Rare) continue;
                roll -= entry.Weight;
                if (roll >= 0) continue;
                pool.Misses = entry.Rare || pity == 0 ? 0 : pool.Misses + 1;
                return entry.Item;
            }
            throw new InvalidOperationException("Invalid loot weights");
        }
    }
}

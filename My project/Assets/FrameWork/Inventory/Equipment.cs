using System;
using System.Collections.Generic;

namespace FrameWork
{
    [Serializable]
    public sealed class ItemInstance
    {
        public string Id { get; }
        public string Key { get; }
        public int Durability { get; private set; }
        public ItemInstance(string key, int durability, string id = null)
        {
            if (string.IsNullOrWhiteSpace(key) || durability < 0 || id != null && string.IsNullOrWhiteSpace(id))
                throw new ArgumentException();
            Key = key;
            Durability = durability;
            Id = id ?? Guid.NewGuid().ToString("N");
        }
        public void Damage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Durability = Math.Max(0, Durability - amount);
        }
    }

    public sealed class Equipment
    {
        private readonly Dictionary<string,ItemInstance> slots = new();
        public ItemInstance Get(string slot) => slots.TryGetValue(slot, out var item) ? item : null;
        public bool TryEquip(string slot, ItemInstance item)
        {
            if (item == null || item.Durability == 0 || string.IsNullOrWhiteSpace(slot) || slots.ContainsKey(slot)) return false;
            foreach (var current in slots.Values) if (current.Id == item.Id) return false;
            slots.Add(slot,item);
            return true;
        }
        public ItemInstance Unequip(string slot)
        {
            var item = Get(slot);
            slots.Remove(slot);
            return item;
        }
    }
}

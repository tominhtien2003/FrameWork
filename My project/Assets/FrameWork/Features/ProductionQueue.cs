using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    public sealed class CraftRecipe
    {
        public string Id { get; }
        public int Seconds { get; }
        readonly Dictionary<string, int> cost, output;

        public CraftRecipe(string id, int seconds, IReadOnlyDictionary<string,int> cost, IReadOnlyDictionary<string,int> output)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(nameof(id));
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            Id = id;
            Seconds = seconds;
            this.cost = Copy(cost);
            this.output = Copy(output);
        }

        static Dictionary<string,int> Copy(IReadOnlyDictionary<string,int> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException(nameof(items));
            var copy = new Dictionary<string,int>(StringComparer.Ordinal);
            foreach (var pair in items)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value <= 0) throw new ArgumentException(nameof(items));
                copy.Add(pair.Key, pair.Value);
            }
            return copy;
        }

        public bool TryCraft(InventoryService inventory) => Seconds == 0 && inventory.TryCraft(cost, output);
        internal bool IsDefined(InventoryService inventory)
        {
            foreach (var key in cost.Keys) if (!inventory.ContainsDefinition(key)) return false;
            foreach (var key in output.Keys) if (!inventory.ContainsDefinition(key)) return false;
            return true;
        }
        internal bool Exchange(InventoryService inventory, string source, int order) =>
            inventory.TryExchange(source, order, cost, output);
    }

    /// <summary>Dùng giây UTC. Mỗi profile sở hữu một hàng đợi cho mỗi key. Lưu Save() sau mỗi thay đổi.</summary>
    public sealed class ProductionQueue
    {
        [Serializable] struct Job
        {
            public int order;
            public string recipe;
            public long ready;
        }

        [Serializable] sealed class Snapshot
        {
            public int version;
            public string source;
            public Job[] jobs;
        }

        readonly InventoryService inventory;
        readonly string source;
        readonly int capacity;
        readonly Dictionary<string,CraftRecipe> catalog = new Dictionary<string,CraftRecipe>(StringComparer.Ordinal);
        Queue<Job> jobs = new Queue<Job>();
        bool busy;
        long tail;
        public int Count => jobs.Count;
        public long ReadyAt => Count == 0 ? 0 : jobs.Peek().ready;

        public ProductionQueue(InventoryService inventory, string key, int capacity, params CraftRecipe[] recipes)
        {
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException(nameof(key));
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (recipes == null || recipes.Length == 0) throw new ArgumentException(nameof(recipes));
            source = "production/" + key;
            this.capacity = capacity;
            foreach (var recipe in recipes)
            {
                if (recipe == null || !recipe.IsDefined(inventory)) throw new ArgumentException(nameof(recipes));
                catalog.Add(recipe.Id, recipe);
            }
        }

        public bool TryEnqueue(string recipeId, long now)
        {
            if (busy || now < 0 || Count >= capacity || recipeId == null ||
                !catalog.TryGetValue(recipeId, out var recipe)) return false;
            long start = Count == 0 ? now : Math.Max(now, tail);
            int last = inventory.LastExchange(source);
            if (start > long.MaxValue - recipe.Seconds || last >= int.MaxValue - Count ||
                (Count > 0 && jobs.Peek().order != last + 1)) return false;
            tail = start + recipe.Seconds;
            jobs.Enqueue(new Job { order = last + Count + 1, recipe = recipeId, ready = tail });
            return true;
        }

        public bool TryCollect(long now)
        {
            if (busy || Count == 0 || now < ReadyAt) return false;
            var job = jobs.Peek();
            busy = true;
            try
            {
                if (!catalog[job.recipe].Exchange(inventory, source, job.order)) return false;
                jobs.Dequeue();
                return true;
            }
            finally { busy = false; }
        }

        public string Save() => JsonUtility.ToJson(new Snapshot { version = 1, source = source, jobs = jobs.ToArray() });

        // Khôi phục vào hàng đợi trống. Nếu ví đã ghi trước khi game thoát, bỏ qua đơn có biên nhận.
        public void Restore(string json)
        {
            if (busy || Count != 0) throw new InvalidOperationException("Restore requires an empty queue.");
            var data = JsonUtility.FromJson<Snapshot>(json);
            if (data == null || data.version != 1 || data.source != source || data.jobs == null)
                throw new ArgumentException(nameof(json));
            var pending = new Queue<Job>();
            int last = inventory.LastExchange(source);
            long previous = 0;
            foreach (var job in data.jobs)
            {
                if (job.order <= 0) throw new ArgumentException(nameof(json));
                if (job.order <= last) continue;
                if (pending.Count >= capacity || job.order != (long)last + pending.Count + 1 ||
                    job.recipe == null || !catalog.TryGetValue(job.recipe, out var recipe) ||
                    job.ready < recipe.Seconds || job.ready - recipe.Seconds < previous)
                    throw new ArgumentException(nameof(json));
                pending.Enqueue(job);
                previous = job.ready;
            }
            jobs = pending;
            tail = previous;
        }
    }
}

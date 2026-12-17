using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    public sealed class WaveSpawner<T> where T : PoolItem
    {
        private readonly ComponentPool<T> pool;
        private readonly List<(T item, ulong lease)> alive;
        private readonly System.Random random;
        private readonly int limit;
        private float interval, wait;
        private Bounds area;
        private bool busy;
        public int Remaining { get; private set; }
        public int Alive
        {
            get
            {
                for (int i = alive.Count - 1; i >= 0; i--)
                    if (pool.LeaseId(alive[i].item) != alive[i].lease) alive.RemoveAt(i);
                return alive.Count;
            }
        }

        public WaveSpawner(ComponentPool<T> pool, int maxAlive, int seed = 1)
        {
            this.pool = pool ?? throw new ArgumentNullException(nameof(pool));
            if (maxAlive < 1) throw new ArgumentOutOfRangeException(nameof(maxAlive));
            limit = Math.Min(maxAlive, pool.Capacity);
            alive = new List<(T,ulong)>(limit);
            random = new System.Random(seed);
        }

        public void StartWave(int count, float interval, Bounds area)
        {
            if (busy) throw new InvalidOperationException();
            if (count < 0 || !(interval >= 0) || float.IsInfinity(interval)) throw new ArgumentOutOfRangeException();
            this.interval = interval;
            this.area = area;
            Remaining = count;
            wait = 0;
        }

        public int Tick(float delta)
        {
            if (busy || !(delta >= 0) || float.IsInfinity(delta) || Remaining == 0) return 0;
            busy = true;
            try
            {
                wait -= delta;
                int spawned = 0;
                int budget = limit - Alive;
                while (Remaining > 0 && wait <= 0 && spawned < budget)
                {
                    if (pool.CountActive >= pool.Capacity || !pool.TryGet(out var item)) break;
                    var offset = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                    item.transform.position = area.min + Vector3.Scale(offset, area.size);
                    alive.Add((item, pool.LeaseId(item)));
                    spawned++;
                    Remaining--;
                    wait += interval;
                }
                if (wait < 0) wait = 0;
                return spawned;
            }
            finally { busy = false; }
        }

        public void Clear()
        {
            if (busy) throw new InvalidOperationException();
            busy = true;
            Remaining = 0;
            try
            {
                while (alive.Count > 0)
                {
                    var entry = alive[alive.Count - 1];
                    alive.RemoveAt(alive.Count - 1);
                    if (pool.LeaseId(entry.item) == entry.lease) pool.Return(entry.item);
                }
            }
            finally { busy = false; }
        }
    }
}

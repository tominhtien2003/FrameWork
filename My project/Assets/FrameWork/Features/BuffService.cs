using System;
using System.Collections.Generic;

namespace FrameWork
{
    public enum BuffPolicy { Refresh, Stack }
    public enum BuffKind { Flat, Percent, Multiply }

    public sealed class BuffService : IDisposable
    {
        private struct Active
        {
            public string Id, Stat;
            public float Remaining;
            public int Handle;
            public BuffKind Kind;
        }

        private readonly List<Active> active = new List<Active>();
        private readonly StatService stats;
        private bool updating;
        public int Count => active.Count;
        public BuffService(StatService stats) => this.stats = stats ?? throw new ArgumentNullException(nameof(stats));

        public int Apply(string id, string stat, float amount, float duration, BuffPolicy policy = BuffPolicy.Refresh,
            int maxStacks = 1, BuffKind kind = BuffKind.Flat)
        {
            if (updating || string.IsNullOrWhiteSpace(id) || !(duration > 0) || float.IsInfinity(duration) ||
                maxStacks <= 0 || float.IsInfinity(amount) || float.IsNaN(amount) || !stats.TryGet(stat, out _)) return 0;
            updating = true;
            try
            {
                int stacks = 0;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var item = active[i];
                    if (item.Id != id) continue;
                    if (item.Stat != stat || item.Kind != kind) return 0;
                    if (policy == BuffPolicy.Refresh)
                    {
                        if (!stats.SetModifierAmount(item.Handle, amount)) { active.RemoveAt(i); continue; }
                        item.Remaining = duration;
                        active[i] = item;
                        return item.Handle;
                    }
                    if (++stacks >= maxStacks) return 0;
                }
                int handle = kind switch
                {
                    BuffKind.Flat => stats.AddFlat(stat, amount, id),
                    BuffKind.Percent => stats.AddPercent(stat, amount, id),
                    BuffKind.Multiply => stats.Multiply(stat, amount, id),
                    _ => throw new ArgumentOutOfRangeException(nameof(kind))
                };
                active.Add(new Active { Id = id, Handle = handle, Stat = stat, Kind = kind, Remaining = duration });
                return handle;
            }
            finally { updating = false; }
        }

        public bool Remove(int handle)
        {
            if (updating) return false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].Handle != handle) continue;
                active.RemoveAt(i);
                updating = true;
                try { return stats.Remove(handle); }
                finally { updating = false; }
            }
            return false;
        }

        public void Tick(float delta)
        {
            if (updating || !(delta > 0) || float.IsInfinity(delta)) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var item = active[i];
                item.Remaining -= delta;
                if (item.Remaining <= 0) Remove(item.Handle);
                else active[i] = item;
            }
        }

        public void Dispose()
        {
            if (updating) throw new InvalidOperationException("Cannot dispose during stat notification.");
            while (active.Count > 0) Remove(active[active.Count - 1].Handle);
        }
    }
}

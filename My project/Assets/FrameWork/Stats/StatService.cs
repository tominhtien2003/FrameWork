using System;
using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>Mỗi nhân vật dùng một StatService. Phần trăm cộng dồn trước khi áp dụng các hệ số nhân.</summary>
    public sealed class StatService
    {
        private enum Kind { Flat, Percent, Multiply }
        private sealed class Entry
        {
            internal string Key;
            internal float Base, Min, Max, Value;
            internal bool Dirty;
            internal Func<StatService,float> Formula;
            internal List<Entry> Dependents;
            internal readonly List<Modifier> Modifiers = new List<Modifier>();
        }

        private struct Modifier
        {
            internal int Id;
            internal Kind Kind;
            internal string Source;
            internal float Amount, Remaining;
        }

        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly List<Entry> order = new List<Entry>();
        private int nextId, timed;
        private bool notifying;
        public event Action<string, float> Changed;
        public bool HasTimedModifiers => timed > 0;

        public void Define(string key, float value, float min = float.MinValue, float max = float.MaxValue)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException(nameof(key));
            Check(value);
            Check(min);
            Check(max);
            if (min > max) throw new ArgumentOutOfRangeException(nameof(min));
            var entry = new Entry { Key = key, Base = value, Min = min, Max = max, Value = Math.Max(min, Math.Min(max, value)) };
            entries.Add(key, entry);
            order.Add(entry);
        }

        /// <summary>Chỉ phụ thuộc vào stat đã khai báo. Hàm tính phải thuần và trả số hữu hạn.</summary>
        public void DefineDerived(string key, string[] dependencies, Func<StatService,float> formula)
        {
            if (formula == null || dependencies == null || dependencies.Length == 0) throw new ArgumentException();
            var unique = new HashSet<string>();
            foreach (var source in dependencies)
                if (source == null || !entries.ContainsKey(source) || !unique.Add(source)) throw new ArgumentException(nameof(dependencies));
            Define(key, formula(this));
            var entry = entries[key];
            entry.Formula = formula;
            foreach (var source in dependencies)
                (entries[source].Dependents ??= new List<Entry>()).Add(entry);
        }

        public float Get(string key) => entries[key].Value;
        public bool TryGet(string key, out float value)
        {
            value = 0;
            if (key == null || !entries.TryGetValue(key, out var entry)) return false;
            value = entry.Value;
            return true;
        }

        public void SetBase(string key, float value)
        {
            Check(value);
            var entry = entries[key];
            if (entry.Formula != null) throw new InvalidOperationException("Derived stat");
            entry.Base = value;
            Recalculate(entry);
            Publish();
        }

        public int AddFlat(string key, float amount, string source = null, float seconds = 0) =>
            Add(key, Kind.Flat, amount, source, seconds);
        public int AddPercent(string key, float amount, string source = null, float seconds = 0) =>
            Add(key, Kind.Percent, amount, source, seconds);
        public int Multiply(string key, float amount, string source = null, float seconds = 0) =>
            Add(key, Kind.Multiply, amount, source, seconds);

        private int Add(string key, Kind kind, float amount, string source, float seconds)
        {
            Check(amount);
            Check(seconds);
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            var entry = entries[key];
            int id = checked(++nextId);
            entry.Modifiers.Add(new Modifier { Id = id, Kind = kind, Amount = amount, Source = source, Remaining = seconds });
            if (seconds > 0) timed++;
            Recalculate(entry);
            Publish();
            return id;
        }

        public bool SetModifierAmount(int handle, float amount)
        {
            Check(amount);
            foreach (var entry in order)
            {
                for (int i = 0; i < entry.Modifiers.Count; i++)
                {
                    var mod = entry.Modifiers[i];
                    if (mod.Id != handle) continue;
                    mod.Amount = amount;
                    entry.Modifiers[i] = mod;
                    Recalculate(entry);
                    Publish();
                    return true;
                }
            }
            return false;
        }

        public bool Remove(int handle)
        {
            if (handle <= 0) return false;
            foreach (var entry in order)
            {
                var list = entry.Modifiers;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Id != handle) continue;
                    if (list[i].Remaining > 0) timed--;
                    list.RemoveAt(i);
                    Recalculate(entry);
                    Publish();
                    return true;
                }
            }
            return false;
        }

        public int ClearSource(string source)
        {
            if (string.IsNullOrEmpty(source)) return 0;
            int count = 0;
            foreach (var entry in order)
            {
                var list = entry.Modifiers;
                int before = list.Count;
                for (int i = before - 1; i >= 0; i--)
                {
                    if (list[i].Source != source) continue;
                    if (list[i].Remaining > 0) timed--;
                    list.RemoveAt(i);
                    count++;
                }
                if (before != list.Count) Recalculate(entry);
            }
            if (count != 0) Publish();
            return count;
        }

        public void Tick(float deltaTime)
        {
            Check(deltaTime);
            if (deltaTime < 0) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (timed == 0 || deltaTime == 0) return;
            int before = timed;
            foreach (var entry in order)
            {
                var list = entry.Modifiers;
                int size = list.Count;
                for (int i = size - 1; i >= 0; i--)
                {
                    var modifier = list[i];
                    if (modifier.Remaining <= 0) continue;
                    modifier.Remaining -= deltaTime;
                    if (modifier.Remaining > 0) list[i] = modifier;
                    else { list.RemoveAt(i); timed--; }
                }
                if (size != list.Count) Recalculate(entry);
            }
            if (timed != before) Publish();
        }

        private static void Check(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
        }

        private void Recalculate(Entry entry)
        {
            double flat = entry.Base, percent = 0, multiplier = 1;
            foreach (var mod in entry.Modifiers)
            {
                switch (mod.Kind)
                {
                    case Kind.Flat: flat += mod.Amount; break;
                    case Kind.Percent: percent += mod.Amount; break;
                    case Kind.Multiply: multiplier = mod.Amount == 0 ? 0 : multiplier * mod.Amount; break;
                }
            }
            double result = flat == 0 || percent == -100 ? 0 : flat * (1 + percent / 100) * multiplier;
            float value = (float)Math.Max(entry.Min, Math.Min(entry.Max, result));
            if (entry.Value == value) return;
            entry.Value = value;
            entry.Dirty = true;
            if (entry.Dependents == null) return;
            foreach (var child in entry.Dependents)
            {
                float next = child.Formula(this);
                Check(next);
                child.Base = next;
                Recalculate(child);
            }
        }

        private void Publish()
        {
            if (notifying) return;
            notifying = true;
            try
            {
                // Phát thay đổi lồng nhau ở lượt kế, tránh đệ quy vô hạn từ listener.
                for (int pass = 0; pass < 32; pass++)
                {
                    bool sent = false;
                    for (int i = 0; i < order.Count; i++)
                    {
                        var entry = order[i];
                        if (!entry.Dirty) continue;
                        entry.Dirty = false;
                        Changed?.Invoke(entry.Key, entry.Value);
                        sent = true;
                    }
                    if (!sent) return;
                }
                foreach (var entry in order)
                    if (entry.Dirty) throw new InvalidOperationException("Vòng lặp trong StatService.Changed.");
            }
            finally { notifying = false; }
        }
    }
}

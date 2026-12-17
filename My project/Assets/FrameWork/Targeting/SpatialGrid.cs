using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Lưới XZ. Query lọc khoảng cách thật trong không gian 3D.</summary>
    public sealed class SpatialGrid<T>
    {
        private readonly float size;
        private readonly Dictionary<T,Vector3> positions = new();
        private readonly Dictionary<Vector2Int,HashSet<T>> buckets = new();
        private readonly Stack<HashSet<T>> reuse = new();
        public int Count => positions.Count;

        public SpatialGrid(float cellSize)
        {
            if (!(cellSize > 0) || float.IsInfinity(cellSize)) throw new ArgumentOutOfRangeException(nameof(cellSize));
            size = cellSize;
        }

        private Vector2Int Cell(Vector3 p)
        {
            if (float.IsNaN(p.sqrMagnitude) || float.IsInfinity(p.sqrMagnitude) ||
                Mathf.Abs(p.x / size) >= int.MaxValue || Mathf.Abs(p.z / size) >= int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(p));
            return new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size));
        }

        public void Upsert(T id, Vector3 position)
        {
            var key = Cell(position);
            if (positions.TryGetValue(id, out var old))
            {
                if (Cell(old) == key) { positions[id] = position; return; }
                Remove(id);
            }
            if (!buckets.TryGetValue(key, out var bucket))
                buckets[key] = bucket = reuse.Count == 0 ? new HashSet<T>() : reuse.Pop();
            bucket.Add(id);
            positions.Add(id, position);
        }

        public bool Remove(T id)
        {
            if (!positions.TryGetValue(id, out var old)) return false;
            var key = Cell(old);
            var bucket = buckets[key];
            bucket.Remove(id);
            if (bucket.Count == 0) { buckets.Remove(key); reuse.Push(bucket); }
            return positions.Remove(id);
        }

        public int Query(Vector3 origin, float radius, List<T> results)
        {
            if (!(radius >= 0) || float.IsInfinity(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
            results.Clear();
            var low = Cell(origin - Vector3.one * radius);
            var high = Cell(origin + Vector3.one * radius);
            float squared = radius * radius;
            if (((double)high.x - low.x + 1) * ((double)high.y - low.y + 1) > positions.Count)
            {
                foreach (var pair in positions)
                    if ((pair.Value - origin).sqrMagnitude <= squared) results.Add(pair.Key);
                return results.Count;
            }
            for (int x = low.x; x <= high.x; x++)
            for (int z = low.y; z <= high.y; z++)
                if (buckets.TryGetValue(new Vector2Int(x,z), out var bucket))
                    foreach (var id in bucket)
                        if ((positions[id] - origin).sqrMagnitude <= squared) results.Add(id);
            return results.Count;
        }
    }
}

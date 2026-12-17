using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork
{
    /// <summary>Owns the placed instances. Use layout operations for removal and movement.</summary>
    public sealed class PlacementLayout
    {
        [Serializable] private struct Entry
        {
            public string id, key;
            public Vector2Int origin, size;
            public int turns;
            public Vector2Int Footprint => (turns & 1) == 0 ? size : new Vector2Int(size.y, size.x);
        }

        [Serializable] private sealed class Map
        {
            public int version;
            public Entry[] items;
        }

        private readonly PlacementGrid grid;
        private readonly Transform parent;
        private readonly IReadOnlyDictionary<string, PlacementObject> prefabs;
        private readonly List<Entry[]> history = new List<Entry[]> { Array.Empty<Entry>() };
        private PlacementObject[] objects = Array.Empty<PlacementObject>();
        private PlacementReservation[] leases = Array.Empty<PlacementReservation>();
        private int cursor;
        private bool editing;
        private Entry[] Current => history[cursor];
        public int Count => Current.Length;

        public PlacementLayout(PlacementGrid grid, Transform parent, IReadOnlyDictionary<string, PlacementObject> prefabs)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            this.grid = grid;
            this.parent = parent;
            this.prefabs = prefabs ?? throw new ArgumentNullException(nameof(prefabs));
        }

        public PlacementObject GetObject(int index) => objects[index];

        public bool TryPlace(string key, Vector2Int origin, Vector2Int size, int turns = 0)
        {
            var next = new Entry[Count + 1];
            Array.Copy(Current, next, Count);
            next[Count] = new Entry { id = Guid.NewGuid().ToString("N"), key = key, origin = origin, size = size, turns = turns & 3 };
            return Apply(next);
        }

        public bool TryMove(int index, Vector2Int origin, int turns)
        {
            if ((uint)index >= (uint)Count) return false;
            var next = (Entry[])Current.Clone();
            next[index].origin = origin;
            next[index].turns = turns & 3;
            return Apply(next);
        }

        public bool TryRemove(int index)
        {
            if ((uint)index >= (uint)Count) return false;
            var next = new Entry[Count - 1];
            Array.Copy(Current, next, index);
            Array.Copy(Current, index + 1, next, index, Count - index - 1);
            return Apply(next);
        }

        public bool Undo() => cursor > 0 && Apply(history[cursor - 1], -1);
        public bool Redo() => cursor + 1 < history.Count && Apply(history[cursor + 1], 1);
        public string SaveJson() => JsonUtility.ToJson(new Map { version = 1, items = Current });

        public bool LoadJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            var map = new Map();
            try { JsonUtility.FromJsonOverwrite(json, map); }
            catch (ArgumentException) { return false; }
            return map.version == 1 && map.items != null && Apply(map.items);
        }

        private bool Apply(Entry[] next, int direction = 0)
        {
            if (editing || grid == null || (!ReferenceEquals(parent, null) && (parent == null || !parent.gameObject.activeInHierarchy)))
                return false;
            var board = grid.Board;
            var revision = board.Revision;
            var staged = board.Copy();
            for (int i = 0; i < leases.Length; i++)
                if (objects[i] != null && !leases[i].ReleaseFrom(staged)) return false;
            var existing = new Dictionary<string, int>(Count, StringComparer.Ordinal);
            for (int i = 0; i < Count; i++) existing.Add(Current[i].id, i);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var reserved = new PlacementReservation[next.Length];
            for (int i = 0; i < next.Length; i++)
            {
                var item = next[i];
                if (string.IsNullOrWhiteSpace(item.id) || !ids.Add(item.id) ||
                    string.IsNullOrWhiteSpace(item.key) || (uint)item.turns > 3 ||
                    !prefabs.TryGetValue(item.key, out var prefab) || prefab == null ||
                    !staged.TryReserve(item.origin, item.Footprint, out reserved[i])) return false;
            }

            editing = true;
            GameObject staging = null;
            var instances = new PlacementObject[next.Length];
            var created = new bool[next.Length];
            var disabled = new List<(PlacementObject item, Transform owner, int sibling)>();
            var retained = new List<(PlacementObject item, Transform owner, Vector3 position,
                Quaternion rotation, Vector3 scale, bool active)>();
            bool committed = false;
            try
            {
                var kept = new bool[Count];
                for (int i = 0; i < next.Length; i++)
                {
                    if (existing.TryGetValue(next[i].id, out int index) && objects[index] != null &&
                        next[i].key == Current[index].key)
                    {
                        instances[i] = objects[index];
                        kept[index] = true;
                    }
                    else
                    {
                        if (staging == null)
                        {
                            staging = new GameObject("Placement staging");
                            staging.SetActive(false);
                        }
                        instances[i] = Object.Instantiate(prefabs[next[i].key], staging.transform);
                        created[i] = true;
                    }
                }

                // Run lifecycle callbacks before publishing occupancy and history.
                for (int i = 0; i < objects.Length; i++)
                {
                    if (kept[i] || objects[i] == null || !objects[i].gameObject.activeSelf) continue;
                    var transform = objects[i].transform;
                    disabled.Add((objects[i], transform.parent, transform.GetSiblingIndex()));
                    // OnDisable may disable the layout parent. Detach first to prevent
                    // Unity recursively disabling the same child during that callback.
                    transform.SetParent(null, false);
                    objects[i].gameObject.SetActive(false);
                }
                for (int i = 0; i < instances.Length; i++)
                {
                    var instance = instances[i];
                    if (instance == null || grid == null) return false;
                    if (!created[i])
                    {
                        var t = instance.transform;
                        retained.Add((instance, t.parent, t.localPosition, t.localRotation,
                            t.localScale, instance.gameObject.activeSelf));
                    }
                    var item = next[i];
                    var pose = grid.GetPose(item.origin, item.Footprint, item.turns);
                    instance.transform.SetPositionAndRotation(pose.position, pose.rotation * prefabs[item.key].transform.localRotation);
                    if (instance.transform.parent != parent) instance.transform.SetParent(parent, true);
                    instance.gameObject.SetActive(true);
                }
                if (grid == null || grid.Board != board || board.Revision != revision ||
                    (!ReferenceEquals(parent, null) && (parent == null || !parent.gameObject.activeInHierarchy)))
                    return false;
                foreach (var instance in instances)
                    if (instance == null || !instance.gameObject.activeInHierarchy) return false;

                board.Commit(staged);
                committed = true;
                var previous = objects;
                objects = instances;
                leases = reserved;
                if (direction != 0) cursor += direction;
                else
                {
                    history.RemoveRange(cursor + 1, history.Count - cursor - 1);
                    history.Add(next);
                    if (history.Count > 65) history.RemoveAt(0);
                    cursor = history.Count - 1;
                }

                for (int i = 0; i < objects.Length; i++)
                {
                    leases[i] = leases[i].Rebind(board);
                    objects[i].Bind(leases[i]);
                }
                for (int i = 0; i < previous.Length; i++)
                    if (previous[i] != null && !kept[i]) previous[i].Remove();
                return true;
            }
            finally
            {
                if (!committed)
                {
                    for (int i = 0; i < instances.Length; i++)
                        if (created[i] && instances[i] != null) instances[i].Remove();
                    foreach (var state in retained)
                    {
                        if (state.item == null) continue;
                        var t = state.item.transform;
                        if (t.parent != state.owner) t.SetParent(state.owner, false);
                        t.localPosition = state.position;
                        t.localRotation = state.rotation;
                        t.localScale = state.scale;
                        state.item.gameObject.SetActive(state.active);
                    }
                    for (int i = disabled.Count - 1; i >= 0; i--)
                    {
                        var (item, owner, sibling) = disabled[i];
                        if (item == null) continue;
                        item.transform.SetParent(owner, false);
                        item.transform.SetSiblingIndex(sibling);
                        item.gameObject.SetActive(true);
                    }
                }
                if (staging != null) Object.Destroy(staging);
                editing = false;
            }
        }
    }
}

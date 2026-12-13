using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Cây badge chạy trên luồng chính. Gán số lượng tuyệt đối ở node lá; node cha tự tổng hợp.
    /// Mỗi key nên có một nguồn cập nhật. Không cần object trong scene, kiểm tra mỗi frame hoặc lưu trạng thái.
    /// </summary>
    public sealed class BadgeService : IDisposable
    {
        private sealed class Node
        {
            internal string Key;
            internal Node Parent;
            internal readonly List<Node> Children = new List<Node>();
            internal readonly List<Subscription> Listeners = new List<Subscription>();
            internal int SelfCount, TotalCount;
            internal bool Pending;
            internal BadgeState State => new BadgeState(Key, SelfCount, TotalCount);
        }

        private sealed class Subscription : IDisposable
        {
            private Node node;
            private Action<BadgeState> callback;

            internal Subscription(Node node, Action<BadgeState> callback)
            {
                this.node = node;
                this.callback = callback;
            }

            internal void Notify(BadgeState state)
            {
                if (callback == null) return;
                try { callback(state); }
                catch (Exception exception) { Debug.LogException(exception); }
            }

            public void Dispose()
            {
                if (node == null) return;
                node.Listeners.Remove(this);
                node = null;
                callback = null;
            }
        }

        private readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
        private readonly IReadOnlyList<string> keys;
        private readonly Queue<Node> pending = new Queue<Node>();
        private readonly List<Subscription> listeners = new List<Subscription>();
        private bool dispatching, disposed;

        public IEnumerable<string> Keys => keys;
        public bool IsDisposed => disposed;

        public BadgeService(IEnumerable<string> paths)
        {
            string[] allKeys = BadgeCatalog.GetAllKeys(paths);
            keys = Array.AsReadOnly(allKeys);
            foreach (string key in allKeys) nodes.Add(key, new Node { Key = key });
            foreach (Node node in nodes.Values)
            {
                int separator = node.Key.LastIndexOf('/');
                if (separator < 0) continue;
                node.Parent = nodes[node.Key.Substring(0, separator)];
                node.Parent.Children.Add(node);
            }
        }

        public BadgeState GetState(string key) => GetNode(key).State;
        public int GetCount(string key) => GetNode(key).TotalCount;
        public bool IsActive(string key) => GetCount(key) > 0;
        public void Set(string key, bool active) => SetCount(key, active ? 1 : 0);

        public void SetCount(string key, int count)
        {
            Node node = GetNode(key);
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Badge counts must not be negative.");
            if (node.SelfCount == count) return;
            node.SelfCount = count;
            // Vẫn thông báo khi SelfCount đổi dù tổng số đếm đã đạt giới hạn.
            Enqueue(node);
            for (Node current = node; current != null; current = current.Parent)
            {
                int previous = current.TotalCount;
                Recalculate(current);
                if (current.TotalCount == previous) break;
                Enqueue(current);
            }
            Dispatch();
        }

        /// <summary>Gửi ngay trạng thái hiện tại khi đăng ký, trừ khi notifyImmediately bằng false.</summary>
        public IDisposable Subscribe(string key, Action<BadgeState> callback, bool notifyImmediately = true)
        {
            Node node = GetNode(key);
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            var subscription = new Subscription(node, callback);
            node.Listeners.Add(subscription);
            if (notifyImmediately) subscription.Notify(node.State);
            return subscription;
        }

        /// <summary>Xóa trạng thái tài khoản nhưng giữ đăng ký UI. Gọi khi đăng xuất.</summary>
        public void Reset()
        {
            EnsureAlive();
            foreach (Node node in nodes.Values)
            {
                if (node.SelfCount == 0 && node.TotalCount == 0) continue;
                node.SelfCount = node.TotalCount = 0;
                Enqueue(node);
            }
            Dispatch();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            pending.Clear();
            foreach (Node node in nodes.Values)
            {
                while (node.Listeners.Count > 0) node.Listeners[node.Listeners.Count - 1].Dispose();
                node.Pending = false;
            }
        }

        private Node GetNode(string key)
        {
            EnsureAlive();
            if (key == null || !nodes.TryGetValue(key, out Node node))
                throw new KeyNotFoundException("Unknown badge key: '" + key + "'. Add the path to BadgeCatalog first.");
            return node;
        }

        private void EnsureAlive()
        {
            if (disposed) throw new ObjectDisposedException(nameof(BadgeService));
        }

        private static void Recalculate(Node node)
        {
            long total = node.SelfCount;
            foreach (Node child in node.Children)
            {
                total += child.TotalCount;
                if (total >= int.MaxValue) break;
            }
            node.TotalCount = (int)Math.Min(total, int.MaxValue);
        }

        private void Enqueue(Node node)
        {
            if (node.Pending) return;
            node.Pending = true;
            pending.Enqueue(node);
        }

        private void Dispatch()
        {
            if (dispatching) return;
            dispatching = true;
            try
            {
                while (pending.Count > 0 && !disposed)
                {
                    Node node = pending.Dequeue();
                    node.Pending = false;
                    if (node.Listeners.Count == 0) continue;
                    // Bản sao danh sách cho phép hủy đăng ký hoặc cập nhật cây ngay trong callback.
                    listeners.Clear();
                    listeners.AddRange(node.Listeners);
                    foreach (Subscription listener in listeners)
                    {
                        if (disposed) break;
                        listener.Notify(node.State);
                    }
                }
            }
            finally { listeners.Clear(); dispatching = false; }
        }
    }
}

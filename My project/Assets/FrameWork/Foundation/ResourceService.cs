using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork
{
    public interface IResourceProvider
    {
        Task<T> LoadAsync<T>(string key) where T : Object;
        void Release<T>(string key, T asset) where T : Object;
    }

    public sealed class ResourcesProvider : IResourceProvider
    {
        public async Task<T> LoadAsync<T>(string key) where T : Object
        {
            var request = Resources.LoadAsync<T>(key);
            while (!request.isDone) await Task.Yield();
            return request.asset as T;
        }

        // Unity shares Resources across owners. Only unload unreachable objects at an explicit checkpoint.
        public void Release<T>(string key, T asset) where T : Object { }
        public AsyncOperation Collect() => Resources.UnloadUnusedAssets();
    }

    public sealed class ResourceLease<T> : IDisposable where T : Object
    {
        private Action release;
        public T Value { get; private set; }
        internal ResourceLease(T value, Action release) { Value = value; this.release = release; }
        public void Dispose()
        {
            var action = release;
            release = null;
            Value = null;
            action?.Invoke();
        }
    }

    /// <summary>Chỉ gọi trên main thread. Dispose từng lease sau khi dùng.</summary>
    public sealed class ResourceService
    {
        private sealed class Slot { internal int Count; internal Task Task; }
        private readonly Dictionary<(Type,string),Slot> slots = new Dictionary<(Type,string),Slot>();
        private readonly IResourceProvider provider;
        public int Count => slots.Count;
        public ResourceService(IResourceProvider provider = null) => this.provider = provider ?? new ResourcesProvider();

        public async Task<ResourceLease<T>> LoadAsync<T>(string key, CancellationToken token = default) where T : Object
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException(nameof(key));
            token.ThrowIfCancellationRequested();
            var id = (typeof(T), key);
            if (!slots.TryGetValue(id, out var slot))
            {
                slot = new Slot { Task = provider.LoadAsync<T>(key) };
                slots.Add(id, slot);
            }
            slot.Count++;
            T value = null;
            void Release()
            {
                if (--slot.Count != 0) return;
                slots.Remove(id);
                if (!ReferenceEquals(value, null)) provider.Release(key, value);
            }
            try
            {
                value = await (Task<T>)slot.Task;
                token.ThrowIfCancellationRequested();
                if (value == null) throw new KeyNotFoundException(key);
                return new ResourceLease<T>(value, Release);
            }
            catch { Release(); throw; }
        }
    }
}

using System;
using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>Borrowed services. Owner controls their lifetime. Use on Unity's main thread.</summary>
    public sealed class ServiceScope : IDisposable
    {
        readonly Dictionary<Type, object> entries = new Dictionary<Type, object>();
        readonly ServiceScope parent;
        bool disposed;
        public bool IsAlive => !disposed && (parent == null || parent.IsAlive);

        public ServiceScope() { }
        ServiceScope(ServiceScope parent) => this.parent = parent;

        public ServiceScope CreateChild()
        {
            Check();
            return new ServiceScope(this);
        }

        public void Register<T>(T value) where T : class => Bind(typeof(T), value);

        internal void Bind(Type type, object value)
        {
            Check();
            if (!Valid(value)) throw new ArgumentNullException(nameof(value));
            if (entries.TryGetValue(type, out var current) && Valid(current))
                throw new InvalidOperationException("Duplicate service " + type.FullName);
            entries[type] = value;
        }

        internal void Remove(Type type) => entries.Remove(type);

        public bool TryGet<T>(out T value) where T : class
        {
            value = null;
            if (!IsAlive) return false;
            if (!entries.TryGetValue(typeof(T), out var found))
                return parent != null && parent.TryGet(out value);
            if (!Valid(found)) return false;
            value = (T)found;
            return true;
        }

        public T Get<T>() where T : class => TryGet<T>(out var value)
            ? value : throw new KeyNotFoundException(typeof(T).FullName);

        static bool Valid(object value) => value != null && (!(value is UnityEngine.Object obj) || obj);
        void Check()
        {
            if (!IsAlive) throw new ObjectDisposedException(nameof(ServiceScope));
        }

        public void Dispose()
        {
            disposed = true;
            entries.Clear();
        }
    }
}

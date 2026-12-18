using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    public enum PoolExhaustionPolicy
    {
        /// <summary>
        /// Không lấy mất object đang được gameplay sử dụng. Get trả null khi pool đầy.
        /// </summary>
        ReturnNull,

        /// <summary>
        /// Trả object active lâu nhất về pool rồi tái sử dụng ngay.
        /// Chỉ nên dùng cho VFX/audio hoặc object có thể bị ngắt an toàn.
        /// </summary>
        ReuseOldest
    }

    public interface IPool
    {
        void Return(PoolItem item);
        bool ScheduleAutoReturn(PoolItem item, float delay);
        bool CancelAutoReturn(PoolItem item);
    }

    public interface IManagedPool : IPool
    {
        void UpdateAutoReturns(float currentTime);
        void ReturnAll();
    }

    public class ComponentPool<T> : IManagedPool where T : PoolItem
    {
        private readonly T prefab;
        private readonly Transform parent;
        private readonly PoolExhaustionPolicy exhaustionPolicy;
        private readonly bool preplaced;

        private readonly T[] objects;
        private readonly bool[] returning;

        // Active tracking: object index -> active slot và active slot -> object index.
        private readonly int[] activeIndices;
        private readonly int[] activeLookup;

        // Giữ đúng thứ tự cấp phát dù activeIndices dùng swap-back khi Remove.
        private readonly ulong[] activationOrders;

        // Chỉ duyệt item thực sự có lịch auto-return, không quét toàn bộ active pool.
        private readonly int[] autoReturnIndices;
        private readonly int[] autoReturnLookup;

        private int count;
        // count là biên chỉ số, các ô đã trim có thể nằm trước item đang thuê.
        private int trimmedCount;
        private int firstTrimmed;
        private int firstCandidate;
        private int activeCount;
        private bool draining;
        private int autoReturnCount;
        private ulong nextActivationOrder;
        private bool exhaustionWarningLogged;

        public int Count => count - trimmedCount;
        public int CountActive => activeCount;
        public int PeakActive { get; private set; }
        public int ExhaustionCount { get; private set; }
        public bool WarnOnExhaustion { get; set; }
        public void ResetStatistics()
        {
            PeakActive = activeCount;
            ExhaustionCount = 0;
            exhaustionWarningLogged = false;
        }
        public int Capacity => objects.Length;
        public int ScheduledAutoReturnCount => autoReturnCount;
        public PoolExhaustionPolicy ExhaustionPolicy => exhaustionPolicy;

        public ComponentPool(
            T prefab,
            Transform parent,
            int initialSize,
            int capacity)
            : this(
                prefab,
                parent,
                initialSize,
                capacity,
                PoolExhaustionPolicy.ReturnNull)
        {
        }

        public ComponentPool(
            T prefab,
            Transform parent,
            int initialSize,
            int capacity,
            PoolExhaustionPolicy exhaustionPolicy)
            : this(ValidatePrefab(prefab, capacity), exhaustionPolicy)
        {
            this.prefab = prefab;
            this.parent = parent;
            Warmup(initialSize);
        }

        private static int ValidatePrefab(T prefab, int capacity)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            return capacity;
        }

        /// <summary>Borrow unique, inactive scene instances for a fixed, non-growing pool.</summary>
        public static ComponentPool<T> FromPreplaced(T[] instances) => new ComponentPool<T>(instances);

        private ComponentPool(T[] instances)
            : this(instances?.Length ?? throw new ArgumentNullException(nameof(instances)), PoolExhaustionPolicy.ReturnNull)
        {
            preplaced = true;
            for (int i = 0; i < instances.Length; i++)
            {
                T item = instances[i];
                if (item == null || item.OwnerPool != null || item.gameObject.activeSelf ||
                    !item.gameObject.scene.IsValid())
                    throw new ArgumentException($"Expected an unowned, inactive scene item at index {i}.", nameof(instances));

                for (int j = 0; j < i; j++)
                    if (ReferenceEquals(instances[j], item))
                        throw new ArgumentException($"Duplicate pool item at index {i}.", nameof(instances));
            }

            int index = 0;
            try
            {
                for (; index < instances.Length; index++) RegisterAt(instances[index], index);
            }
            catch
            {
                // A failed OnInit must not leave even the partially registered slot claimed.
                for (int i = 0; i <= index; i++)
                {
                    T item = instances[i];
                    if (item != null && ReferenceEquals(item.OwnerPool, this))
                    {
                        ResetAutoReturn(item);
                        item.OwnerPool = null;
                        item.PoolIndex = -1;
                    }
                }
                throw;
            }
        }

        private ComponentPool(int capacity, PoolExhaustionPolicy exhaustionPolicy)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(capacity),
                    capacity,
                    "Pool capacity must be greater than zero.");
            }

            this.exhaustionPolicy = exhaustionPolicy;

            objects = new T[capacity];
            returning = new bool[capacity];
            activeIndices = new int[capacity];
            activeLookup = new int[capacity];
            activationOrders = new ulong[capacity];
            autoReturnIndices = new int[capacity];
            autoReturnLookup = new int[capacity];

            for (int i = 0; i < capacity; i++)
            {
                activeIndices[i] = -1;
                activeLookup[i] = -1;
                autoReturnIndices[i] = -1;
                autoReturnLookup[i] = -1;
            }

        }

        #region CREATE

        private int warmupTarget;
        private int warmupBudget;

        /// <summary>Spread instantiation over pool updates. A zero target cancels work.</summary>
        public void ScheduleWarmup(int targetCount, int perFrame = 1)
        {
            if (perFrame <= 0) throw new ArgumentOutOfRangeException(nameof(perFrame));
            if (preplaced) return;
            warmupTarget = Mathf.Clamp(targetCount, 0, Capacity);
            warmupBudget = perFrame;
        }

        /// <summary>Ensure at least this many slots, capped by Capacity. Repeated calls are idempotent.</summary>
        public void Warmup(int amount)
        {
            if (preplaced) return;
            amount = Mathf.Clamp(amount, 0, objects.Length);

            for (int remaining = amount - Count; remaining > 0 && Count < amount; remaining--)
            {
                int index = count;
                if (trimmedCount > 0)
                {
                    while (firstTrimmed < count && !ReferenceEquals(objects[firstTrimmed], null))
                        firstTrimmed++;
                    index = firstTrimmed;
                }
                if (CreateAt(index) == null) break;
            }
        }

        /// <summary>Giữ tối đa keep item rảnh. Không thay đổi chỉ số của lượt đang thuê.</summary>
        public int TrimInactive(int keep = 0)
        {
            if (keep < 0) throw new ArgumentOutOfRangeException(nameof(keep));
            if (draining || preplaced) return 0;
            warmupTarget = 0;
            int removed = 0;
            for (int i = 0; i < count; i++)
            {
                var item = objects[i];
                if (item == null || returning[i] || activeLookup[i] >= 0) continue;
                if (keep > 0) { keep--; continue; }
                objects[i] = null;
                if (trimmedCount++ == 0 || i < firstTrimmed) firstTrimmed = i;
                item.OwnerPool = null;
                item.PoolIndex = -1;
                firstCandidate = Math.Min(i, firstCandidate);
                UnityEngine.Object.Destroy(item.gameObject);
                removed++;
            }
            while (count > 0 && objects[count - 1] == null && activeLookup[count - 1] < 0 && !returning[count - 1])
            {
                if (ReferenceEquals(objects[--count], null)) trimmedCount--;
            }
            return removed;
        }

        public IDisposable TrimOnLowMemory(int keep = 0)
        {
            if (keep < 0) throw new ArgumentOutOfRangeException(nameof(keep));
            return new MemoryHook(() => TrimInactive(keep));
        }

        private sealed class MemoryHook : IDisposable
        {
            private readonly Application.LowMemoryCallback callback;
            internal MemoryHook(Application.LowMemoryCallback callback)
            {
                this.callback = callback;
                Application.lowMemory += callback;
            }
            public void Dispose() => Application.lowMemory -= callback;
        }

        private T Create()
        {
            return count < objects.Length
                ? CreateAt(count)
                : null;
        }

        private T CreateAt(int index)
        {
            if ((uint)index >= (uint)objects.Length || prefab == null)
            {
                return null;
            }

            T obj = UnityEngine.Object.Instantiate(prefab, parent);
            RegisterAt(obj, index);
            return obj;
        }

        private void RegisterAt(T obj, int index)
        {
            obj.PoolIndex = index;
            obj.OwnerPool = this;
            ResetAutoReturn(obj);
            //Vừa thêm
            obj.OnInit();
            //
            obj.DeActivePool();

            if (index < count && ReferenceEquals(objects[index], null)) trimmedCount--;
            objects[index] = obj;

            if (index >= count)
            {
                count = index + 1;
            }
        }

        #endregion

        #region GET

        public T Get()
        {
            if (draining) return null;
            if (TryGet(out T obj))
            {
                return obj;
            }

            if (!exhaustionWarningLogged)
            {
                exhaustionWarningLogged = true;
                Debug.LogWarning(
                    $"Pool [{typeof(T).Name}] is exhausted " +
                    $"(capacity: {Capacity}, policy: {exhaustionPolicy}).");
            }

            return null;
        }

        public bool TryGet(out T obj)
        {
            if (draining) { obj = null; return false; }
            obj = GetInactiveObject();

            if (obj == null)
            {
                if (ExhaustionCount < int.MaxValue) ExhaustionCount++;
                if (WarnOnExhaustion && ExhaustionCount == 1)
                {
                    exhaustionWarningLogged = true;
                    Debug.LogWarning($"Pool [{typeof(T).Name}] reached capacity {Capacity}. Check PeakActive and ExhaustionCount.");
                }
            }
            if (obj == null &&
                exhaustionPolicy == PoolExhaustionPolicy.ReuseOldest)
            {
                obj = ForceReuseOldest();
            }

            if (obj == null)
            {
                return false;
            }

            if (!Activate(obj))
            {
                obj = null;
                return false;
            }
            exhaustionWarningLogged = false;
            return true;
        }

        private T GetInactiveObject()
        {
            for (int i = firstCandidate; i < count; i++)
            {
                if (returning[i]) continue;
                if (activeLookup[i] >= 0)
                {
                    if (objects[i] != null) continue;
                    RemoveActive(i);
                }

                T obj = objects[i];
                // A preplaced slot cannot be recreated; keep searching for a live one.
                if (preplaced && obj == null) continue;
                firstCandidate = i;

                // Khôi phục slot nếu pooled object bị Destroy từ bên ngoài.
                return obj != null ? obj : CreateAt(i);
            }

            // A destroyed active item may still be in the skipped prefix.
            int skipped = firstCandidate;
            for (int i = 0; i < skipped; i++)
            {
                if (returning[i] || objects[i] != null) continue;
                RemoveActive(i);
                if (!preplaced) return CreateAt(i);
            }
            return preplaced ? null : Create();
        }

        private T ForceReuseOldest()
        {
            int oldestObjectIndex = -1;
            ulong oldestOrder = ulong.MaxValue;
            int activeSlot = 0;

            while (activeSlot < activeCount)
            {
                int objectIndex = activeIndices[activeSlot];
                T obj = objects[objectIndex];

                if (obj == null)
                {
                    RemoveActive(objectIndex);
                    continue;
                }

                ulong order = activationOrders[objectIndex];

                if (order < oldestOrder)
                {
                    oldestOrder = order;
                    oldestObjectIndex = objectIndex;
                }

                activeSlot++;
            }

            if (oldestObjectIndex < 0)
            {
                return null;
            }

            T oldest = objects[oldestObjectIndex];
            ReturnInternal(oldest, oldestObjectIndex);
            return oldest;
        }

        private bool Activate(T obj)
        {
            int index = obj.PoolIndex;

            ResetAutoReturn(obj);
            if (firstCandidate == index) firstCandidate++;
            activeLookup[index] = activeCount;
            activeIndices[activeCount] = index;
            ulong order = activationOrders[index] = NextActivationOrder();
            activeCount++;
            if (activeCount > PeakActive) PeakActive = activeCount;

            try
            {
                obj.ActivePool();
                if (obj == null || activationOrders[index] != order) return false;
                obj.OnGet();
                return obj != null && activationOrders[index] == order;
            }
            catch
            {
                if (activationOrders[index] != order) throw;
                // Không để OnGet lỗi làm hỏng active tracking của pool.
                if (activeLookup[index] >= 0)
                {
                    RemoveActive(index);
                }

                ResetAutoReturn(obj);

                try
                {
                    obj.OnReturn();
                }
                catch (Exception cleanupException)
                {
                    Debug.LogException(cleanupException, obj);
                }

                obj.DeActivePool();
                throw;
            }
        }

        private ulong NextActivationOrder()
        {
            nextActivationOrder++;

            // Thực tế không thể chạm ngưỡng này trong vòng đời một game,
            // nhưng 0 được dành cho slot inactive.
            if (nextActivationOrder == 0)
            {
                nextActivationOrder = 1;
            }

            return nextActivationOrder;
        }

        #endregion

        #region RETURN

        public void Return(T obj)
        {
            if (obj == null)
            {
                return;
            }

            if (!Owns(obj))
            {
                Debug.LogError(
                    $"Cannot return {obj.name} to pool [{typeof(T).Name}]: " +
                    "the item belongs to another pool or has an invalid index.",
                    obj);
                return;
            }

            int index = obj.PoolIndex;

            // Double-return là no-op an toàn.
            if (activeLookup[index] < 0)
            {
                return;
            }

            ReturnInternal(obj, index);
        }

        void IPool.Return(PoolItem item)
        {
            if (item is T typedItem)
            {
                Return(typedItem);
                return;
            }

            if (item != null)
            {
                Debug.LogError(
                    $"Cannot return {item.name} to pool [{typeof(T).Name}]: " +
                    "the item type is incompatible.",
                    item);
            }
        }

        private void ReturnInternal(T obj, int objectIndex)
        {
            returning[objectIndex] = true;
            // Bỏ khỏi active tracking trước callback/SetActive(false) để tránh
            // OnReturn hoặc OnDisable gọi ReturnToPool gây re-entrant return.
            RemoveActive(objectIndex);
            ResetAutoReturn(obj);
            exhaustionWarningLogged = false;

            try
            {
                obj.OnReturn();
            }
            finally
            {
                try { if (obj != null) obj.DeActivePool(); }
                finally
                {
                    returning[objectIndex] = false;
                    firstCandidate = Math.Min(firstCandidate, objectIndex);
                }
            }
        }

        private void RemoveActive(int objectIndex)
        {
            if ((uint)objectIndex >= (uint)activeLookup.Length)
            {
                return;
            }

            int slot = activeLookup[objectIndex];

            if (slot < 0)
            {
                return;
            }

            int lastSlot = activeCount - 1;
            int lastObjectIndex = activeIndices[lastSlot];

            RemoveAutoReturn(objectIndex);

            activeIndices[slot] = lastObjectIndex;
            activeLookup[lastObjectIndex] = slot;

            activeIndices[lastSlot] = -1;
            activeLookup[objectIndex] = -1;
            firstCandidate = Math.Min(firstCandidate, objectIndex);
            activationOrders[objectIndex] = 0;
            activeCount--;
        }

        public void ReturnAll()
        {
            if (draining) return;
            draining = true;
            try { Drain(); }
            finally { draining = false; }
        }

        private void Drain()
        {
            while (activeCount > 0)
            {
                int objectIndex = activeIndices[activeCount - 1];
                T obj = objects[objectIndex];

                if (obj == null)
                {
                    RemoveActive(objectIndex);
                    continue;
                }

                try
                {
                    ReturnInternal(obj, objectIndex);
                }
                catch (Exception exception)
                {
                    // Tracking đã được dọn trong ReturnInternal; tiếp tục trả
                    // các item còn lại thay vì bỏ dở toàn bộ pool.
                    Debug.LogException(exception, obj);
                }
            }

            exhaustionWarningLogged = false;
        }

        #endregion

        #region AUTO RETURN

        public bool ScheduleAutoReturn(PoolItem item, float delay)
        {
            if (!(item is T typedItem) ||
                !Owns(typedItem) ||
                activeLookup[typedItem.PoolIndex] < 0 ||
                !typedItem.CanAutoReturn() ||
                float.IsNaN(delay))
            {
                return false;
            }

            typedItem.ExpireTime = Time.time + Mathf.Max(0f, delay);

            int objectIndex = typedItem.PoolIndex;

            if (autoReturnLookup[objectIndex] < 0)
            {
                autoReturnLookup[objectIndex] = autoReturnCount;
                autoReturnIndices[autoReturnCount] = objectIndex;
                autoReturnCount++;
            }

            typedItem.RegisteredAutoReturn = true;
            return true;
        }

        public bool CancelAutoReturn(PoolItem item)
        {
            if (!(item is T typedItem) || !Owns(typedItem))
            {
                return false;
            }

            bool wasRegistered = typedItem.RegisteredAutoReturn;
            RemoveAutoReturn(typedItem.PoolIndex);
            return wasRegistered;
        }

        public void UpdateAutoReturns(float currentTime)
        {
            if (Count < warmupTarget) Warmup(Count + Math.Min(warmupBudget, warmupTarget - Count));
            for (int autoReturnSlot = autoReturnCount - 1;
                 autoReturnSlot >= 0;
                 autoReturnSlot--)
            {
                if (autoReturnSlot >= autoReturnCount) continue;
                int objectIndex = autoReturnIndices[autoReturnSlot];
                T obj = objects[objectIndex];

                if (obj == null)
                {
                    RemoveAutoReturn(objectIndex);

                    if (activeLookup[objectIndex] >= 0)
                    {
                        RemoveActive(objectIndex);
                    }

                    continue;
                }

                if (activeLookup[objectIndex] < 0)
                {
                    RemoveAutoReturn(objectIndex);
                    continue;
                }

                if (currentTime < obj.ExpireTime)
                {
                    continue;
                }

                try
                {
                    ReturnInternal(obj, objectIndex);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, obj);
                }
            }
        }

        private void RemoveAutoReturn(int objectIndex)
        {
            if ((uint)objectIndex >= (uint)autoReturnLookup.Length)
            {
                return;
            }

            int slot = autoReturnLookup[objectIndex];

            if (slot >= 0)
            {
                int lastSlot = autoReturnCount - 1;
                int lastObjectIndex = autoReturnIndices[lastSlot];

                autoReturnIndices[slot] = lastObjectIndex;
                autoReturnLookup[lastObjectIndex] = slot;

                autoReturnIndices[lastSlot] = -1;
                autoReturnLookup[objectIndex] = -1;
                autoReturnCount--;
            }

            T obj = objects[objectIndex];

            if (obj != null)
            {
                ResetAutoReturn(obj);
            }
        }

        private static void ResetAutoReturn(PoolItem obj)
        {
            obj.RegisteredAutoReturn = false;
            obj.ExpireTime = 0f;
        }

        #endregion

        #region UTIL

        public ulong LeaseId(T obj) => IsActive(obj) ? activationOrders[obj.PoolIndex] : 0;

        public bool IsActive(T obj)
        {
            return Owns(obj) && activeLookup[obj.PoolIndex] >= 0;
        }

        public void ForEachActive(Action<T> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            int length = activeCount;
            if (length == 0) return;
            // Callbacks may return, re-rent or recursively visit items.
            var pool = System.Buffers.ArrayPool<(int index, ulong order)>.Shared;
            var snapshot = pool.Rent(length);
            try
            {
                for (int i = 0; i < length; i++)
                {
                    int index = activeIndices[i];
                    snapshot[i] = (index, activationOrders[index]);
                }
                for (int i = length - 1; i >= 0; i--)
                {
                    var (index, order) = snapshot[i];
                    if (activationOrders[index] != order) continue;
                    var obj = objects[index];
                    if (obj != null) action(obj);
                    else RemoveActive(index);
                }
            }
            finally { pool.Return(snapshot); }
        }

        private bool Owns(T obj)
        {
            if (obj == null)
            {
                return false;
            }

            int index = obj.PoolIndex;

            return (uint)index < (uint)count &&
                   ReferenceEquals(obj.OwnerPool, this) &&
                   ReferenceEquals(objects[index], obj);
        }

        #endregion
    }

    public abstract class PoolManager : MonoBehaviour
    {
        private readonly List<IManagedPool> managedPools =
            new List<IManagedPool>(4);

        /// <summary>Use the scene's existing items without creating a group or instances.</summary>
        public ComponentPool<T> CreatePreplaced<T>(T[] instances) where T : PoolItem
        {
            var pool = ComponentPool<T>.FromPreplaced(instances);
            managedPools.Add(pool);
            return pool;
        }

        public ComponentPool<T> Create<T>(
            T prefab,
            int initialSize = 5,
            int size = 100,
            PoolExhaustionPolicy exhaustionPolicy =
                PoolExhaustionPolicy.ReturnNull)
            where T : PoolItem
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(size),
                    size,
                    "Pool size must be greater than zero.");
            }

            GameObject group = new GameObject(prefab.name + "_Pool");
            group.transform.SetParent(transform, false);

            ComponentPool<T> pool = new ComponentPool<T>(
                prefab,
                group.transform,
                initialSize,
                size,
                exhaustionPolicy);

            managedPools.Add(pool);
            return pool;
        }

        /// <summary>
        /// Không tạo coroutine hoặc object tạm. Derived PoolManager có Update riêng
        /// cần override và gọi base.Update() để auto-return tiếp tục hoạt động.
        /// </summary>
        protected virtual void Update()
        {
            float currentTime = Time.time;

            for (int i = 0; i < managedPools.Count; i++)
            {
                managedPools[i].UpdateAutoReturns(currentTime);
            }
        }
        protected void ReturnAllManagedPools()
        {
            for (int i = managedPools.Count - 1; i >= 0; i--)
            {
                managedPools[i].ReturnAll();
            }
        }

        protected virtual void OnDestroy()
        {
            ReturnAllManagedPools();
            managedPools.Clear();
        }

        // Giữ contract cũ cho các PoolManager hiện tại trong project.
        protected abstract void ReturnAll();
    }
}

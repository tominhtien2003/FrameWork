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
        private int activeCount;
        private int autoReturnCount;
        private ulong nextActivationOrder;
        private bool exhaustionWarningLogged;

        public int Count => count;
        public int CountActive => activeCount;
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
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(capacity),
                    capacity,
                    "Pool capacity must be greater than zero.");
            }

            this.prefab = prefab;
            this.parent = parent;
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

            Warmup(initialSize);
        }

        #region CREATE

        private void Warmup(int amount)
        {
            amount = Mathf.Clamp(amount, 0, objects.Length);

            for (int i = 0; i < amount; i++)
            {
                CreateAt(count);
            }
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

            obj.PoolIndex = index;
            obj.OwnerPool = this;
            ResetAutoReturn(obj);
            //Vừa thêm
            obj.OnInit();
            //
            obj.DeActivePool();

            objects[index] = obj;

            if (index >= count)
            {
                count = index + 1;
            }

            return obj;
        }

        #endregion

        #region GET

        public T Get()
        {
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
            obj = GetInactiveObject();

            if (obj == null &&
                exhaustionPolicy == PoolExhaustionPolicy.ReuseOldest)
            {
                obj = ForceReuseOldest();
            }

            if (obj == null)
            {
                return false;
            }

            Activate(obj);
            exhaustionWarningLogged = false;
            return true;
        }

        private T GetInactiveObject()
        {
            for (int i = 0; i < count; i++)
            {
                if (returning[i]) continue;
                if (activeLookup[i] >= 0)
                {
                    if (objects[i] != null) continue;
                    RemoveActive(i);
                }

                T obj = objects[i];

                // Khôi phục slot nếu pooled object bị Destroy từ bên ngoài.
                return obj != null ? obj : CreateAt(i);
            }

            return Create();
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

        private void Activate(T obj)
        {
            int index = obj.PoolIndex;

            ResetAutoReturn(obj);
            activeLookup[index] = activeCount;
            activeIndices[activeCount] = index;
            activationOrders[index] = NextActivationOrder();
            activeCount++;

            try
            {
                obj.ActivePool();
                obj.OnGet();
            }
            catch
            {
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
                finally { returning[objectIndex] = false; }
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
            activationOrders[objectIndex] = 0;
            activeCount--;
        }

        public void ReturnAll()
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

            // Duyệt ngược để callback có thể Return chính item hiện tại an toàn.
            for (int activeSlot = activeCount - 1; activeSlot >= 0; activeSlot--)
            {
                int objectIndex = activeIndices[activeSlot];
                T obj = objects[objectIndex];

                if (obj != null)
                {
                    action(obj);
                }
                else
                {
                    RemoveActive(objectIndex);
                }
            }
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

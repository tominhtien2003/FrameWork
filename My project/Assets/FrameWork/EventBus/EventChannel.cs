using System;
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Channel riêng cho từng TEvent.
    /// Generic static giúp Publish không cần Dictionary, reflection hoặc boxing.
    /// </summary>
    internal sealed class EventChannel<TEvent> : IEventChannel where TEvent : struct, IGameEvent
    {
        public static readonly EventChannel<TEvent> Instance = new EventChannel<TEvent>();

        private const int InitialCapacity = 4;

        // Subscriber đang hoạt động. Slot có thể tạm null khi unsubscribe trong Publish.
        private GameEventHandler<TEvent>[] handlers = Array.Empty<GameEventHandler<TEvent>>();

        // Subscriber thêm trong Publish chỉ có hiệu lực từ lần Publish tiếp theo.
        private GameEventHandler<TEvent>[] pendingHandlers = Array.Empty<GameEventHandler<TEvent>>();

        private int slotCount;
        private int activeSubscriberCount;
        private int pendingCount;
        private int publishDepth;

        private bool registered;
        private bool needsCompaction;
        private bool clearRequested;

        public int SubscriberCount => activeSubscriberCount;

        private EventChannel()
        {
        }

        /// <summary>
        /// Đăng ký một handler. Duplicate handler bị bỏ qua.
        /// </summary>
        public bool Subscribe(GameEventHandler<TEvent> handler)
        {
            if (handler == null || Contains(handler))
            {
                return false;
            }

            EnsureRegistered();

            if (publishDepth > 0)
            {
                EnsurePendingCapacity(pendingCount + 1);
                pendingHandlers[pendingCount++] = handler;
                activeSubscriberCount++;
                return true;
            }

            EnsureHandlerCapacity(slotCount + 1);
            handlers[slotCount++] = handler;
            activeSubscriberCount++;
            return true;
        }

        /// <summary>
        /// Gỡ handler an toàn, kể cả khi đang Publish hoặc Publish lồng nhau.
        /// </summary>
        public bool Unsubscribe(GameEventHandler<TEvent> handler)
        {
            if (handler == null)
            {
                return false;
            }

            for (int i = 0; i < pendingCount; i++)
            {
                if (pendingHandlers[i] != handler)
                {
                    continue;
                }

                RemovePendingAt(i);
                activeSubscriberCount--;
                return true;
            }

            for (int i = 0; i < slotCount; i++)
            {
                if (handlers[i] != handler)
                {
                    continue;
                }

                activeSubscriberCount--;

                if (publishDepth > 0)
                {
                    handlers[i] = null;
                    needsCompaction = true;
                }
                else
                {
                    RemoveHandlerAt(i);
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Gửi event đồng bộ theo thứ tự subscriber được đăng ký.
        /// Một listener bị exception không làm dừng các listener còn lại.
        /// </summary>
        public void Publish(in TEvent eventData)
        {
            if (activeSubscriberCount == 0 || slotCount == 0)
            {
                return;
            }

            publishDepth++;
            int invocationCount = slotCount;

            try
            {
                for (int i = 0; i < invocationCount; i++)
                {
                    GameEventHandler<TEvent> handler = handlers[i];

                    if (handler == null)
                    {
                        continue;
                    }

                    try
                    {
                        handler(in eventData);
                    }
                    catch (Exception exception)
                    {
                        // Allocation chỉ có trên error path.
                        Debug.LogException(exception);
                    }
                }
            }
            finally
            {
                publishDepth--;

                if (publishDepth == 0)
                {
                    CompletePendingChanges();
                }
            }
        }

        /// <summary>
        /// Xóa toàn bộ subscriber của channel hiện tại.
        /// </summary>
        public void Clear()
        {
            if (slotCount > 0)
            {
                Array.Clear(handlers, 0, slotCount);
            }

            if (pendingCount > 0)
            {
                Array.Clear(pendingHandlers, 0, pendingCount);
            }

            activeSubscriberCount = 0;
            pendingCount = 0;

            if (publishDepth > 0)
            {
                clearRequested = true;
                needsCompaction = false;
                return;
            }

            slotCount = 0;
            clearRequested = false;
            needsCompaction = false;
        }

        private bool Contains(GameEventHandler<TEvent> handler)
        {
            for (int i = 0; i < slotCount; i++)
            {
                if (handlers[i] == handler)
                {
                    return true;
                }
            }

            for (int i = 0; i < pendingCount; i++)
            {
                if (pendingHandlers[i] == handler)
                {
                    return true;
                }
            }

            return false;
        }

        private void CompletePendingChanges()
        {
            if (clearRequested)
            {
                slotCount = 0;
                clearRequested = false;
                needsCompaction = false;
            }
            else if (needsCompaction)
            {
                CompactHandlers();
            }

            if (pendingCount <= 0)
            {
                return;
            }

            EnsureHandlerCapacity(slotCount + pendingCount);

            for (int i = 0; i < pendingCount; i++)
            {
                handlers[slotCount++] = pendingHandlers[i];
                pendingHandlers[i] = null;
            }

            pendingCount = 0;
        }

        /// <summary>
        /// Dồn các slot null sau Publish, không tạo mảng mới.
        /// </summary>
        private void CompactHandlers()
        {
            int writeIndex = 0;

            for (int readIndex = 0; readIndex < slotCount; readIndex++)
            {
                GameEventHandler<TEvent> handler = handlers[readIndex];

                if (handler == null)
                {
                    continue;
                }

                if (writeIndex != readIndex)
                {
                    handlers[writeIndex] = handler;
                    handlers[readIndex] = null;
                }

                writeIndex++;
            }

            if (writeIndex < slotCount)
            {
                Array.Clear(handlers, writeIndex, slotCount - writeIndex);
            }

            slotCount = writeIndex;
            needsCompaction = false;
        }

        private void RemoveHandlerAt(int index)
        {
            int moveCount = slotCount - index - 1;

            if (moveCount > 0)
            {
                Array.Copy(handlers, index + 1, handlers, index, moveCount);
            }

            handlers[--slotCount] = null;
        }

        private void RemovePendingAt(int index)
        {
            int moveCount = pendingCount - index - 1;

            if (moveCount > 0)
            {
                Array.Copy(pendingHandlers, index + 1, pendingHandlers, index, moveCount);
            }

            pendingHandlers[--pendingCount] = null;
        }

        /// <summary>
        /// Resize chỉ xảy ra khi Subscribe vượt capacity hiện tại.
        /// Publish không resize và không allocation.
        /// </summary>
        private void EnsureHandlerCapacity(int requiredCapacity)
        {
            if (handlers.Length >= requiredCapacity)
            {
                return;
            }

            int newCapacity = handlers.Length == 0
                ? InitialCapacity
                : handlers.Length * 2;

            while (newCapacity < requiredCapacity)
            {
                newCapacity *= 2;
            }

            Array.Resize(ref handlers, newCapacity);
        }

        private void EnsurePendingCapacity(int requiredCapacity)
        {
            if (pendingHandlers.Length >= requiredCapacity)
            {
                return;
            }

            int newCapacity = pendingHandlers.Length == 0 ? InitialCapacity : pendingHandlers.Length * 2;

            while (newCapacity < requiredCapacity)
            {
                newCapacity *= 2;
            }

            Array.Resize(ref pendingHandlers, newCapacity);
        }

        private void EnsureRegistered()
        {
            if (registered)
            {
                return;
            }

            registered = true;
            EventBusRegistry.Register(this);
        }
    }
}

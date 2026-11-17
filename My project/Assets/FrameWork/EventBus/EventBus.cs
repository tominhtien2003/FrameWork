using UnityEngine;

namespace FrameWork
{
    public static class EventBus
    {
        /// <summary>
        /// Đăng ký listener và trả về token struct có thể Dispose.
        /// </summary>
        public static EventSubscription<TEvent> Subscribe<TEvent>(GameEventHandler<TEvent> handler) where TEvent : struct, IGameEvent
        {
            bool subscribed = EventChannel<TEvent>.Instance.Subscribe(handler);

            return subscribed
                ? new EventSubscription<TEvent>(handler)
                : default;
        }

        /// <summary>
        /// Gỡ listener đã đăng ký.
        /// </summary>
        public static bool Unsubscribe<TEvent>(GameEventHandler<TEvent> handler) where TEvent : struct, IGameEvent
        {
            return EventChannel<TEvent>.Instance.Unsubscribe(handler);
        }

        /// <summary>
        /// Publish event đồng bộ, không boxing và không lookup Dictionary theo Type.
        /// </summary>
        public static void Publish<TEvent>(in TEvent eventData) where TEvent : struct, IGameEvent
        {
            EventChannel<TEvent>.Instance.Publish(in eventData);
        }

        public static void Clear<TEvent>() where TEvent : struct, IGameEvent
        {
            EventChannel<TEvent>.Instance.Clear();
        }

        public static void ClearAll()
        {
            EventBusRegistry.ClearAll();
        }

        public static int GetSubscriberCount<TEvent>() where TEvent : struct, IGameEvent
        {
            return EventChannel<TEvent>.Instance.SubscriberCount;
        }

        public static int RegisteredChannelCount => EventBusRegistry.ChannelCount;

        /// <summary>
        /// Xóa static subscriber cũ khi Enter Play Mode bật tùy chọn tắt Domain Reload.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            ClearAll();
        }
    }
}

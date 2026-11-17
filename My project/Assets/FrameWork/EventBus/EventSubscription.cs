using System;

namespace FrameWork
{
    /// <summary>
    /// Token subscription dạng struct, không tạo object heap.
    /// Lưu token vào field và Dispose trong OnDisable hoặc OnDestroy.
    /// </summary>
    public readonly struct EventSubscription<TEvent> : IDisposable where TEvent : struct, IGameEvent
    {
        private readonly GameEventHandler<TEvent> handler;

        internal EventSubscription(GameEventHandler<TEvent> handler)
        {
            this.handler = handler;
        }

        public bool IsValid => handler != null;

        public void Dispose()
        {
            if (handler != null)
            {
                EventBus.Unsubscribe(handler);
            }
        }
    }
}

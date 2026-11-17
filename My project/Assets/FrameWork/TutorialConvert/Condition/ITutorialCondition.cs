using System;

namespace FrameWork
{
    /// <summary>
    /// Runtime object chịu trách nhiệm kiểm tra khi nào
    /// Tutorial Step được hoàn thành.
    ///
    /// Ví dụ:
    ///
    /// Begin()
    ///     ↓
    /// Subscribe Event
    ///     ↓
    /// Wait Event
    ///     ↓
    /// Condition satisfied
    ///     ↓
    /// onSatisfied()
    ///
    /// End()
    ///     ↓
    /// Unsubscribe EventBus
    /// </summary>
    public interface ITutorialCondition
    {
        /// <summary>
        /// Bắt đầu condition.
        /// </summary>
        void Begin(Action onSatisfied);

        /// <summary>
        /// Dừng condition và cleanup listener/resource.
        /// </summary>
        void End();
    }
}

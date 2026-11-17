using System;

namespace FrameWork
{
    /// <summary>Điều khiển một timer. Handle cũ không ảnh hưởng timer mới khi ô lưu trữ được tái sử dụng.</summary>
    public readonly struct TimerHandle : IEquatable<TimerHandle>
    {
        internal readonly int Slot;
        internal readonly ulong Version;
        internal TimerHandle(int slot, ulong version) { Slot = slot; Version = version; }

        /// <summary>True nếu timer chưa hoàn tất hoặc bị hủy, kể cả khi đang tạm dừng.</summary>
        public bool IsActive => TimerService.IsActive(this);
        public bool IsPaused => TimerService.IsPaused(this);
        public bool IsRunning => IsActive && !IsPaused;
        /// <summary>Số giây còn lại đến lần gọi tiếp theo; bằng 0 khi handle không còn hiệu lực.</summary>
        public float Remaining => TimerService.Remaining(this);
        /// <summary>Tiến độ chu kỳ hiện tại từ 0 đến 1; bằng 1 khi handle không còn hiệu lực.</summary>
        public float Progress => TimerService.Progress(this);
        /// <summary>Hủy mà không gọi callback; trả false nếu timer đã kết thúc hoặc bị hủy trước đó.</summary>
        public bool Cancel() => TimerService.Cancel(this);
        public bool Pause() => TimerService.Pause(this);
        public bool Resume() => TimerService.Resume(this);
        /// <summary>Đếm lại đủ thời gian ban đầu và số lần lặp ban đầu. Giữ nguyên trạng thái tạm dừng.</summary>
        public bool Reset() => TimerService.Reset(this);
        public bool Equals(TimerHandle other) => Slot == other.Slot && Version == other.Version;
        public override bool Equals(object obj) => obj is TimerHandle other && Equals(other);
        public override int GetHashCode() => unchecked(Slot * 397 ^ Version.GetHashCode());
        public static bool operator ==(TimerHandle left, TimerHandle right) => left.Equals(right);
        public static bool operator !=(TimerHandle left, TimerHandle right) => !left.Equals(right);
    }
}

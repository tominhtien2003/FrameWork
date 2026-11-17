using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork
{
    /// <summary>
    /// Hồi chiêu theo khóa, dùng trên luồng chính. Khóa chuỗi được dùng chung toàn game.
    /// Với nhiều nhân vật, mỗi kỹ năng nên giữ một object làm khóa riêng: readonly object attackKey = new object();
    /// Ví dụ: if (!Cooldown.TryStart(attackKey, 1f, owner: this)) return; Attack();
    /// </summary>
    public static class Cooldown
    {
        /// <summary>Chỉ bắt đầu nếu khóa đang sẵn sàng. Trả true để bên gọi thực hiện kỹ năng ngay lúc này.</summary>
        public static bool TryStart(object key, float seconds, Action onReady = null, bool unscaledTime = false,
            Object owner = null, bool cancelOnDisable = true) =>
            TimerService.TryStartCooldown(key, seconds, onReady, unscaledTime, owner, cancelOnDisable);

        /// <summary>True nếu chưa có hồi chiêu hoặc đã hoàn tất/bị hủy.</summary>
        public static bool IsReady(object key) => !GetHandle(key).IsActive;
        public static float Remaining(object key) => GetHandle(key).Remaining;
        public static float Progress(object key) => GetHandle(key).Progress;
        /// <summary>Lấy handle để Pause, Resume hoặc Reset thời gian hồi chiêu đang chạy.</summary>
        public static TimerHandle GetHandle(object key) => TimerService.CooldownHandle(key);
        /// <summary>Xóa hồi chiêu để sẵn sàng dùng ngay, không gọi onReady.</summary>
        public static bool Clear(object key) => GetHandle(key).Cancel();
    }
}

using System;

namespace FrameWork
{
    /// <summary>Điều khiển một lượt rung; dừng lượt này không hủy các lượt rung khác đang chồng lên camera.</summary>
    public readonly struct CameraShakeHandle : IEquatable<CameraShakeHandle>
    {
        internal readonly int Slot;
        internal readonly ulong Version;
        internal CameraShakeHandle(int slot, ulong version) { Slot = slot; Version = version; }
        public bool IsActive => CameraShake.IsActive(this);
        public float Remaining => CameraShake.Remaining(this);
        /// <summary>Dừng lượt rung này và gỡ độ lệch hiện tại. Các lượt khác được tính lại trong LateUpdate.</summary>
        public bool Stop() => CameraShake.Stop(this);
        public bool Equals(CameraShakeHandle other) => Slot == other.Slot && Version == other.Version;
        public override bool Equals(object obj) => obj is CameraShakeHandle other && Equals(other);
        public override int GetHashCode() => unchecked(Slot * 397 ^ Version.GetHashCode());
        public static bool operator ==(CameraShakeHandle left, CameraShakeHandle right) => left.Equals(right);
        public static bool operator !=(CameraShakeHandle left, CameraShakeHandle right) => !left.Equals(right);
    }
}

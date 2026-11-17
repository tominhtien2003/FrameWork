using System;
using System.Collections.Generic;
using FrameWork.Tasks;
using UnityEngine;

namespace FrameWork
{
    [Serializable]
    public sealed class LuckyWheelSlot
    {
        [Tooltip("Tên hiển thị trên ô vòng quay và khi hiện kết quả, ví dụ: 100 vàng.")]
        public string Title;
        [Tooltip("Hình phần thưởng trên ô. Để trống thì Image của ô sẽ được ẩn.")]
        public Sprite Icon;
        [Tooltip("Trọng số trúng thưởng. Tỷ lệ = trọng số ô / tổng trọng số. Ví dụ 1, 1, 2 tương ứng 25%, 25%, 50%. Đặt 0 để ô không trúng; góc ô vẫn bằng các ô khác.")]
        [Min(0)] public int Weight = 1;
        [Tooltip("Các phần thưởng nhận khi trúng ô này. Key là mã tiền/vật phẩm, Amount là số lượng. Game tự cấp thưởng qua RewardsClaimed.")]
        public List<TaskReward> Rewards = new List<TaskReward>();
    }

    [CreateAssetMenu(fileName = "LuckyWheelConfig", menuName = "FrameWork/Lucky Wheel/Config")]
    public sealed class LuckyWheelConfig : ScriptableObject
    {
        [Tooltip("Khóa lưu số lượt đã dùng trong PlayerPrefs. Mỗi vòng quay dùng khóa riêng; đổi khóa sẽ bắt đầu dữ liệu lượt mới.")]
        public string SaveKey = "framework.lucky_wheel.v1";
        [Tooltip("Số lượt quay miễn phí được cấp. Đặt 0 để chỉ quay bằng Ads nếu HasAds bật. Hiện lượt Ads chỉ ghi log trong Editor rồi quay ngay.")]
        [Min(0)] public int FreeSpins = 3;
        [Tooltip("Bật: cấp lại đủ FreeSpins mỗi ngày lịch theo giờ máy, không cộng dồn lượt thừa. Tắt: chỉ cấp một lần, lưu số lượt đã dùng qua các lần mở game.")]
        public bool ResetFreeSpinsDaily;
        [Tooltip("Bật: hết lượt miễn phí vẫn được quay lượt Ads. Hiện chỉ ghi log trong Editor rồi quay ngay, chưa tích hợp SDK quảng cáo. Tắt: hết lượt miễn phí thì khóa quay.")]
        public bool HasAds = true;
        [Tooltip("Size của danh sách là số ô. Các ô có góc bằng nhau, xếp theo chiều kim đồng hồ. Ví dụ 8 ô thì mỗi ô 45°. Hình nền vòng quay cần khớp số ô này.")]
        public List<LuckyWheelSlot> Slots = new List<LuckyWheelSlot>();
        [Tooltip("Góc bắt đầu ô 0, tính theo chiều kim đồng hồ từ phía trên của WheelRoot. Đơn vị độ; 0 là phía trên, 90 là bên phải. Dùng để căn ranh giới ô với hình nền.")]
        public float AngleOffset;

        public int SlotCount => Slots == null ? 0 : Slots.Count;
        public float SlotAngle => SlotCount > 0 ? 360f / SlotCount : 0f;

        public Vector2 GetAngleRange(int index)
        {
            if (index < 0 || index >= SlotCount) throw new ArgumentOutOfRangeException(nameof(index));
            return new Vector2(AngleOffset + index * SlotAngle, AngleOffset + (index + 1) * SlotAngle);
        }

        public int GetSlotIndex(float clockwiseAngle)
        {
            if (SlotCount == 0) return -1;
            return Mathf.Min(SlotCount - 1,
                Mathf.FloorToInt(Mathf.Repeat(clockwiseAngle - AngleOffset, 360f) / SlotAngle));
        }
    }
}

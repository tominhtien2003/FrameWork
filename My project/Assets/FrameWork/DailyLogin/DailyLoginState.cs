using UnityEngine.Scripting.APIUpdating;
using System;

namespace FrameWork
{
    [MovedFrom("FrameWork.DailyLogin")]
    public enum DailyLoginDayStatus
    {
        Locked = 0,
        Claimable = 1,
        Claimed = 2
    }

    [Serializable]
    [MovedFrom("FrameWork.DailyLogin")]
    public sealed class DailyLoginState
    {
        public int Version = 1;
        // Chỉ tăng mốc khi thực sự nhận thưởng, không tăng khi đăng nhập hoặc bỏ lỡ ngày.
        public int NextDayIndex;
        // Ngày nhận gần nhất yyyyMMdd; không lưu thời điểm để tránh yêu cầu chờ đủ 24 giờ.
        public string LastClaimDay;
    }
}

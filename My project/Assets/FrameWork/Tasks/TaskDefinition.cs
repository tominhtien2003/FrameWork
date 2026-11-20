using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [Serializable]
    [MovedFrom("FrameWork.Tasks")]
    public sealed class TaskDefinition
    {
        public string Id; 
        
        [Tooltip("Key lưu tiến trình nhiệm vụ. Nếu đổi key thì tiến trình cũ sẽ không đọc được nữa.")]
        public string ProgressKey;
        
        [Tooltip("Tên hiển thị của nhiệm vụ")]
        public string Title;
        
        [Tooltip("Mô tả hiển thị của nhiệm vụ")]
        public string Description;
        
        [Tooltip("Icon hiển thị của nhiệm vụ.")]
        public Sprite Icon;
        
        [Tooltip("Số lượng cần đạt để nhận thưởng.")]
        public int Target = 1; 
        
        [Tooltip("Số sao nhận được khi nhận thưởng nhiệm vụ.")]
        public int RewardStars = 1;

        [Tooltip("Cho phép xem quảng cáo để bù tiến độ còn thiếu của riêng nhiệm vụ này.")]
        public bool AllowAds;
        
        [Min(1), Tooltip("Tiến độ cộng thêm sau mỗi lượt quảng cáo thành công.")]
        public int ProgressPerAd = 3;
        
        [Min(1), Tooltip("Số lượt quảng cáo tối đa cho nhiệm vụ trong ngày.")]
        public int MaxAdsPerTask = 2;

        [Tooltip("Các phần thưởng game tự cấp khi nhận nhiệm vụ, ví dụ tiền, gem hoặc vật phẩm.")]
        public List<TaskReward> Rewards = new List<TaskReward>();

        internal TaskDefinition Copy()
        {
            var copy = (TaskDefinition)MemberwiseClone();
            copy.Rewards = new List<TaskReward>();
            if (Rewards != null)
            {
                foreach (var reward in Rewards) copy.Rewards.Add(reward?.Copy());
            }
            return copy;
        }
    }
    
    [Serializable]
    [MovedFrom("FrameWork.Tasks")]
    public sealed class TaskReward
    {
        public string Key;
        [Min(1)] public int Amount = 1;

        internal TaskReward Copy() => (TaskReward)MemberwiseClone();
    }

    [Serializable]
    [MovedFrom("FrameWork.Tasks")]
    public sealed class TaskProgress
    {
        public string Key;
        public int Amount;
    }

    /// <summary>Tiến độ quảng cáo riêng theo Id nhiệm vụ, không chia sẻ theo ProgressKey.</summary>
    [Serializable]
    [MovedFrom("FrameWork.Tasks")]
    public sealed class TaskAdProgress
    {
        public string TaskId;
        public int AdsWatched;
        public int Progress;
    }

    // Lưu trạng thái nhiệm vụ hàng ngày. Game tự lưu vào PlayerPrefs theo key của DailyTaskConfig. Nếu đổi key thì dữ liệu cũ sẽ không đọc được nữa.
    [Serializable]
    [MovedFrom("FrameWork.Tasks")]
    public sealed class DailyTaskState
    {
        [Tooltip("Phiên bản dữ liệu. Nếu đổi cấu trúc lưu thì tăng số này để game tự tạo lại dữ liệu mới.")]
        public int Version = 1;
        
        [Tooltip("Ngày áp dụng, định dạng yyyyMMdd.")]
        public string Day;
        
        [Tooltip("Số sao hiện có của người chơi. Game tự trừ sao khi nhận thưởng.")]
        public int Stars; 
        
        [Tooltip("Danh sách nhiệm vụ đang hiển thị.")]
        public List<string> Slots = new List<string>();
        
        [Tooltip("Danh sách nhiệm vụ đã nhận thưởng.")]
        public List<string> Claimed = new List<string>();
        
        [Tooltip("Danh sách nhiệm vụ đã hoàn thành.")]
        public List<string> Completed = new List<string>();
        
        [Tooltip("Danh sách tiến trình nhiệm vụ. Game tự lưu tiến trình theo key của TaskDefinition.")]
        public List<TaskProgress> Progress = new List<TaskProgress>();

        [Tooltip("Danh sách tiến trình quảng cáo riêng theo Id nhiệm vụ. Game tự lưu tiến trình quảng cáo theo Id của TaskDefinition.")]
        public List<TaskAdProgress> AdProgress = new List<TaskAdProgress>();
    }
}

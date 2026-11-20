using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [MovedFrom("FrameWork.Tasks")]
    public enum TaskBoardMode
    {
        Rotating = 0, // Nhận xong thay task; mỗi ProgressKey chỉ hiện một task chưa nhận.
        FixedMilestones = 1 // Hiện tất cả mốc theo cấu hình, nhận xong giữ trạng thái đã nhận.
    }

    [CreateAssetMenu(fileName = "DailyTaskConfig", menuName = "FrameWork/Tasks/Daily Task Config")]
    [MovedFrom("FrameWork.Tasks")]
    public sealed class DailyTaskConfig : ScriptableObject
    {
        //SaveKey là khóa lưu dữ liệu nhiệm vụ; game tự lưu vào PlayerPrefs theo key này. Nếu đổi key thì dữ liệu cũ sẽ không đọc được nữa.
        [Tooltip("Khóa lưu dữ liệu nhiệm vụ.")]
        public string SaveKey = "framework.daily_tasks.v1";
        
        [Tooltip("Rotating: thay nhiệm vụ. FixedMilestones: hiện toàn bộ mốc, cho phép dùng chung ProgressKey.")]
        public TaskBoardMode Mode = TaskBoardMode.Rotating;

        [Tooltip("Số lượng nhiệm vụ hiển thị cùng lúc ở chế độ Rotating. FixedMilestones hiển thị toàn bộ Tasks.")]
        [Min(1)] public int SlotCount = 4; 
        
        [Tooltip("Giá của phần thưởng đổi sao. Game tự trừ sao của người chơi khi nhận thưởng.")]
        [Min(1)] public int RewardStarCost = 100; 
        
        [Tooltip("Key của phần thưởng. Game tự cấp phần thưởng theo key này; ví dụ 'money' hay 'gems'.")]
        public string RewardKey = "money"; 
        
        [Tooltip("Số lượng phần thưởng nhận được của phần thưởng đổi sao. Game tự cấp phần thưởng theo key và số lượng này.")]
        [Min(1)] public int RewardAmount = 2000; 
        
        [Tooltip("Danh sách nhiệm vụ của SaveKey này.")]
        public List<TaskDefinition> Tasks = new List<TaskDefinition>();
    }
}

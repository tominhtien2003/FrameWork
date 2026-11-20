using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [MovedFrom("FrameWork.Tasks")]
    public sealed class DailyTaskManager : MonoBehaviour
    {
        // Cho phép nhiều bảng độc lập, nhưng chỉ một manager được ghi mỗi khóa lưu.
        private static readonly Dictionary<string, DailyTaskManager> Boards = new Dictionary<string, DailyTaskManager>(StringComparer.Ordinal);
        private string _registeredKey;
        [SerializeField] private DailyTaskConfig config;
        private DailyTaskService _service;
        
        // Kiểm tra mỗi giây để refresh ngày, Tránh trường hợp treo Game qua ngày mà không làm gì cả
        private float _nextDayCheck;
        
        private string _saveKey;
        private int _rewardCost;
        private string _rewardKey;
        private int _rewardAmount;
        
        /// <summary>Đang nhận thưởng đổi sao. Chặn callback gọi lồng lại ClaimReward trong lúc đang xử lý lượt hiện tại.</summary>
        private bool _claimingReward;
        
        /// <summary>Đang nhận thưởng nhiệm vụ. Chặn callback gọi lồng lại ClaimTask trong lúc đang xử lý lượt hiện tại.</summary>
        private bool _claimingTask;
        

        /// <summary>UI đăng ký để cập nhật khi trạng thái nhiệm vụ thay đổi.</summary>
        public event Action Changed;
        
        /// <summary>Game đăng ký để cấp thưởng theo khóa và số lượng. Trạng thái task đã lưu trước khi gọi.</summary>
        public event Action<string, int> RewardClaimed;
        
        /// <summary>
        /// Game đăng ký một nơi cấp toàn bộ thưởng của nhiệm vụ: mã task và danh sách Key/Amount.
        /// Đã lưu trạng thái nhận trước khi gọi. Callback cần đồng bộ và không ném exception.
        /// </summary>
        public event Action<string, IReadOnlyList<TaskReward>> TaskRewardsClaimed;

        public DailyTaskService Service
        {
            get { Initialize(); return _service; }
        }


        private void Awake()
        {
            if (config == null || string.IsNullOrWhiteSpace(config.SaveKey))
                throw new InvalidOperationException("Cần gán DailyTaskConfig với SaveKey hợp lệ.");
            if (Boards.TryGetValue(config.SaveKey, out var existing) && existing != null && existing != this)
            {
                Destroy(gameObject);
                return;
            }
            Initialize();
            Boards[config.SaveKey] = this;
            _registeredKey = config.SaveKey;
        }
        
        public void Initialize()
        {
            if (_service != null) return;
            
            _saveKey = config.SaveKey;
            _rewardCost = config.RewardStarCost;
            _rewardKey = config.RewardKey;
            _rewardAmount = config.RewardAmount;
            
            DailyTaskState saved = null;
            string json = PlayerPrefs.GetString(_saveKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<DailyTaskState>(json); }
                catch (ArgumentException) { Debug.LogWarning("Invalid daily task JSON; starting a new board.", this); }
            }
            _service = new DailyTaskService(config.Tasks, config.SlotCount, saved, mode: config.Mode);
            _service.Changed += HandleChanged;
            Save();
        }
        

        #region API 

        /// <summary>Nhận nhiệm vụ và cấp danh sách thưởng qua TaskRewardsClaimed; sao vẫn do service quản lý.</summary>
        public bool ClaimTask(int slot, string expectedId)
        {
            Initialize();
            if (_claimingTask) return false;
            var task = _service.GetTask(slot);
            var deliver = TaskRewardsClaimed;
            // Có thưởng ngoài sao mà chưa nối nơi cấp thì giữ nguyên nhiệm vụ để người chơi nhận sau.
            if (task == null || task.Id != expectedId || (task.Rewards.Count > 0 && deliver == null)) return false;
            _claimingTask = true;
            try
            {
                if (!_service.Claim(slot, expectedId, out var rewards)) return false;
                PlayerPrefs.Save();
                if (rewards.Count > 0) deliver(expectedId, rewards);
                return true;
            }
            finally { _claimingTask = false; }
        }

        /// <summary>Đổi sao theo cấu hình. Game tự cấp tiền/vật phẩm qua RewardClaimed.</summary>
        public bool ClaimReward()
        {
            Initialize();
            // Chưa có nơi xử lý cấp thưởng thì không trừ sao của người chơi.
            var deliver = RewardClaimed;
            if (_claimingReward || deliver == null) return false;
            // Chặn callback gọi lồng lại ClaimReward trong lúc đang xử lý lượt hiện tại.
            _claimingReward = true;
            try
            {
                if (!_service.TrySpendStars(_rewardCost)) return false;
                PlayerPrefs.Save();
                deliver(_rewardKey, _rewardAmount);
                return true;
            }
            finally { _claimingReward = false; }
        }

        #endregion

        private void Update()
        {
            if (_service == null || Time.unscaledTime < _nextDayCheck) return;
            _nextDayCheck = Time.unscaledTime + 1f;
            _service.RefreshDay();
        }

        private void HandleChanged()
        {
            Save();
            Changed?.Invoke();
        }
        
        public void Save()
        {
            if (_service != null) PlayerPrefs.SetString(_saveKey, JsonUtility.ToJson(_service.CaptureState()));
        }
        

        private void OnApplicationPause(bool paused)
        {
            if (_service == null) return;
            if (!paused) _service.RefreshDay();
            Save();
            PlayerPrefs.Save();
        }

        private void OnApplicationQuit() { Save(); PlayerPrefs.Save(); }
        private void OnDestroy()
        {
            if (_registeredKey != null && Boards.TryGetValue(_registeredKey, out var owner) && owner == this)
                Boards.Remove(_registeredKey);
            if (_service == null) return;
            _service.Changed -= HandleChanged;
            Save();
            PlayerPrefs.Save();
        }
    }
}

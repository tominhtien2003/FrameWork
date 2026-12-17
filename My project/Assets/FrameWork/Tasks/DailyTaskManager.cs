using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [MovedFrom("FrameWork.Tasks")]
    public sealed class DailyTaskManager : MonoBehaviour, IRewardSource
    {
        // Cho phép nhiều bảng độc lập, nhưng chỉ một manager được ghi mỗi khóa lưu.
        private static readonly Dictionary<string, DailyTaskManager> Boards = new Dictionary<string, DailyTaskManager>(StringComparer.Ordinal);
        private string _registeredKey;
        [SerializeField] private DailyTaskConfig config;
        private DailyTaskService _service;
        private readonly DailyTaskState _saveBuffer = new DailyTaskState();
        
        // Kiểm tra mỗi giây để refresh ngày, Tránh trường hợp treo Game qua ngày mà không làm gì cả
        private float _nextDayCheck;
        
        private string _saveKey;
        private RewardJournal journal;
        public bool CanRecover => !_claimingTask && !_claimingReward;
        public string SaveKey => _saveKey ?? config?.SaveKey;
        public bool HasPending { get { Initialize(); return journal.HasPending; } }
        public PendingReward Pending { get { Initialize(); return journal.Read(); } }
        public bool Acknowledge(int id)
        {
            Initialize();
            if (_claimingTask || _claimingReward || !journal.Acknowledge(id)) return false;
            RewardJournal.Notify(Changed);
            return true;
        }
        private int _rewardCost;
        private string _rewardKey;
        private int _rewardAmount;
        
        /// <summary>Đang nhận thưởng đổi sao. Chặn callback gọi lồng lại ClaimReward trong lúc đang xử lý lượt hiện tại.</summary>
        private bool _claimingReward;
        
        /// <summary>Đang nhận thưởng nhiệm vụ. Chặn callback gọi lồng lại ClaimTask trong lúc đang xử lý lượt hiện tại.</summary>
        private bool _claimingTask;
        

        /// <summary>UI đăng ký để cập nhật khi trạng thái nhiệm vụ thay đổi.</summary>
        public event Action Changed;
        
        /// <summary>Cấp thưởng đồng bộ. Ném exception nếu chưa cấp thành công. Trạng thái task đã lưu trước khi gọi.</summary>
        public event Action<string, int> RewardClaimed;
        internal event Func<string, bool> AcceptsRewardKey;
        
        /// <summary>
        /// Game đăng ký một nơi cấp toàn bộ thưởng của nhiệm vụ: mã task và danh sách Key/Amount.
        /// Đã lưu trạng thái nhận trước khi gọi. Callback cần đồng bộ. Nếu chưa cấp thưởng thành công, phải ném exception để giữ giao dịch chờ.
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
        }
        
        public void Initialize()
        {
            if (_service != null) return;
            
            if (config == null || string.IsNullOrWhiteSpace(config.SaveKey))
                throw new InvalidOperationException("Cần gán DailyTaskConfig với SaveKey hợp lệ.");
            if (Boards.TryGetValue(config.SaveKey, out var owner) && owner != null && owner != this)
                throw new InvalidOperationException("Đã có DailyTaskManager dùng SaveKey này.");
            _saveKey = config.SaveKey;
            journal = new RewardJournal(_saveKey);
            _rewardCost = config.RewardStarCost;
            _rewardKey = config.RewardKey;
            _rewardAmount = config.RewardAmount;
            
            DailyTaskState saved = null;
            string json = PlayerPrefs.GetString(_saveKey, "");
            if (PlayerPrefs.HasKey(_saveKey) && string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("Empty or invalid save: " + _saveKey);
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<DailyTaskState>(json); }
                catch (ArgumentException error)
                {
                    throw new InvalidOperationException("Invalid daily task JSON. Original save preserved.", error);
                }
                if (saved == null || !DateTime.TryParseExact(saved.Day, "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
                    throw new InvalidOperationException("Invalid daily task date. Original save preserved.");
            }
            _service = new DailyTaskService(config.Tasks, config.SlotCount, saved, mode: config.Mode);
            Boards[_saveKey] = this;
            _registeredKey = _saveKey;
            _service.Changed += HandleChanged;
            Save();
        }
        

        #region API 

        /// <summary>Nhận nhiệm vụ và cấp danh sách thưởng qua TaskRewardsClaimed; sao vẫn do service quản lý.</summary>
        public bool ClaimTask(int slot, string expectedId)
        {
            Initialize();
            if (_claimingTask || _claimingReward || journal.HasPending) return false;
            var task = _service.GetTask(slot);
            var deliver = TaskRewardsClaimed;
            // Có thưởng ngoài sao mà chưa nối nơi cấp thì giữ nguyên nhiệm vụ để người chơi nhận sau.
            if (task == null || task.Id != expectedId || (task.Rewards.Count > 0 && !RewardJournal.HasSingleReceiver(deliver))) return false;
            _claimingTask = true;
            _service.DeferChanges();
            try
            {
                if (!_service.Claim(slot, expectedId, out var rewards)) return false;
                Save();
                if (rewards.Count == 0) PlayerPrefs.Save();
                else
                {
                    int id = journal.Begin(PendingReward.Encode(expectedId, slot, rewards));
                    deliver(expectedId, rewards);
                    journal.Acknowledge(id);
                }
                return true;
            }
            finally
            {
                try { _service.PublishChanges(); }
                finally { _claimingTask = false; }
            }
        }

        /// <summary>Đổi sao theo cấu hình. Game tự cấp tiền/vật phẩm qua RewardClaimed.</summary>
        public bool ClaimReward()
        {
            Initialize();
            // Chưa có nơi xử lý cấp thưởng thì không trừ sao của người chơi.
            if (string.IsNullOrWhiteSpace(_rewardKey) || _rewardAmount <= 0 || _rewardCost <= 0) return false;
            var deliver = RewardClaimed;
            if (AcceptsRewardKey != null && !AcceptsRewardKey(_rewardKey)) return false;
            if (_claimingTask || _claimingReward || journal.HasPending || !RewardJournal.HasSingleReceiver(deliver)) return false;
            // Chặn callback gọi lồng lại ClaimReward trong lúc đang xử lý lượt hiện tại.
            _claimingReward = true;
            _service.DeferChanges();
            try
            {
                if (!_service.TrySpendStars(_rewardCost)) return false;
                Save();
                var items = new[] { new TaskReward { Key = _rewardKey, Amount = _rewardAmount } };
                int id = journal.Begin(PendingReward.Encode("stars", -1, items));
                deliver(_rewardKey, _rewardAmount);
                journal.Acknowledge(id);
                return true;
            }
            finally
            {
                try { _service.PublishChanges(); }
                finally { _claimingReward = false; }
            }
        }

        #endregion

        private void Update()
        {
            if (_service == null || Time.unscaledTime < _nextDayCheck) return;
            _nextDayCheck = Time.unscaledTime + 1f;
            _service.RefreshDay();
        }

        private bool dirty;
        private void LateUpdate()
        {
            if (dirty) Save();
        }

        private void OnDisable()
        {
            if (dirty) Save();
        }

        private void HandleChanged()
        {
            dirty = true;
            if (!isActiveAndEnabled) Save();
            RewardJournal.Notify(Changed);
        }
        
        public void Save()
        {
            if (_service == null) return;
            _service.CopyStateTo(_saveBuffer);
            PlayerPrefs.SetString(_saveKey, JsonUtility.ToJson(_saveBuffer));
            dirty = false;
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

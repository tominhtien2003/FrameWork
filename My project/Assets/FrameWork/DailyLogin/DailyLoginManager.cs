using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [MovedFrom("FrameWork.DailyLogin")]
    public sealed class DailyLoginManager : MonoBehaviour, IRewardSource
    {
        [SerializeField] private DailyLoginConfig config;
        private static readonly Dictionary<string, DailyLoginManager> Owners = new Dictionary<string, DailyLoginManager>(StringComparer.Ordinal);
        private DailyLoginService _service;
        private string _saveKey;
        private RewardJournal journal;
        public bool CanRecover => !_claiming;
        public string SaveKey => _saveKey ?? config?.SaveKey;
        public bool HasPending { get { Initialize(); return journal.HasPending; } }
        public PendingReward Pending { get { Initialize(); return journal.Read(); } }
        public bool Acknowledge(int id)
        {
            Initialize();
            if (_claiming || !journal.Acknowledge(id)) return false;
            RewardJournal.Notify(Changed);
            return true;
        }
        private bool _claiming;
        private float _nextDayCheck;
        

        public DailyLoginService Service { get { Initialize(); return _service; } }
        public event Action Changed;
        
        /// <summary>
        /// Một adapter của game cấp toàn bộ thưởng: index ngày (bắt đầu từ 0) và danh sách Key/Amount.
        /// Callback đồng bộ. Nếu chưa cấp thưởng thành công, phải ném exception để giữ giao dịch chờ. Trạng thái nhận đã ghi xuống PlayerPrefs trước khi gọi.
        /// </summary>
        public event Action<int, IReadOnlyList<TaskReward>> RewardsClaimed;

        public void Initialize()
        {
            if (_service != null) return;
            if (config == null || string.IsNullOrWhiteSpace(config.SaveKey))
            {
                throw new InvalidOperationException("Cần gán DailyLoginConfig với SaveKey riêng hợp lệ.");
            }
            if (Owners.TryGetValue(config.SaveKey, out var owner) && owner != null && owner != this)
            {
                throw new InvalidOperationException("Đã có DailyLoginManager dùng SaveKey này.");
            }
            DailyLoginState saved = null;
            string json = PlayerPrefs.GetString(config.SaveKey, "");
            if (PlayerPrefs.HasKey(config.SaveKey) && string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("Empty or invalid save: " + config.SaveKey);
            if (!string.IsNullOrEmpty(json))
            {
                // Không tự xóa save lỗi vì có thể khiến phần thưởng đã nhận được nhận lại.
                saved = JsonUtility.FromJson<DailyLoginState>(json);
                if (saved == null) throw new InvalidOperationException("Dữ liệu Daily Login không hợp lệ.");
            }
            var service = new DailyLoginService(config.Days, saved);
            _saveKey = config.SaveKey;
            journal = new RewardJournal(_saveKey);
            _service = service;
            Owners[_saveKey] = this;
            _service.Changed += HandleChanged;
            Save();
        }
        
        public bool Claim(int expectedDayIndex)
        {
            var deliver = RewardsClaimed;
            Initialize();
            if (_claiming || journal.HasPending || !RewardJournal.HasSingleReceiver(deliver)) return false;
            _claiming = true;
            _service.DeferChanges();
            try
            {
                if (!_service.Claim(expectedDayIndex, out var rewards)) return false;
                Save();
                int id = journal.Begin(PendingReward.Encode("login", expectedDayIndex, rewards));
                deliver(expectedDayIndex, rewards);
                journal.Acknowledge(id);
                return true;
            }
            finally
            {
                try { _service.PublishChanges(); }
                finally { _claiming = false; }
            }
        }

        public void Save()
        {
            if (_service != null) PlayerPrefs.SetString(_saveKey, JsonUtility.ToJson(_service.CaptureState()));
        }

        private void Awake() => Initialize();
        private void Update()
        {
            if (_service == null || Time.unscaledTime < _nextDayCheck) return;
            _nextDayCheck = Time.unscaledTime + 1f;
            _service.RefreshDay();
        }

        private void HandleChanged()
        {
            Save();
            RewardJournal.Notify(Changed);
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
            if (_service == null) return;
            _service.Changed -= HandleChanged;
            Save();
            PlayerPrefs.Save();
            if (Owners.TryGetValue(_saveKey, out var owner) && owner == this) Owners.Remove(_saveKey);
        }
    }
}

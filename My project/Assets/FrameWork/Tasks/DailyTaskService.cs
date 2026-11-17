using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FrameWork.Tasks
{
    /// <summary>Logic nhiệm vụ ngày, chạy trên luồng chính. Tiến độ cộng dồn theo ProgressKey trong cả ngày.</summary>
    public sealed class DailyTaskService
    {
        // Danh sách chứa tất cả nhiệm vụ trong DailyTaskConfig;
        private readonly List<TaskDefinition> _tasks = new List<TaskDefinition>();
        
        // StringComparer.Ordinal giúp so sánh chuỗi chính xác tuyệt đối và tối ưu hiệu năng
        private readonly Dictionary<string, TaskDefinition> _byId = new Dictionary<string, TaskDefinition>(StringComparer.Ordinal);
        
        //Tiến độ nhiệm vụ theo ProgressKey
        private readonly Dictionary<string, int> _progress = new Dictionary<string, int>(StringComparer.Ordinal);
        
        // Lưu tiến độ quảng cáo riêng theo Id nhiệm vụ. 
        private readonly Dictionary<string, TaskAdProgress> _adProgress = new Dictionary<string, TaskAdProgress>(StringComparer.Ordinal);
        
        // Các nhiệm vụ đã nhận thưởng
        private readonly HashSet<string> _claimed = new HashSet<string>(StringComparer.Ordinal);
        
        // Các nhiệm vụ đã hoàn thành
        private readonly HashSet<string> _completed = new HashSet<string>(StringComparer.Ordinal);
        
        // Danh sách Id của các nhiệmh vụ được hiện thị trên UI
        private readonly List<string> _slots = new List<string>();
        
        // Delegate  để lấy  thời gian hiện tại lấy theo giờ máy DateTime.Now
        private readonly Func<DateTime> _today;
        private readonly int _slotCount;
        private readonly TaskBoardMode _mode;
        private string _day;
        
        //Đếm tổng số sao hiên tại mà tích luỹ được 
        private int _stars;

        // Sự kiện thông báo khi trạng thái nhiệm vụ thay đổi
        public event Action Changed;

        // gọi RefreshDay() để kiểm tra ngày mới và reset lại các nhiệm vụ, tiến độ, sao, lịch sử nhận thưởng
        public int SlotCount { get { RefreshDay(); return _slots.Count; } }
        
        // gọi RefreshDay() để kiểm tra ngày mới và reset lại các nhiệm vụ, tiến độ, sao, lịch sử nhận thưởng
        public int Stars { get { RefreshDay(); return _stars; } }

        /// <summary>Chụp ngày này trước khi mở ads; truyền lại khi callback để loại lượt từ ngày cũ.</summary>
        public string DayKey { get { RefreshDay(); return _day; } }

        // IEnumerable có thể thay thế cho List, Array, HashSet, Dictionary, Queue, Stack, LinkedList, v.v.
        // IEnumerable cho phép duyệt qua các phần tử trong danh sách mà không cần biết kiểu dữ liệu cụ thể của danh sách đó.
        public DailyTaskService(IEnumerable<TaskDefinition> tasks, int slotCount = 4, DailyTaskState saved = null, Func<DateTime> today = null,
            TaskBoardMode mode = TaskBoardMode.Rotating)
        {
            if (!Enum.IsDefined(typeof(TaskBoardMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            _mode = mode;
            if (tasks == null)
            {
                throw new ArgumentNullException(nameof(tasks), "Danh sách nhiệm vụ không được null.");
            }

            if (slotCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount), slotCount, "Số lượng ô nhiệm vụ phải lớn hơn 0.");
            }
            
            _slotCount = slotCount;
            _today = today ?? (() => DateTime.Now);
            
            foreach (var source in tasks)
            {
                if (source == null || 
                    string.IsNullOrWhiteSpace(source.Id) ||
                    string.IsNullOrWhiteSpace(source.ProgressKey) || 
                    source.Target <= 0 ||
                    source.RewardStars < 0)
                {
                    throw new ArgumentException("TaskDefinition không hợp lệ: Id, ProgressKey, Target và RewardStars phải hợp lệ. Id và ProgressKey không được null hoặc rỗng; Target phải lớn hơn 0; RewardStars phải >= 0.", nameof(tasks));
                }
                
                
                var task = source.Copy();
                if (task.AllowAds && (task.ProgressPerAd <= 0 || task.MaxAdsPerTask <= 0))
                {
                    throw new ArgumentException("TaskDefinition không hợp lệ: ProgressPerAd và MaxAdsPerTask phải hợp lệ. Nếu AllowAds = true thì ProgressPerAd và MaxAdsPerTask phải lớn hơn 0.", nameof(tasks));
                }
                foreach (var reward in task.Rewards)
                {
                    if (reward == null ||
                        string.IsNullOrWhiteSpace(reward.Key) ||
                        reward.Amount <= 0)
                    {
                        throw new ArgumentException("TaskReward không hợp lệ: Key và Amount phải hợp lệ. Key không được null hoặc rỗng; Amount phải lớn hơn 0.", nameof(tasks));
                    }
                }
                if (_byId.ContainsKey(task.Id)) throw new ArgumentException("Duplicate task ID: " + task.Id, nameof(tasks));
                _tasks.Add(task);
                _byId.Add(task.Id, task);
            }

            _day = CurrentDay();
            if (saved != null)
            {
                if (saved.Version != 1)
                {
                    throw new ArgumentException("Unsupported daily task save version.", nameof(saved));
                }
                if (saved.Day == _day) Restore(saved);
            }
            FillSlots();
        }

        private string CurrentDay() => _today().ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        
        public bool RefreshDay()
        {
            string day = CurrentDay();
            if (_day == day) return false;
            _day = day;
            _stars = 0;
            _progress.Clear();
            _adProgress.Clear();
            _claimed.Clear();
            _completed.Clear();
            _slots.Clear();
            FillSlots();
            Changed?.Invoke();
            return true;
        }

        public TaskDefinition GetTask(int slot)
        {
            RefreshDay();
            var task = TaskAt(slot);
            return task?.Copy();
        }

        /// <summary>Lấy tiến độ theo mã nhiệm vụ, giới hạn tối đa bằng Target của nhiệm vụ đó.</summary>
        public int GetProgress(string taskId)
        {
            RefreshDay();
            return _byId.TryGetValue(taskId ?? "", out var task) ? ProgressOf(task) : 0;
        }

        public bool IsClaimed(string taskId)
        {
            RefreshDay();
            return taskId != null && _claimed.Contains(taskId);
        }
        public bool CanClaim(int slot, string expectedId)
        {
            RefreshDay();
            var task = TaskAt(slot);
            return task != null && task.Id == expectedId && !_claimed.Contains(task.Id) && ProgressOf(task) >= task.Target;
        }

        /// <summary>Gameplay gọi khi có hành động. Cộng cả cho nhiệm vụ cùng khóa chưa xuất hiện trên UI.</summary>
        public bool AddProgress(string key, int amount = 1)
        {
            RefreshDay();
            if (string.IsNullOrWhiteSpace(key) || amount <= 0 || !_tasks.Exists(t => t.ProgressKey == key)) return false;
            _progress.TryGetValue(key, out int previous);
            int next = (int)Math.Min(int.MaxValue, (long)previous + amount);
            if (next == previous) return false;
            _progress[key] = next;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Lấy số lượt quảng cáo đã dùng cho nhiệm vụ trong ngày.</summary>
        public int GetAdsWatched(string taskId)
        {
            RefreshDay();
            return taskId != null && _adProgress.TryGetValue(taskId, out var entry) ? entry.AdsWatched : 0;
        }

        /// <summary>UI dùng để bật nút ads; đủ tiến độ, hết lượt hoặc đã nhận thưởng thì không cho xem thêm.</summary>
        public bool CanWatchAd(int slot, string expectedId)
        {
            RefreshDay();
            var task = TaskAt(slot);
            return task != null && task.Id == expectedId && task.AllowAds && !_claimed.Contains(task.Id) &&
                ProgressOf(task) < task.Target && GetAdsWatched(task.Id) < task.MaxAdsPerTask;
        }

        /// <summary>
        /// Không tự nhận thưởng. Điểm ads chỉ thuộc nhiệm vụ này, không truyền sang nhiệm vụ cùng khóa.
        /// </summary>
        public bool AddAdProgress(int slot, string expectedId, string expectedDay)
        {
            RefreshDay();
            if (_day != expectedDay || !CanWatchAd(slot, expectedId)) return false;
            var task = TaskAt(slot);
            if (!_adProgress.TryGetValue(task.Id, out var entry))
            {
                entry = new TaskAdProgress { TaskId = task.Id };
                _adProgress.Add(task.Id, entry);
            }
            entry.AdsWatched++;
            entry.Progress = (int)Math.Min(int.MaxValue, (long)entry.Progress + task.ProgressPerAd);
            Changed?.Invoke();
            return true;
        }
        

        /// <summary>
        /// Hoàn thành trực tiếp nhiệm vụ theo luật đặc biệt của game; bỏ qua điều kiện tiến độ và giới hạn ads.
        /// Với quảng cáo bù tiến độ, dùng AddAdProgress thay vì hàm này.
        /// expectedId chặn callback khi ô đã đổi nhiệm vụ; game phải tự hủy callback từ ngày cũ.
        /// Chưa nhận sao và không tăng tiến độ của các nhiệm vụ cùng khóa.
        /// </summary>
        public bool CompleteTask(int slot, string expectedId)
        {
            RefreshDay();
            var task = TaskAt(slot);
            if (task == null || task.Id != expectedId || _claimed.Contains(task.Id) || ProgressOf(task) >= task.Target) return false;
            _completed.Add(task.Id);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Nhận sao và đánh dấu đã nhận. Rotating thay nhiệm vụ; FixedMilestones giữ nguyên mốc đã nhận.
        /// Trả bản sao danh sách thưởng để game cấp.
        /// Chỉ cấp thưởng khi hàm trả true; danh sách rỗng khi thất bại. Không thể nhận lại cùng nhiệm vụ trong ngày.
        /// </summary>
        public bool Claim(int slot, string expectedId, out IReadOnlyList<TaskReward> rewards)
        {
            rewards = Array.Empty<TaskReward>();
            if (!CanClaim(slot, expectedId)) return false;
            var task = TaskAt(slot);
            rewards = task.Copy().Rewards.AsReadOnly();
            _claimed.Add(task.Id);
            _stars = (int)Math.Min(int.MaxValue, (long)_stars + task.RewardStars);
            if (_mode == TaskBoardMode.Rotating)
            {
                var next = Next(task.ProgressKey);
                if (next != null) _slots[slot] = next.Id;
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>Trừ sao nếu đủ số dư. Bên gọi chịu trách nhiệm cấp phần thưởng của game.</summary>
        public bool TrySpendStars(int cost)
        {
            RefreshDay();
            if (cost <= 0 || _stars < cost) return false;
            _stars -= cost;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Tạo bản sao trạng thái để lưu; thay đổi bản sao không ảnh hưởng service đang chạy.</summary>
        public DailyTaskState CaptureState()
        {
            RefreshDay();
            var state = new DailyTaskState { Day = _day, Stars = _stars };
            state.Slots.AddRange(_slots);
            state.Claimed.AddRange(_claimed);
            state.Completed.AddRange(_completed);
            foreach (var entry in _progress) state.Progress.Add(new TaskProgress { Key = entry.Key, Amount = entry.Value });
            foreach (var entry in _adProgress.Values)
                state.AdProgress.Add(new TaskAdProgress { TaskId = entry.TaskId, AdsWatched = entry.AdsWatched, Progress = entry.Progress });
            return state;
        }

        private TaskDefinition TaskAt(int slot) => slot >= 0 && slot < _slots.Count ? _byId[_slots[slot]] : null;
        private int ProgressOf(TaskDefinition task)
        {
            if (_completed.Contains(task.Id)) return task.Target;
            _progress.TryGetValue(task.ProgressKey, out int gameplay);
            int ads = _adProgress.TryGetValue(task.Id, out var entry) ? entry.Progress : 0;
            return (int)Math.Min(task.Target, (long)gameplay + ads);
        }

        // Mỗi khóa tiến độ chỉ có một nhiệm vụ chưa nhận thưởng trên các ô.
        // Ưu tiên khóa được yêu cầu; nếu không có thì theo thứ tự cấu hình, chọn Target thấp nhất trong khóa đó.
        private TaskDefinition Next(string preferredKey = null)
        {
            var activeKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in _slots)
            {
                if (!_claimed.Contains(id)) activeKeys.Add(_byId[id].ProgressKey);
            }
            TaskDefinition best = null;
            foreach (var task in _tasks)
            {
                if (_claimed.Contains(task.Id) || _slots.Contains(task.Id) || activeKeys.Contains(task.ProgressKey)) continue;
                if (best == null || 
                    (task.ProgressKey == preferredKey && best.ProgressKey != preferredKey) ||
                    (task.ProgressKey == best.ProgressKey && task.Target < best.Target))
                {
                    best = task;
                }
            }
            return best;
        }

        private void FillSlots()
        {
            if (_mode == TaskBoardMode.FixedMilestones)
            {
                // Mỗi mốc có Id riêng; cùng chia sẻ tiến độ gameplay nhưng nhận thưởng độc lập.
                // Dựng từ cấu hình để save cũ không làm mất mốc hoặc đổi thứ tự hiển thị.
                _slots.Clear();
                foreach (var task in _tasks) _slots.Add(task.Id);
                return;
            }
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_claimed.Contains(_slots[i])) continue;
                var next = Next(_byId[_slots[i]].ProgressKey);
                if (next != null) _slots[i] = next.Id;
            }
            while (_slots.Count < _slotCount)
            {
                var next = Next();
                if (next == null) break;
                _slots.Add(next.Id);
            }
        }
        
        private void Restore(DailyTaskState state)
        {
            _stars = Math.Max(0, state.Stars);
            if (state.AdProgress != null)
                foreach (var entry in state.AdProgress)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.TaskId) || !_byId.ContainsKey(entry.TaskId)) continue;
                    if (_adProgress.ContainsKey(entry.TaskId)) continue;
                    _adProgress.Add(entry.TaskId, new TaskAdProgress
                    {
                        TaskId = entry.TaskId,
                        AdsWatched = Math.Max(0, entry.AdsWatched),
                        Progress = Math.Max(0, entry.Progress)
                    });
                }
            if (state.Claimed != null)
            {
                foreach (string id in state.Claimed)
                {
                    if (id != null) _claimed.Add(id);
                }
            }
            if (state.Completed != null)
            {
                foreach (string id in state.Completed)
                {
                    if (id != null) _completed.Add(id);
                }
            }
            if (state.Progress != null)
            {
                foreach (var entry in state.Progress)
                {
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.Key))
                    {
                        _progress.TryGetValue(entry.Key, out int previous);
                        _progress[entry.Key] = Math.Max(previous, Math.Max(0, entry.Amount));
                    }
                }
            }
            // Bảng cố định dựng lại danh sách từ cấu hình, vẫn giữ tiến độ và lịch sử nhận ở trên.
            if (_mode == TaskBoardMode.FixedMilestones) return;
            var activeKeys = new HashSet<string>(StringComparer.Ordinal);
            if (state.Slots == null) return;
            foreach (string id in state.Slots)
            {
                if (_slots.Count >= _slotCount) break;
                if (id == null || !_byId.TryGetValue(id, out var task) || _slots.Contains(id)) continue;
                if (!_claimed.Contains(id) && !activeKeys.Add(task.ProgressKey)) continue;
                _slots.Add(id);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace FrameWork
{
    public sealed class DailyLoginService
    {
        private readonly List<DailyLoginDay> _days = new List<DailyLoginDay>();
        private readonly Func<DateTime> _today;
        
        private int _nextDayIndex;
        private DateTime? _lastClaimDate;
        private DateTime _observedDate;

        public event Action Changed;

        private RewardChanges changes;
        internal void DeferChanges() => changes.Deferred = true;
        internal void PublishChanges() => changes.Publish(Changed);
        public int DayCount => _days.Count;
        public int NextDayIndex => _nextDayIndex;
        public bool CanClaim => !_lastClaimDate.HasValue || _today().Date > _lastClaimDate.Value;
        

        public DailyLoginService(IEnumerable<DailyLoginDay> days, DailyLoginState saved = null, Func<DateTime> today = null)
        {
            if (days == null)
            {
                throw new ArgumentNullException(nameof(days), "Danh sách ngày login không được null.");
            }
            _today = today ?? (() => GameTime.Today);
            _observedDate = _today().Date;
            
            foreach (var source in days)
            {
                if (source == null || source.Rewards == null || source.Rewards.Count == 0)
                {
                    throw new ArgumentException("Mỗi ngày cần ít nhất một phần thưởng.", nameof(days));
                }
                foreach (var reward in source.Rewards)
                {
                    if (reward == null || string.IsNullOrWhiteSpace(reward.Key) || reward.Amount <= 0)
                    {
                        throw new ArgumentException("Phần thưởng cần Key hợp lệ và Amount lớn hơn 0.", nameof(days));
                    }
                }
                var day = source.Copy();
                _days.Add(day);
                
            }
            if (_days.Count == 0)
            {
                throw new ArgumentException("Danh sách ngày login phải có ít nhất một ngày.", nameof(days));
            }
            if (saved == null) return;
            if (saved.Version != 1 || saved.NextDayIndex < 0 || saved.NextDayIndex >= _days.Count)
            {
                throw new ArgumentException("Phiên bản hoặc mốc trong dữ liệu login không hợp lệ.", nameof(saved));
            }
            _nextDayIndex = saved.NextDayIndex;
            if (!string.IsNullOrEmpty(saved.LastClaimDay))
            {
                if (!DateTime.TryParseExact(saved.LastClaimDay, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var lastDate))
                {
                    throw new ArgumentException("Ngày nhận thưởng đã lưu không hợp lệ.", nameof(saved));
                }
                _lastClaimDate = lastDate.Date;
            }
            else if (_nextDayIndex != 0)
            {
                throw new ArgumentException("Dữ liệu thiếu ngày nhận thưởng gần nhất.", nameof(saved));
            }
        }
        
        public DailyLoginDay GetDay(int index) => index >= 0 && index < _days.Count ? _days[index].Copy() : null;

        public DailyLoginDayStatus GetStatus(int index)
        {
            if (index < 0 || index >= _days.Count) throw new ArgumentOutOfRangeException(nameof(index));
            // Sau khi nhận ngày cuối, giữ cả lịch ở trạng thái đã nhận cho tới ngày tiếp theo.
            if (_nextDayIndex == 0 && _lastClaimDate.HasValue && !CanClaim) return DailyLoginDayStatus.Claimed;
            if (index < _nextDayIndex) return DailyLoginDayStatus.Claimed;
            return index == _nextDayIndex && CanClaim ? DailyLoginDayStatus.Claimable : DailyLoginDayStatus.Locked;
        }
        
        public bool RefreshDay()
        {
            var date = _today().Date;
            if (_observedDate == date) return false;
            _observedDate = date;
            changes.Notify(Changed);
            return true;
        }
        
        public bool Claim(int expectedIndex, out IReadOnlyList<TaskReward> rewards)
        {
            rewards = Array.Empty<TaskReward>();
            var date = _today().Date;
            if (expectedIndex != _nextDayIndex || (_lastClaimDate.HasValue && date <= _lastClaimDate.Value)) return false;
            rewards = _days[_nextDayIndex].Copy().Rewards.AsReadOnly();
            _lastClaimDate = date;
            _observedDate = date;
            _nextDayIndex = (_nextDayIndex + 1) % _days.Count;
            changes.Notify(Changed);
            return true;
        }

        public DailyLoginState CaptureState() => new DailyLoginState
        {
            NextDayIndex = _nextDayIndex,
            LastClaimDay = _lastClaimDate?.ToString("yyyyMMdd", CultureInfo.InvariantCulture)
        };
    }
}

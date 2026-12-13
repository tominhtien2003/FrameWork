using System;
using System.Diagnostics;

namespace FrameWork
{
    /// <summary>Đồng hồ lịch độc lập với Time.timeScale. Mặc định dùng giờ địa phương.</summary>
    public sealed class GameClock
    {
        private readonly Func<DateTime> utcNow;
        private readonly Func<double> elapsedSeconds;
        private readonly int? offsetMinutes;
        private readonly int resetHour;
        private DateTime serverUtc, lastUtc;
        private double syncAt;
        private TimeSpan simulation;
        public bool ClockRewound { get; private set; }
        public bool IsServerSynced { get; private set; }

        public GameClock(Func<DateTime> utcNow = null, Func<double> elapsedSeconds = null,
            int? offsetMinutes = null, int resetHour = 0)
        {
            if (offsetMinutes < -840 || offsetMinutes > 840) throw new ArgumentOutOfRangeException(nameof(offsetMinutes));
            if ((uint)resetHour > 23) throw new ArgumentOutOfRangeException(nameof(resetHour));
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
            this.elapsedSeconds = elapsedSeconds ?? (() => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency);
            this.offsetMinutes = offsetMinutes;
            this.resetHour = resetHour;
        }

        public DateTime UtcNow
        {
            get
            {
                var now = IsServerSynced
                    ? serverUtc.AddSeconds(elapsedSeconds() - syncAt)
                    : DateTime.SpecifyKind(utcNow(), DateTimeKind.Utc);
                now = now.Add(simulation);
                if (now < lastUtc) ClockRewound = true;
                lastUtc = now;
                return now;
            }
        }

        public DateTime Now => offsetMinutes.HasValue
            ? DateTime.SpecifyKind(UtcNow.AddMinutes(offsetMinutes.Value), DateTimeKind.Unspecified)
            : UtcNow.ToLocalTime();

        public DateTime Today => Now.AddHours(-resetHour).Date;
        public int DayKey
        {
            get
            {
                var date = Today;
                return date.Year * 10000 + date.Month * 100 + date.Day;
            }
        }

        public DateTime WeekStart
        {
            get
            {
                var date = Today;
                return date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
            }
        }

        public DateTime MonthStart
        {
            get
            {
                var date = Today;
                return date.AddDays(1 - date.Day);
            }
        }

        /// <summary>Truyền giờ UTC từ phản hồi máy chủ. Sau đó thời gian tăng theo đồng hồ đơn điệu.</summary>
        public void SyncServer(DateTime utc)
        {
            if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("Cần giờ UTC.", nameof(utc));
            syncAt = elapsedSeconds();
            serverUtc = utc;
            simulation = TimeSpan.Zero;
            IsServerSynced = true;
        }

        /// <summary>Dịch giờ mô phỏng. Chỉ dùng trên đồng hồ thử nghiệm.</summary>
        public void Advance(TimeSpan delta)
        {
            var before = UtcNow;
            before.Add(delta);
            simulation += delta;
            if (delta < TimeSpan.Zero) ClockRewound = true;
        }

        public TimeSpan OfflineSince(DateTime utc, TimeSpan limit)
        {
            if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("Cần mốc UTC.", nameof(utc));
            if (limit < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(limit));
            var elapsed = UtcNow - utc;
            if (elapsed < TimeSpan.Zero)
            {
                ClockRewound = true;
                return TimeSpan.Zero;
            }
            return elapsed > limit ? limit : elapsed;
        }
    }
}

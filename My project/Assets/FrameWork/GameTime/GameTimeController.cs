using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    [DefaultExecutionOrder(-5000), DisallowMultipleComponent]
    [AddComponentMenu("FrameWork/Game Time")]
    public sealed class GameTimeController : MonoBehaviour
    {
        [Tooltip("Bật để dùng múi giờ thiết bị. Tắt để tất cả người chơi dùng cùng độ lệch UTC bên dưới.")]
        [SerializeField] private bool useDeviceZone = true;
        [Tooltip("Số phút lệch so với UTC. Việt Nam là 420, UTC là 0. Chỉ dùng khi tắt múi giờ thiết bị.")]
        [SerializeField, Range(-840, 840)] private int offsetMinutes = 420;
        [Tooltip("Giờ bắt đầu ngày mới từ 0 đến 23. Ví dụ 4 nghĩa là trước 04:00 vẫn thuộc ngày hôm qua.")]
        [SerializeField, Range(0, 23)] private int resetHour;
        [Tooltip("Tốc độ gameplay. 1 là bình thường, 0,5 là chậm một nửa. Không làm thay đổi giờ nhận thưởng.")]
        [SerializeField, Range(0.01f, 10f)] private float initialSpeed = 1f;
        [Tooltip("Khóa PlayerPrefs riêng cho mốc rời game của profile. Để trống nếu không cần lưu thời gian ngoại tuyến.")]
        [SerializeField] private string offlineKey = "";
        [Tooltip("Số giờ ngoại tuyến tối đa trả về trong OfflineSeconds. Dùng 0 để bỏ qua thời gian ngoại tuyến.")]
        [SerializeField, Min(0)] private int maxOfflineHours = 24;
        [Tooltip("Gọi một lần khi ngày game tiến lên, kể cả lúc trở lại sau khi chạy nền nhiều ngày.")]
        [SerializeField] private UnityEvent onNewDay = new UnityEvent();
        [Tooltip("Gọi khi bước sang tuần mới. Tuần bắt đầu vào thứ Hai theo giờ đặt lại.")]
        [SerializeField] private UnityEvent onNewWeek = new UnityEvent();
        [Tooltip("Gọi khi qua ngày đầu tháng theo múi giờ và giờ đặt lại đã chọn.")]
        [SerializeField] private UnityEvent onNewMonth = new UnityEvent();

        private static GameTimeController owner;
        private GameClock previous;
        private float previousSpeed, nextCheck;
        private bool previousPause;
        private DateTime observed;
        public double OfflineSeconds { get; private set; }

        private void Awake()
        {
            if (owner != null && owner != this)
            {
                Debug.LogWarning("Chỉ dùng một GameTimeController cho mỗi phiên.", this);
                enabled = false;
                return;
            }
            owner = this;
            previous = GameTime.Clock;
            previousSpeed = GameTime.Speed;
            previousPause = GameTime.IsPaused;
            GameTime.Clock = new GameClock(offsetMinutes: useDeviceZone ? (int?)null : offsetMinutes, resetHour: resetHour);
            GameTime.Speed = initialSpeed;
            observed = GameTime.Today;
            ReadOffline();
        }

        public void Pause() => GameTime.Pause();
        public void Resume() => GameTime.Resume();
        public void SetSpeed(float value) => GameTime.Speed = value;

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1;
            var day = GameTime.Today;
            if (day <= observed) return;
            var old = observed;
            observed = day;
            Notify(onNewDay);
            if (day.AddDays(-(((int)day.DayOfWeek + 6) % 7)) > old) Notify(onNewWeek);
            if (day.Month != old.Month || day.Year != old.Year) Notify(onNewMonth);
        }

        private void Notify(UnityEngine.Events.UnityEvent signal)
        {
            try { signal.Invoke(); }
            catch (System.Exception error) { Debug.LogException(error, this); }
        }

        private void ReadOffline()
        {
            OfflineSeconds = 0;
            if (string.IsNullOrWhiteSpace(offlineKey)) return;
            if (long.TryParse(PlayerPrefs.GetString(offlineKey), NumberStyles.None, CultureInfo.InvariantCulture,
                out var ticks) && ticks > 0 && ticks <= DateTime.MaxValue.Ticks)
                OfflineSeconds = GameTime.Clock.OfflineSince(new DateTime(ticks, DateTimeKind.Utc),
                    TimeSpan.FromHours(Mathf.Clamp(maxOfflineHours, 0, 876000))).TotalSeconds;
            PlayerPrefs.DeleteKey(offlineKey);
            PlayerPrefs.Save();
        }

        private void StoreTime()
        {
            if (owner != this || string.IsNullOrWhiteSpace(offlineKey)) return;
            PlayerPrefs.SetString(offlineKey, GameTime.Clock.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        private bool background;
        private void OnApplicationPause(bool paused)
        {
            if (owner != this || background == paused) return;
            background = paused;
            if (paused) StoreTime();
            else ReadOffline();
        }

        private void OnApplicationQuit() => StoreTime();

        private void OnDestroy()
        {
            if (owner != this) return;
            owner = null;
            GameTime.Clock = previous;
            GameTime.Speed = previousSpeed;
            if (previousPause) GameTime.Pause();
            else GameTime.Resume();
        }
    }
}

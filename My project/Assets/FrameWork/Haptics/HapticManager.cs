using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Quản lý phản hồi rung toàn game. Gọi trên luồng chính, không cần thêm vào scene.</summary>
    public static class HapticManager
    {
        private static float lastPlayTime = float.NegativeInfinity;

        /// <summary>Khoảng cách tối thiểu giữa hai lần rung, tính theo giây thực.</summary>
        public static float MinimumInterval { get; set; } = 0.05f;

        /// <summary>Dùng chung cài đặt rung hiện có và lưu qua PrefData.</summary>
        public static bool Enabled
        {
            get => FrameWork.DataController.Instance != null ? FrameWork.DataController.Setting_Vibrate : PrefData.SettingVibrate;
            set
            {
                FrameWork.DataController.Setting_Vibrate = value;
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            lastPlayTime = float.NegativeInfinity;
            MinimumInterval = 0.05f;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Cache delegates only. Android can replace its Activity on resume.
        private static readonly AndroidJavaRunnable[] Dispatchers =
            { () => Vibrate(4), () => Vibrate(3), () => Vibrate(0) };

        private static void Vibrate(int feedback)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return;
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                using var view = window.Call<AndroidJavaObject>("getDecorView");
                view.Call<bool>("performHapticFeedback", feedback);
            }
            catch (Exception error) { Debug.LogWarning(error.Message); }
        }
#endif

        public static bool Light() => Play(0);
        public static bool Medium() => Play(1);
        public static bool Heavy() => Play(2);

        // Giá trị trả về cho biết yêu cầu đã được gửi; thiết bị có thể tắt hoặc không hỗ trợ rung.
        private static bool Play(int strength)
        {
            if (!Enabled || !Application.isFocused ||
                Time.unscaledTime - lastPlayTime < Mathf.Max(0f, MinimumInterval)) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) return false;
                    // Dùng phản hồi của View để tôn trọng cài đặt hệ thống, không cần quyền VIBRATE.
                    activity.Call("runOnUiThread", Dispatchers[strength]);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Không thể gửi yêu cầu rung: " + exception.Message);
                return false;
            }
#elif UNITY_IOS && !UNITY_EDITOR
            FrameworkPlayHaptic(strength);
#else
            return false;
#endif
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            lastPlayTime = Time.unscaledTime;
            return true;
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void FrameworkPlayHaptic(int strength);
#endif
    }
}

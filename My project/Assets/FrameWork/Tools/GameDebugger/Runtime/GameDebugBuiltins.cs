using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork
{
    /// <summary>Tiện ích kiểm tra trong phiên chạy; tải lại scene cần xác nhận và không tự lưu tiến trình.</summary>
    [AddComponentMenu("")]
    public sealed class GameDebugBuiltins : GameDebugProvider
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool ownsTimeScale;
        private float previousTimeScale;
        private float assignedTimeScale;
        private bool ownsAudioPause;
        private bool previousAudioPause;
        private bool assignedAudioPause;
#endif
        protected override void RegisterDebugCommands()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameDebug.CommandFloat(this, "time.scale", "Thời gian", "Set Time Scale", SetTimeScale,
                1f, 0f, 4f, description: "Giá trị 0 dừng gameplay dùng thời gian co giãn. Bảng debug vẫn cập nhật theo thời gian thực.");
            GameDebug.Command(this, "time.pause", "Thời gian", "Pause", () => SetTimeScale(0f));
            GameDebug.Command(this, "time.normal", "Thời gian", "Normal Speed ×1", () => SetTimeScale(1f));
            GameDebug.Command(this, "time.slow", "Thời gian", "Slow Motion ×0.25", () => SetTimeScale(0.25f));
            GameDebug.Command(this, "time.fast", "Thời gian", "Fast Forward ×2", () => SetTimeScale(2f));
            GameDebug.Command(this, "audio.pause", "Âm thanh", "Pause Audio", () => SetAudioPaused(true));
            GameDebug.Command(this, "audio.resume", "Âm thanh", "Resume Audio", () => SetAudioPaused(false));
            GameDebug.Command(this, "scene.reload", "Phiên chạy", "Reload Active Scene",
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex),
                () => SceneManager.GetActiveScene().buildIndex >= 0 && SceneManager.sceneCount == 1,
                requiresConfirmation: true, description: "Khởi động lại scene, mất tiến trình chưa lưu. Chỉ dùng khi đang mở một scene thuộc Build Settings.");
            GameDebug.Command(this, "time.restore", "Thời gian", "Restore Previous Speed", RestoreTimeScale,
                () => ownsTimeScale, description: "Khôi phục tốc độ trước lần thay đổi đầu tiên từ bảng debug.");
            GameDebug.Watch(this, "time.scale", "Thời gian", "Tốc độ thời gian", () => Time.timeScale.ToString("0.###", CultureInfo.InvariantCulture));
            GameDebug.Watch(this, "time.elapsed", "Thời gian", "Số giây trong scene", () => Time.timeSinceLevelLoad.ToString("0.0", CultureInfo.InvariantCulture));
            GameDebug.Watch(this, "scene.active", "Phiên chạy", "Scene hiện tại", () => SceneManager.GetActiveScene().name);
            GameDebug.Watch(this, "scene.count", "Phiên chạy", "Số scene đã tải", () => SceneManager.sceneCount.ToString());
            GameDebug.Watch(this, "quality", "Phiên chạy", "Chất lượng", () => QualitySettings.names[QualitySettings.GetQualityLevel()]);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void SetAudioPaused(bool paused)
        {
            if (!ownsAudioPause) previousAudioPause = AudioListener.pause;
            assignedAudioPause = paused;
            ownsAudioPause = true;
            AudioListener.pause = paused;
        }

        private void SetTimeScale(float value)
        {
            if (!ownsTimeScale) previousTimeScale = Time.timeScale;
            assignedTimeScale = value; ownsTimeScale = true;
            Time.timeScale = value;
        }
        private void RestoreTimeScale()
        {
            if (!ownsTimeScale) return;
            // Giữ tốc độ mới nếu gameplay đã tự thay đổi sau lần chỉnh từ bảng debug.
            if (Mathf.Approximately(Time.timeScale, assignedTimeScale)) Time.timeScale = previousTimeScale;
            ownsTimeScale = false;
        }
        protected override void OnDisable()
        {
            RestoreTimeScale();
            if (ownsAudioPause && AudioListener.pause == assignedAudioPause) AudioListener.pause = previousAudioPause;
            ownsAudioPause = false;
            base.OnDisable();
        }
#endif
    }
}

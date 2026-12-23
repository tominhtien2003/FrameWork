using System;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    /// <summary>
    /// Widget popup cài đặt âm thanh/rung tái sử dụng.
    /// Nhận callback từ game để không tạo phụ thuộc cứng vào singleton.
    /// </summary>
    [AddComponentMenu("FrameWork/UI/Widgets/Settings Popup Widget")]
    public sealed class SettingsPopupWidget : MonoBehaviour
    {
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private Toggle hapticsToggle;
        [SerializeField] private Button closeButton;

        public event Action<bool> MusicChanged;
        public event Action<bool> SfxChanged;
        public event Action<bool> HapticsChanged;
        public event Action CloseRequested;

        public bool MusicEnabled => musicToggle != null && musicToggle.isOn;
        public bool SfxEnabled => sfxToggle != null && sfxToggle.isOn;
        public bool HapticsEnabled => hapticsToggle != null && hapticsToggle.isOn;

        private void OnEnable()
        {
            if (musicToggle != null) musicToggle.onValueChanged.AddListener(HandleMusicChanged);
            if (sfxToggle != null) sfxToggle.onValueChanged.AddListener(HandleSfxChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.AddListener(HandleHapticsChanged);
            if (closeButton != null) closeButton.onClick.AddListener(HandleClose);
        }

        private void OnDisable()
        {
            if (musicToggle != null) musicToggle.onValueChanged.RemoveListener(HandleMusicChanged);
            if (sfxToggle != null) sfxToggle.onValueChanged.RemoveListener(HandleSfxChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.RemoveListener(HandleHapticsChanged);
            if (closeButton != null) closeButton.onClick.RemoveListener(HandleClose);
        }

        public void SetState(bool music, bool sfx, bool haptics)
        {
            if (musicToggle != null) musicToggle.SetIsOnWithoutNotify(music);
            if (sfxToggle != null) sfxToggle.SetIsOnWithoutNotify(sfx);
            if (hapticsToggle != null) hapticsToggle.SetIsOnWithoutNotify(haptics);
        }

        private void HandleMusicChanged(bool value) => MusicChanged?.Invoke(value);
        private void HandleSfxChanged(bool value) => SfxChanged?.Invoke(value);
        private void HandleHapticsChanged(bool value) => HapticsChanged?.Invoke(value);
        private void HandleClose() => CloseRequested?.Invoke();
    }
}

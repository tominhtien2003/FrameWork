using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    /// <summary>
    /// Widget màn hình loading tái sử dụng. Chỉ cập nhật UI khi tiến độ thay đổi.
    /// </summary>
    [AddComponentMenu("FrameWork/UI/Widgets/Loading Screen Widget")]
    public sealed class LoadingScreenWidget : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text statusText;

        private float _lastProgress = -1f;
        private bool _visible;

        public bool IsVisible => _visible;
        public float Progress => _lastProgress < 0f ? 0f : _lastProgress;

        public void Show(string label = null)
        {
            _visible = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }
            if (label != null && statusText != null)
                statusText.text = label;
        }

        public void Hide()
        {
            _visible = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            gameObject.SetActive(false);
        }

        public void SetProgress(float normalizedProgress, string label = null)
        {
            float clamped = Mathf.Clamp01(float.IsNaN(normalizedProgress) ? 0f : normalizedProgress);
            if (Mathf.Abs(clamped - _lastProgress) > 0.0005f)
            {
                _lastProgress = clamped;
                if (progressSlider != null) progressSlider.SetValueWithoutNotify(clamped);
                if (progressFill != null) progressFill.fillAmount = clamped;
            }
            if (label != null && statusText != null)
                statusText.text = label;
        }
    }
}

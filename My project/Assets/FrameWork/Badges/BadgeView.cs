using UnityEngine.Scripting.APIUpdating;
using System;
#if ZSTRING && !FRAMEWORK_DISABLE_ZSTRING
using Cysharp.Text;
#else
using System.Globalization;
#endif
using TMPro;
using UnityEngine;

namespace FrameWork
{
    [MovedFrom("FrameWork.Badges")]
    public enum BadgeDisplayMode { Dot, Number, DotAndNumber }

    /// <summary>
    /// Gắn lên button, không gắn lên chấm đỏ. Chấm đỏ là object con có sẵn, không tạo mới lúc chạy.
    /// Gọi Bind khi tái sử dụng item. Tắt component hoặc gọi Unbind để hủy đăng ký.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("FrameWork/UI/Badge View")]
    [MovedFrom("FrameWork.Badges")]
    public sealed class BadgeView : MonoBehaviour
    {
        [SerializeField, BadgeKey, Tooltip("Key cần theo dõi. Chọn key cha như Task để tổng hợp các key con.")] private string key;
        [SerializeField, Tooltip("Object con dùng để hiện/ẩn badge. Không được là object chứa BadgeView hoặc cha của nó.")]
        private GameObject visualRoot;
        [SerializeField, Tooltip("Dot: chấm đỏ. Number: chỉ số lượng, ẩn Image nền. DotAndNumber: hiện cả nền và số.")] private BadgeDisplayMode displayMode;
        [SerializeField, Tooltip("Nhãn TextMeshPro trong phần hiển thị badge. Chỉ cần cho chế độ số; nên tắt Raycast Target.")] private TMP_Text countLabel;
        [SerializeField, Min(1), Tooltip("Giới hạn số hiển thị đầy đủ. Ví dụ 99: số lớn hơn hiện 99+. Không giới hạn số đếm trong service.")] private int maxCount = 99;

        private IDisposable subscription;
        private BadgeService explicitService;
        public string Key => key;

        /// <summary>Truyền service riêng, hoặc bỏ qua để dùng Badge.Service mặc định.</summary>
        public void Bind(string key, BadgeService service = null)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("Badge key must not be empty.", nameof(key));
            // Kiểm tra key trước khi thay liên kết hiện tại, kể cả khi UI đang tắt.
            (service ?? Badge.Service).GetState(key);
            Release();
            this.key = key;
            explicitService = service;
            if (isActiveAndEnabled) Connect();
        }

        public void Configure(GameObject visualRoot, TMP_Text countLabel = null,
            BadgeDisplayMode displayMode = BadgeDisplayMode.Dot, int maxCount = 99)
        {
            if (!IsValidVisual(visualRoot))
                throw new ArgumentException("Badge visual must be a child of the BadgeView host.", nameof(visualRoot));
            if (maxCount < 1) throw new ArgumentOutOfRangeException(nameof(maxCount));
            if (!Enum.IsDefined(typeof(BadgeDisplayMode), displayMode))
                throw new ArgumentOutOfRangeException(nameof(displayMode));
            if (countLabel != null && !countLabel.transform.IsChildOf(visualRoot.transform))
                throw new ArgumentException("Count label must be inside the badge visual.", nameof(countLabel));
            HideVisual();
            this.visualRoot = visualRoot;
            this.countLabel = countLabel;
            this.displayMode = displayMode;
            this.maxCount = maxCount;
            if (isActiveAndEnabled && !string.IsNullOrEmpty(key)) Connect();
            else HideVisual();
        }

        /// <summary>Xóa liên kết trước khi trả item về pool mà không tắt object.</summary>
        public void Unbind()
        {
            Release();
            key = string.Empty;
            explicitService = null;
            HideVisual();
        }

        private void OnEnable() => Connect();

        private void OnDisable()
        {
            Release();
            HideVisual();
        }

        private void OnDestroy() => Release();
        private void OnValidate() => maxCount = Mathf.Max(1, maxCount);

        internal void RefreshDefaultBinding()
        {
            if (explicitService == null && isActiveAndEnabled) Connect();
        }

        private void Connect()
        {
            Release();
            if (string.IsNullOrEmpty(key) || (!Application.isPlaying && explicitService == null))
            {
                HideVisual();
                return;
            }
            if (!IsValidVisual(visualRoot))
            {
                Debug.LogError("BadgeView needs a child Visual Root. Use GameObject/UI/FrameWork/Add Badge.", this);
                return;
            }
            if (displayMode != BadgeDisplayMode.Dot && countLabel == null)
            {
                HideVisual();
                Debug.LogError("BadgeView Number modes need a Count Label inside Visual Root.", this);
                return;
            }
            if (countLabel != null && !countLabel.transform.IsChildOf(visualRoot.transform))
            {
                HideVisual();
                Debug.LogError("BadgeView Count Label must be inside Visual Root.", this);
                return;
            }
            try
            {
                BadgeService service = explicitService ?? Badge.Service;
                subscription = service.Subscribe(key, Render, false);
                Render(service.GetState(key));
            }
            catch (Exception exception)
            {
                HideVisual();
                Debug.LogException(exception, this);
            }
        }

        private bool IsValidVisual(GameObject candidate)
        {
            return candidate != null && candidate != gameObject && candidate.transform.IsChildOf(transform);
        }

#if !ZSTRING || FRAMEWORK_DISABLE_ZSTRING
        // Int32 including sign plus an optional trailing +.
        private char[] countBuffer;
#endif

        private void RenderCount(int count)
        {
            bool capped = count > maxCount;
            int value = capped ? maxCount : count;
#if ZSTRING && !FRAMEWORK_DISABLE_ZSTRING
            countLabel.SetTextFormat(capped ? "{0}+" : "{0}", value);
#else
            countBuffer ??= new char[12];
            value.TryFormat(countBuffer, out int length, provider: CultureInfo.InvariantCulture);
            if (capped) countBuffer[length++] = '+';
            countLabel.SetCharArray(countBuffer, 0, length);
#endif
        }

        private void Render(BadgeState state)
        {
            if (!IsValidVisual(visualRoot)) return;
            var background = visualRoot.GetComponent<UnityEngine.UI.Image>();
            if (background != null) background.enabled = displayMode != BadgeDisplayMode.Number;
            if (countLabel != null)
            {
                bool showCount = displayMode != BadgeDisplayMode.Dot;
                countLabel.enabled = showCount;
                if (showCount) RenderCount(state.TotalCount);
            }
            visualRoot.SetActive(state.IsActive);
        }

        private void HideVisual()
        {
            if (IsValidVisual(visualRoot)) visualRoot.SetActive(false);
        }

        private void Release()
        {
            subscription?.Dispose();
            subscription = null;
        }
    }
}

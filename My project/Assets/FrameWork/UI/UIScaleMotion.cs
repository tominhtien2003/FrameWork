using System;
using UnityEngine;
using UnityEngine.Events;
#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif

namespace FrameWork
{
    /// <summary>Hiện/ẩn bằng scale và Fade; dùng độc lập hoặc qua UIScaleTransition cho UIView/UIPopup.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class UIScaleMotion : MonoBehaviour
    {
        [Header("Đối tượng áp dụng")]
        [Tooltip("Đối tượng cần đổi scale. Để trống để dùng chính object này; nên dùng một lớp chứa riêng cho hình ảnh.")]
        [SerializeField] private Transform target;
        [Tooltip("CanvasGroup đổi độ mờ; mặc định dùng CanvasGroup trên cùng object với component.")]
        [SerializeField] private CanvasGroup fadeTarget;
        [Header("Scale và thời gian")]
        [Tooltip("Tỷ lệ nhân với scale gốc khi ẩn. (0,0,0) thu về một điểm; (0.8,0.8,1) thu nhẹ.")]
        [SerializeField] private Vector3 hiddenScaleMultiplier = Vector3.zero;
        [SerializeField, Min(0f)] private float showDuration = 0.3f;
        [SerializeField, Min(0f)] private float hideDuration = 0.2f;
        [Tooltip("Đường cong mở mặc định hơi vượt đích rồi trở lại, tạo cảm giác bật nảy.")]
        [SerializeField] private AnimationCurve showCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 4.7f, 4.7f), new Keyframe(1f, 1f, 0f, 0f));
        [SerializeField] private AnimationCurve hideCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 3f, 3f));
        [Tooltip("Vẫn chạy khi Time.timeScale = 0.")]
        [SerializeField] private bool useUnscaledTime = true;
        [Header("Mờ dần")]
        [SerializeField] private bool fade = true;
        [SerializeField, Range(0f, 1f)] private float shownAlpha = 1f;
        [Header("Chỉ dùng độc lập; UIView quản lý khi có UIScaleTransition")]
        [SerializeField] private bool visibleOnAwake = true;
        [Tooltip("Tự khóa bấm trong lúc hiện/ẩn và khi đã ẩn.")]
        [SerializeField] private bool manageInteraction = true;
        [Tooltip("Tắt GameObject sau khi ẩn xong; Show từ controller bên ngoài có thể bật lại.")]
        [SerializeField] private bool deactivateWhenHidden;
        [Tooltip("Chỉ phát trong chế độ độc lập. Dùng sự kiện của UIView khi có adapter.")]
        [SerializeField] private UnityEvent onShown = new UnityEvent();
        [SerializeField] private UnityEvent onHidden = new UnityEvent();

        private UIAnimationRunner playback;
        private bool initialized, standaloneInitialized;
        private UIView owner;
        private CanvasGroup interactionTarget;
        private Vector3 shownScale, startScale, endScale;
        private float startAlpha, endAlpha;
        private AnimationCurve activeCurve;
        public UIState State { get; private set; } = UIState.Hidden;
        public bool IsTransitioning => State == UIState.Showing || State == UIState.Hiding;
        public float ShowDuration { get => showDuration; set => showDuration = Mathf.Max(0f, value); }
        public float HideDuration { get => hideDuration; set => hideDuration = Mathf.Max(0f, value); }
        public event Action<UIScaleMotion> Shown;
        public event Action<UIScaleMotion> Hidden;

        private void Awake()
        {
            Initialize();
            if (GetComponent<UIScaleTransition>() == null) InitializeStandalone();
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (target == null) target = transform;
            interactionTarget = GetComponent<CanvasGroup>();
            if (fadeTarget == null) fadeTarget = interactionTarget;
            shownScale = target.localScale;
            playback = new UIAnimationRunner(this, Apply, CompleteStandalone);
        }

        private void InitializeStandalone()
        {
            if (standaloneInitialized) return;
            standaloneInitialized = true;
            Snap(visibleOnAwake);
            SetInteraction(visibleOnAwake);
            if (!visibleOnAwake && deactivateWhenHidden) gameObject.SetActive(false);
        }

        /// <summary>Hiện bằng scale; có thể gán vào Button.onClick hoặc UnityEvent.</summary>
        public void Show() => SetVisible(true);
        public void Hide() => SetVisible(false);
        public void ShowImmediate() => SetVisible(true, true);
        public void HideImmediate() => SetVisible(false, true);

        /// <summary>Đổi trạng thái; lệnh mới tiếp tục từ scale và alpha hiện tại. Trả false khi không nhận yêu cầu.</summary>
        public bool SetVisible(bool show, bool immediately = false)
        {
            Initialize();
            var adapter = GetComponent<UIScaleTransition>();
            if (adapter != null)
            {
                var view = GetComponent<UIView>();
                return view != null && view.IsInitialized && view.Transition == adapter &&
                    (show ? view.Show(immediately) : view.Hide(immediately));
            }
            InitializeStandalone();
            if (!enabled || target == null || (transform.parent != null && !transform.parent.gameObject.activeInHierarchy)) return false;
            if (State == (show ? UIState.Visible : UIState.Hidden) ||
                (!immediately && State == (show ? UIState.Showing : UIState.Hiding))) return false;
            playback.Stop();
            uint request = playback.Version;
            float duration = Prepare(show);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (request != playback.Version || !isActiveAndEnabled) return false;
            SetInteraction(false);
            playback.Play(immediately ? 0f : duration, useUnscaledTime);
            return true;
        }

        /// <summary>Lưu scale hiển thị mới. Chỉ gọi khi đã hiện hoàn toàn và không có hiệu ứng khác ghi scale.</summary>
        public bool RefreshShownScale()
        {
            Initialize();
            if (State != UIState.Visible || target == null) return false;
            shownScale = target.localScale;
            return true;
        }

        internal void Bind(UIView view) { Initialize(); owner = view; }
        internal bool FadesCanvasGroup(CanvasGroup group) { Initialize(); return fade && fadeTarget == group; }
        internal void Cancel() => playback?.Stop();

        internal void Snap(bool show)
        {
            Initialize();
            playback.Stop();
            if (target != null) target.localScale = show ? shownScale : Vector3.Scale(shownScale, hiddenScaleMultiplier);
            if (fade && fadeTarget != null) fadeTarget.alpha = show ? shownAlpha : 0f;
            State = show ? UIState.Visible : UIState.Hidden;
        }

        private float Prepare(bool show)
        {
            if (show && State == UIState.Hidden)
            {
                if (target != null) target.localScale = Vector3.Scale(shownScale, hiddenScaleMultiplier);
                if (fade && fadeTarget != null) fadeTarget.alpha = 0f;
            }
            startScale = target != null ? target.localScale : shownScale;
            endScale = show ? shownScale : Vector3.Scale(shownScale, hiddenScaleMultiplier);
            startAlpha = fadeTarget != null ? fadeTarget.alpha : 1f;
            endAlpha = show ? shownAlpha : 0f;
            activeCurve = show ? showCurve : hideCurve;
            State = show ? UIState.Showing : UIState.Hiding;
            return target == null ? 0f : Mathf.Max(0f, show ? showDuration : hideDuration);
        }

        private void Apply(float progress)
        {
            float eased = activeCurve != null && activeCurve.length > 0 ? activeCurve.Evaluate(progress) : progress;
            if (target != null) target.localScale = Vector3.LerpUnclamped(startScale, endScale, eased);
            if (fade && fadeTarget != null) fadeTarget.alpha = Mathf.Clamp01(Mathf.LerpUnclamped(startAlpha, endAlpha, eased));
        }

#if PRIME_TWEEN
        internal Tween PlayForView(UIView view, bool show)
#else
        internal IEnumerator PlayForView(UIView view, bool show)
#endif
        {
            Bind(view);
            playback.Stop();
            float duration = Prepare(show);
            return playback.PlayExternal(duration, useUnscaledTime);
        }

        private void CompleteStandalone()
        {
            bool show = State == UIState.Showing;
            Snap(show);
            uint completedVersion = playback.Version;
            SetInteraction(show);
            if (!show && deactivateWhenHidden) gameObject.SetActive(false);
            if (completedVersion != playback.Version) return;
            if (show) onShown.Invoke();
            else onHidden.Invoke();
            if (this == null || completedVersion != playback.Version) return;
            if (show) Shown?.Invoke(this);
            else Hidden?.Invoke(this);
        }

        private void SetInteraction(bool value)
        {
            if (!manageInteraction || interactionTarget == null) return;
            interactionTarget.interactable = value;
            interactionTarget.blocksRaycasts = value;
        }

        private void OnDisable()
        {
            if (!IsTransitioning) return;
            if (owner != null)
            {
                if (owner.State == UIState.Showing) owner.Show(true);
                else if (owner.State == UIState.Hiding) owner.Hide(true);
                else Cancel();
                return;
            }
            bool show = State == UIState.Showing;
            Snap(show);
            SetInteraction(show);
        }

        private void OnDestroy() { Cancel(); Shown = null; Hidden = null; }
        private void OnValidate() { showDuration = Mathf.Max(0f, showDuration); hideDuration = Mathf.Max(0f, hideDuration); }
    }
}

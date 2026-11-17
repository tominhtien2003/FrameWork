using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
#if PRIME_TWEEN
using PrimeTween;
#endif

namespace FrameWork
{
    public enum UISlideEdge { Top, Bottom, Left, Right }
    public enum UISlideDistanceMode { Offset, OutsideContainer }

    /// <summary>Hiệu ứng trượt và mờ dần, dùng độc lập hoặc kết hợp với UIView qua UISlideTransition.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class UISlideMotion : MonoBehaviour
    {
        [Header("Đối tượng áp dụng")]
        [Tooltip("Đối tượng cần trượt. Nếu LayoutGroup điều khiển vị trí gốc, hãy chọn một đối tượng con làm lớp chứa để trượt.")]
        [SerializeField] private RectTransform target;
        [Tooltip("CanvasGroup cần đổi độ mờ. Để trống để dùng CanvasGroup trên cùng GameObject.")]
        [SerializeField] private CanvasGroup fadeTarget;
        [Tooltip("Vùng giới hạn khi dùng OutsideContainer. Để trống để dùng RectTransform cha của đối tượng trượt.")]
        [SerializeField] private RectTransform container;

        [Header("Hiệu ứng trượt")]
        [Tooltip("Cạnh bắt đầu đi vào: Top = trên, Bottom = dưới, Left = trái, Right = phải.")]
        [SerializeField] private UISlideEdge enterFrom = UISlideEdge.Bottom;
        [Tooltip("Cạnh đi ra khi ẩn. Có thể chọn khác cạnh đi vào.")]
        [SerializeField] private UISlideEdge exitTo = UISlideEdge.Bottom;
        [Tooltip("Offset: trượt theo khoảng cách cố định. OutsideContainer: đưa toàn bộ đối tượng ra ngoài vùng giới hạn.")]
        [SerializeField] private UISlideDistanceMode distanceMode = UISlideDistanceMode.Offset;
        [Tooltip("Khoảng cách trượt theo đơn vị UI của đối tượng cha, áp dụng cho chế độ Offset.")]
        [SerializeField, Min(0f)] private float distance = 300f;
        [Tooltip("Khoảng cách chừa thêm bên ngoài vùng giới hạn, áp dụng cho chế độ OutsideContainer.")]
        [SerializeField, Min(0f)] private float outsideMargin = 10f;
        [Tooltip("Thời gian hiện, tính bằng giây. Bằng 0 để hiện tức thì.")]
        [SerializeField, Min(0f)] private float showDuration = 0.3f;
        [Tooltip("Thời gian ẩn, tính bằng giây. Bằng 0 để ẩn tức thì.")]
        [SerializeField, Min(0f)] private float hideDuration = 0.2f;
        [Tooltip("Đường cong tiến độ khi hiện. Trục thời gian và tiến độ chuẩn hóa từ 0 đến 1.")]
        [SerializeField] private AnimationCurve showCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 3f, 3f), new Keyframe(1f, 1f, 0f, 0f));
        [Tooltip("Đường cong tiến độ khi ẩn, dùng chung cho chuyển động và độ mờ.")]
        [SerializeField] private AnimationCurve hideCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 3f, 3f));
        [Tooltip("Bật để hiệu ứng vẫn chạy khi Time.timeScale bằng 0, ví dụ lúc tạm dừng trò chơi.")]
        [SerializeField] private bool useUnscaledTime = true;

        [Header("Hiệu ứng mờ dần")]
        [Tooltip("Kết hợp thay đổi độ mờ trong lúc trượt.")]
        [SerializeField] private bool fade = true;
        [Tooltip("Alpha khi hiện hoàn toàn: 0 = trong suốt, 1 = rõ hoàn toàn.")]
        [SerializeField, Range(0f, 1f)] private float shownAlpha = 1f;

        [Header("Chỉ dùng độc lập; khi có adapter, UIView quản lý các thiết lập này")]
        [Tooltip("Hiện ngay khi Awake. Khi có UISlideTransition, trạng thái ban đầu do UIView quyết định.")]
        [SerializeField] private bool visibleOnAwake = true;
        [Tooltip("Tự khóa tương tác khi đang trượt hoặc đã ẩn, mở lại khi hiện xong.")]
        [SerializeField] private bool manageInteraction = true;
        [Tooltip("Tắt GameObject sau khi ẩn xong. Controller bên ngoài vẫn có thể gọi Show để mở lại.")]
        [SerializeField] private bool deactivateWhenHidden;
        [Tooltip("Gọi khi hiện xong trong chế độ độc lập. Khi dùng UIView, hãy theo dõi sự kiện Shown của view.")]
        [SerializeField] private UnityEvent onShown = new UnityEvent();
        [Tooltip("Gọi khi ẩn xong trong chế độ độc lập. Lệnh bị thay thế không phát sự kiện hoàn tất.")]
        [SerializeField] private UnityEvent onHidden = new UnityEvent();

        private readonly Vector3[] corners = new Vector3[4];
        private Vector2 shownPosition, startPosition, endPosition;
        private float startAlpha, endAlpha;
        private AnimationCurve activeCurve;
        private bool initialized, standaloneInitialized, externalPlayback;
        private uint version;
        private UIView owner;
        private CanvasGroup interactionTarget;
#if PRIME_TWEEN
        private Tween activeTween;
        private static readonly Action<UISlideMotion, float> ApplyProgress = (motion, progress) => motion.Apply(progress);
        private static readonly Action<UISlideMotion> CompletePlayback = motion => motion.CompleteStandalone();
#else
        private Coroutine activeCoroutine;
#endif

        public UIState State { get; private set; } = UIState.Hidden;
        public bool IsTransitioning => State == UIState.Showing || State == UIState.Hiding;
        public UISlideEdge EnterFrom { get => enterFrom; set => enterFrom = value; }
        public UISlideEdge ExitTo { get => exitTo; set => exitTo = value; }
        public float ShowDuration { get => showDuration; set => showDuration = Mathf.Max(0f, value); }
        public float HideDuration { get => hideDuration; set => hideDuration = Mathf.Max(0f, value); }
        public event Action<UISlideMotion> Shown;
        public event Action<UISlideMotion> Hidden;

        private void Awake()
        {
            EnsureInitialized();
            if (GetComponent<UISlideTransition>() == null) InitializeStandalone();
        }

        // Các hàm không tham số có thể gán trực tiếp vào Button.onClick hoặc UnityEvent.
        /// <summary>Hiện bằng hiệu ứng; nếu có adapter thì chuyển yêu cầu qua UIView.</summary>
        public void Show() => SetVisible(true);
        /// <summary>Ẩn bằng hiệu ứng; lệnh mới thay thế hiệu ứng đang chạy.</summary>
        public void Hide() => SetVisible(false);
        /// <summary>Hiện tức thì, bỏ qua thời gian chạy hiệu ứng.</summary>
        public void ShowImmediate() => SetVisible(true, true);
        /// <summary>Ẩn tức thì, bỏ qua thời gian chạy hiệu ứng.</summary>
        public void HideImmediate() => SetVisible(false, true);

        /// <summary>Yêu cầu hiện hoặc ẩn. Trả về false nếu trạng thái đích đã được yêu cầu hoặc không thể chạy.</summary>
        /// <param name="show">True để hiện, false để ẩn.</param>
        /// <param name="immediately">True để chuyển tức thì, bỏ qua hiệu ứng.</param>
        public bool SetVisible(bool show, bool immediately = false)
        {
            EnsureInitialized();
            var adapter = GetComponent<UISlideTransition>();
            if (adapter != null)
            {
                var view = GetComponent<UIView>();
                return view != null && view.IsInitialized && view.Transition == adapter &&
                    (show ? view.Show(immediately) : view.Hide(immediately));
            }
            InitializeStandalone();
            if (!enabled || target == null || (transform.parent != null && !transform.parent.gameObject.activeInHierarchy))
                return false;
            if (State == (show ? UIState.Visible : UIState.Hidden) ||
                (!immediately && State == (show ? UIState.Showing : UIState.Hiding))) return false;

            Cancel();
            uint request = version;
            externalPlayback = false;
            float duration = Prepare(show);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (request != version || !isActiveAndEnabled) return false;
            SetInteraction(false);
            if (immediately || duration <= 0f)
            {
                CompleteStandalone();
                return true;
            }
#if PRIME_TWEEN
            activeTween = CreateTween(duration).OnComplete(this, CompletePlayback);
#else
            activeCoroutine = StartCoroutine(PlayStandalone(duration, request));
#endif
            return true;
        }

        /// <summary>Lưu lại vị trí hiển thị sau khi đổi layout hoặc vị trí. Chỉ thực hiện khi đã hiện hoàn toàn.</summary>
        public bool RefreshShownPosition()
        {
            EnsureInitialized();
            if (State != UIState.Visible || target == null) return false;
            shownPosition = target.anchoredPosition;
            return true;
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            if (target == null) target = transform as RectTransform;
            interactionTarget = GetComponent<CanvasGroup>();
            if (fadeTarget == null) fadeTarget = interactionTarget;
            if (target != null) shownPosition = target.anchoredPosition;
            initialized = true;
        }

        private void InitializeStandalone()
        {
            if (standaloneInitialized) return;
            standaloneInitialized = true;
            Snap(visibleOnAwake);
            SetInteraction(visibleOnAwake);
            if (!visibleOnAwake && deactivateWhenHidden) gameObject.SetActive(false);
        }

        internal void Bind(UIView view)
        {
            EnsureInitialized();
            owner = view;
            externalPlayback = true;
        }

        internal bool FadesCanvasGroup(CanvasGroup group)
        {
            EnsureInitialized();
            return fade && fadeTarget == group;
        }

        internal void Cancel()
        {
            ++version;
#if PRIME_TWEEN
            if (activeTween.isAlive) activeTween.Stop();
            activeTween = default;
#else
            if (activeCoroutine != null) StopCoroutine(activeCoroutine);
            activeCoroutine = null;
#endif
        }

        internal void Snap(bool show)
        {
            EnsureInitialized();
            Cancel();
            if (target != null) target.anchoredPosition = show ? shownPosition : HiddenPosition(exitTo);
            if (fade && fadeTarget != null) fadeTarget.alpha = show ? shownAlpha : 0f;
            State = show ? UIState.Visible : UIState.Hidden;
        }

        private float Prepare(bool show)
        {
            EnsureInitialized();
            if (show && State == UIState.Hidden && target != null)
            {
                target.anchoredPosition = HiddenPosition(enterFrom);
                if (fade && fadeTarget != null) fadeTarget.alpha = 0f;
            }
            startPosition = target != null ? target.anchoredPosition : shownPosition;
            endPosition = show ? shownPosition : HiddenPosition(exitTo);
            startAlpha = fadeTarget != null ? fadeTarget.alpha : 1f;
            endAlpha = show ? shownAlpha : 0f;
            activeCurve = show ? showCurve : hideCurve;
            State = show ? UIState.Showing : UIState.Hiding;
            return target == null ? 0f : Mathf.Max(0f, show ? showDuration : hideDuration);
        }

        private void Apply(float progress)
        {
            float eased = activeCurve != null && activeCurve.length > 0 ? activeCurve.Evaluate(progress) : progress;
            if (target != null) target.anchoredPosition = Vector2.LerpUnclamped(startPosition, endPosition, eased);
            if (fade && fadeTarget != null) fadeTarget.alpha = Mathf.Clamp01(Mathf.LerpUnclamped(startAlpha, endAlpha, eased));
        }

        private Vector2 HiddenPosition(UISlideEdge edge)
        {
            Vector2 direction;
            switch (edge)
            {
                case UISlideEdge.Top: direction = Vector2.up; break;
                case UISlideEdge.Bottom: direction = Vector2.down; break;
                case UISlideEdge.Left: direction = Vector2.left; break;
                default: direction = Vector2.right; break;
            }
            var parent = target != null ? target.parent as RectTransform : null;
            var boundsRoot = container != null ? container : parent;
            if (distanceMode != UISlideDistanceMode.OutsideContainer || parent == null || boundsRoot == null ||
                boundsRoot == target || boundsRoot.IsChildOf(target))
                return shownPosition + direction * Mathf.Max(0f, distance);

            // Tính biên tại vị trí hiển thị gốc, không di chuyển Transform hoặc yêu cầu dựng lại layout.
            target.GetWorldCorners(corners);
            Vector3 restingDelta = parent.TransformVector((Vector3)(shownPosition - target.anchoredPosition));
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 point = boundsRoot.InverseTransformPoint(corners[i] + restingDelta);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            Rect rect = boundsRoot.rect;
            float margin = Mathf.Max(0f, outsideMargin);
            float amount;
            switch (edge)
            {
                case UISlideEdge.Top: amount = rect.yMax - min.y + margin; break;
                case UISlideEdge.Bottom: amount = max.y - rect.yMin + margin; break;
                case UISlideEdge.Left: amount = max.x - rect.xMin + margin; break;
                default: amount = rect.xMax - min.x + margin; break;
            }
            Vector3 worldOffset = boundsRoot.TransformVector((Vector3)(direction * Mathf.Max(0f, amount)));
            return shownPosition + (Vector2)parent.InverseTransformVector(worldOffset);
        }

#if PRIME_TWEEN
        private Tween CreateTween(float duration) => Tween.Custom(this, 0f, 1f, duration,
            ApplyProgress, Ease.Linear, useUnscaledTime: useUnscaledTime);

        internal Tween PlayForView(UIView view, bool show)
        {
            Cancel();
            Bind(view);
            float duration = Prepare(show);
            if (duration <= 0f) return default;
            activeTween = CreateTween(duration);
            return activeTween;
        }
#else
        internal IEnumerator PlayForView(UIView view, bool show)
        {
            Cancel();
            Bind(view);
            float duration = Prepare(show);
            return duration <= 0f ? null : Animate(duration, version);
        }

        private IEnumerator Animate(float duration, uint request)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                if (request != version || target == null) yield break;
                elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                Apply(Mathf.Clamp01(elapsed / duration));
            }
        }

        private IEnumerator PlayStandalone(float duration, uint request)
        {
            yield return Animate(duration, request);
            if (request == version) CompleteStandalone();
        }
#endif

        private void CompleteStandalone()
        {
            bool show = State == UIState.Showing;
            Snap(show);
            uint completedVersion = version;
            SetInteraction(show);
            if (!show && deactivateWhenHidden) gameObject.SetActive(false);
            if (completedVersion != version) return;
            if (show) onShown.Invoke();
            else onHidden.Invoke();
            if (this == null || completedVersion != version) return;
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
            if (externalPlayback && owner != null)
            {
                // Hoàn tất qua UIView để trạng thái và callback không bị kẹt khi đối tượng bị tắt từ bên ngoài.
                if (owner.State == UIState.Showing) owner.Show(true);
                else if (owner.State == UIState.Hiding) owner.Hide(true);
                else Cancel();
                return;
            }
            bool show = State == UIState.Showing;
            Snap(show);
            SetInteraction(show);
        }

        private void OnDestroy()
        {
            Cancel();
            Shown = null;
            Hidden = null;
        }

        private void OnValidate()
        {
            showDuration = Mathf.Max(0f, showDuration);
            hideDuration = Mathf.Max(0f, hideDuration);
            distance = Mathf.Max(0f, distance);
            outsideMargin = Mathf.Max(0f, outsideMargin);
        }
    }
}

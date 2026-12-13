using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrameWork
{
    /// <summary>
    /// Presents one action. Hold and automatic progress belong to this visible binding only.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class IndicatorButtonView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerClickHandler, IPointerExitHandler
    {
        [Header("References")]
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;
        [SerializeField, Tooltip("Icon dùng khi action chưa có icon riêng.")]
        private Sprite defaultIcon;
        [SerializeField, Tooltip("Nhãn phụ báo thao tác giữ hoặc tự kích hoạt.")]
        private TMP_Text modeHint;
        [SerializeField] private GameObject holdTrack;
        [SerializeField] private GameObject autoTrack;
        [SerializeField] private Image holdFill;
        [SerializeField] private Image autoFill;
        [SerializeField] private GameObject badge;
        [SerializeField] private Transform scaleRoot;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Feedback")]
        [SerializeField, Min(0f)] private float pressedScale = 1.12f;
        [SerializeField, Min(0f)] private float scaleDuration = 0.12f;
        [SerializeField] private bool _tweenPressScale;
        [SerializeField] private bool _easeProgress;
        [SerializeField, Min(0f)] private float _holdReleaseDuration;
        [SerializeField, Range(0f, 1f)] private float unavailableAlpha = 0.5f;
        [SerializeField] private bool useUnscaledTime = true;

        private IndicatorAction action;
        private Action requestClose;
        private Action actionChanged;
        private IndicatorContainerView closeOwner;
        private IndicatorTarget closeTarget;
        private int closeVersion;
        private Transform cachedScaleRoot;
        private Vector3 originalScale;
        private Vector3 _scaleTweenTarget;
        private Tween _scaleTween;
        private Tween _holdReleaseTween;
        private bool visible;
        private bool wasAvailable;
        private bool pointerPressed;
        private bool holdAtPress;
        private bool pressConsumed;
        private bool clickEligible;
        private bool autoConsumed;
        private bool activating;
        private int pointerId;
        private int releasedPointerId;
        private int bindingVersion;
        private int lastActivationFrame = -1;
        private float holdElapsed;
        private float autoElapsed;

        public IndicatorAction Action => action;
        public bool IsVisible => visible && isActiveAndEnabled;

        protected virtual void Awake()
        {
            ResolveReferences();
            Refresh();
        }

        protected virtual void OnEnable()
        {
            CancelProgress();
            Refresh();
        }

        protected virtual void OnDisable()
        {
            CancelProgress();
            ApplyInteraction(false);
        }

        protected virtual void OnDestroy()
        {
            Unsubscribe();
            action = null;
            requestClose = null;
            closeOwner = null;
            closeTarget = null;
        }

        public virtual void Bind(IndicatorAction value, Action closeCallback)
        {
            ResolveReferences();
            Unsubscribe();
            bindingVersion++;
            action = value;
            requestClose = closeCallback;
            closeOwner = null;
            closeTarget = null;
            CancelProgress();
            wasAvailable = false;

            if (actionChanged == null) actionChanged = HandleActionChanged;
            if (action != null) action.AddViewListener(actionChanged);

            Refresh();
            OnBound();
        }

        internal void BindTarget(IndicatorAction value, IndicatorContainerView owner, IndicatorTarget target, int version)
        {
            int expectedVersion = bindingVersion + 1;
            Bind(value, null);
            // OnBound overrides can rebind or clear this button.
            if (bindingVersion != expectedVersion || action != value) return;
            closeOwner = owner;
            closeTarget = target;
            closeVersion = version;
        }

        public virtual void Clear()
        {
            Unsubscribe();
            bindingVersion++;
            action = null;
            requestClose = null;
            closeOwner = null;
            closeTarget = null;
            visible = false;
            wasAvailable = false;
            CancelProgress();
            Refresh();
            OnCleared();
        }

        public virtual void SetVisible(bool value)
        {
            if (visible == value) return;

            visible = value;
            CancelProgress();
            Refresh();
            OnVisibilityChanged(value);
        }

        /// <summary>Override to add presentation without changing the action itself.</summary>
        public virtual void Refresh()
        {
            bool hasAction = action != null;
            string text = hasAction ? action.DisplayText ?? string.Empty : string.Empty;
            if (label != null && label.text != text) label.text = text;
            if (icon != null)
            {
                Sprite actionIcon = hasAction ? action.Icon : null;
                icon.sprite = hasAction && actionIcon == null ? defaultIcon : actionIcon;
                icon.enabled = icon.sprite != null;
            }

            bool showBadge = hasAction && action.ShowBadge;
            if (badge != null && badge.activeSelf != showBadge) badge.SetActive(showBadge);
            RefreshAvailability(true);
        }

        protected virtual void Update()
        {
            if (!visible || action == null) return;
            bool available = RefreshAvailability();
            float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            UpdateScale(deltaTime);
            if (!available || activating) return;

            if (pointerPressed && holdAtPress != action.IsHold)
            {
                CancelProgress();
                return;
            }

            // A hold wins when both timers complete in the same frame.
            if (pointerPressed && holdAtPress && !pressConsumed)
            {
                holdElapsed += deltaTime;
                float duration = action.HoldDuration;
                SetTimedFill(holdFill, holdElapsed / duration);
                if (holdElapsed >= duration)
                {
                    Activate();
                    return;
                }
            }

            if (!action.AutoPlay || autoConsumed) return;
            autoElapsed += deltaTime;
            float autoDuration = action.AutoDuration;
            SetTimedFill(autoFill, autoElapsed / autoDuration);
            if (autoElapsed >= autoDuration) Activate();
        }

        public virtual void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !CanInteract || pointerPressed) return;

            pointerPressed = true;
            pointerId = eventData.pointerId;
            holdAtPress = action.IsHold;
            pressConsumed = false;
            clickEligible = false;
            holdElapsed = 0f;
            ResetHoldFill();
        }

        public virtual void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !pointerPressed ||
                eventData.pointerId != pointerId) return;

            clickEligible = CanInteract && !holdAtPress && !action.IsHold && !pressConsumed;
            releasedPointerId = pointerId;
            pointerPressed = false;
            holdElapsed = 0f;
            ReleaseHoldFill();
        }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left ||
                eventData.pointerId != releasedPointerId || !clickEligible) return;

            clickEligible = false;
            if (CanInteract && !action.IsHold) Activate();
        }

        public virtual void OnPointerExit(PointerEventData eventData)
        {
            if (pointerPressed ? eventData.pointerId != pointerId : eventData.pointerId != releasedPointerId) return;
            if (pointerPressed) ReleaseHoldFill();
            pointerPressed = false;
            clickEligible = false;
            holdElapsed = 0f;
        }

        protected virtual void OnBound() { }
        protected virtual void OnCleared() { }
        protected virtual void OnVisibilityChanged(bool value) { }
        protected virtual void OnActivated(IndicatorAction activatedAction) { }

        private bool CanInteract => visible && isActiveAndEnabled && action != null && action.IsAvailable;

        private void Activate()
        {
            if (!CanInteract || activating || lastActivationFrame == Time.frameCount) return;

            IndicatorAction activatedAction = action;
            Action closeCallback = requestClose;
            IndicatorContainerView owner = closeOwner;
            IndicatorTarget target = closeTarget;
            int targetVersion = closeVersion;
            int version = bindingVersion;
            bool hideOnActivate = activatedAction.HideOnActivate;

            // Consume all activation paths before gameplay callbacks can refresh this view.
            pressConsumed = true;
            lastActivationFrame = Time.frameCount;
            clickEligible = false;
            autoConsumed = true;
            holdElapsed = 0f;
            autoElapsed = 0f;
            ResetHoldFill();
            SetFill(autoFill, 0f);

            bool succeeded;
            activating = true;
            try
            {
                succeeded = activatedAction.TryActivate();
            }
            finally
            {
                activating = false;
            }

            // A callback may destroy, hide, clear, or rebind this view.
            if (this == null || bindingVersion != version || action != activatedAction) return;
            RefreshModePresentation(CanInteract);
            if (!succeeded || this == null || bindingVersion != version || action != activatedAction) return;
            OnActivated(activatedAction);
            if (this == null || bindingVersion != version || action != activatedAction || !visible) return;
            if (hideOnActivate)
            {
                if (owner != null) owner.RequestClose(target, targetVersion);
                else closeCallback?.Invoke();
            }
        }

        private void HandleActionChanged()
        {
            Refresh();
        }

        private bool RefreshAvailability(bool force = false)
        {
            bool available = CanInteract;
            if (wasAvailable != available)
            {
                CancelProgress();
                wasAvailable = available;
                force = true;
            }

            if (force)
            {
                ApplyInteraction(available);
                RefreshModePresentation(available);
            }
            return available;
        }

        private void RefreshModePresentation(bool available)
        {
            bool showHold = available && action.IsHold;
            bool showAuto = available && action.AutoPlay && !autoConsumed;
            if (holdTrack != null && holdTrack.activeSelf != showHold) holdTrack.SetActive(showHold);
            if (autoTrack != null && autoTrack.activeSelf != showAuto) autoTrack.SetActive(showAuto);

            if (modeHint == null) return;
            string hint = showHold ? (showAuto ? "Hold / Auto" : "Hold") : (showAuto ? "Auto" : string.Empty);
            if (modeHint.text != hint) modeHint.text = hint;
            modeHint.enabled = hint.Length > 0;
        }

        private void ApplyInteraction(bool available)
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = visible && action != null ? (available ? 1f : unavailableAlpha) : 0f;
            canvasGroup.interactable = available;
            canvasGroup.blocksRaycasts = available;
        }

        private void CancelProgress()
        {
            pointerPressed = false;
            holdAtPress = false;
            pressConsumed = false;
            clickEligible = false;
            autoConsumed = false;
            holdElapsed = 0f;
            autoElapsed = 0f;
            ResetHoldFill();
            SetFill(autoFill, 0f);
            if (_scaleTween.isAlive) _scaleTween.Stop();
            _scaleTweenTarget = originalScale;
            if (cachedScaleRoot != null) cachedScaleRoot.localScale = originalScale;
        }

        private void ResolveReferences()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (scaleRoot == null) scaleRoot = transform;
            if (cachedScaleRoot == scaleRoot) return;
            cachedScaleRoot = scaleRoot;
            originalScale = scaleRoot.localScale;
        }

        private void UpdateScale(float deltaTime)
        {
            if (cachedScaleRoot == null || (scaleDuration > 0f && deltaTime <= 0f)) return;
            Vector3 targetScale = originalScale * (pointerPressed && !pressConsumed ? pressedScale : 1f);
            Vector3 currentScale = cachedScaleRoot.localScale;
            if (_tweenPressScale && scaleDuration > 0f)
            {
                if (_scaleTweenTarget.Equals(targetScale)) return;
                if (_scaleTween.isAlive) _scaleTween.Stop();
                _scaleTweenTarget = targetScale;
                if (!currentScale.Equals(targetScale))
                    _scaleTween = Tween.Scale(cachedScaleRoot, targetScale, scaleDuration, Ease.OutQuad,
                        useUnscaledTime: useUnscaledTime);
                return;
            }
            if (currentScale.Equals(targetScale)) return;
            float progress = scaleDuration > 0f ? 1f - Mathf.Exp(-deltaTime / scaleDuration) : 1f;
            Vector3 nextScale = Vector3.Lerp(currentScale, targetScale, progress);
            cachedScaleRoot.localScale = nextScale == targetScale ? targetScale : nextScale;
        }

        private void Unsubscribe()
        {
            if (!ReferenceEquals(action, null)) action.RemoveViewListener(actionChanged);
        }

        private void ResetHoldFill()
        {
            if (_holdReleaseTween.isAlive) _holdReleaseTween.Stop();
            SetFill(holdFill, 0f);
        }

        private void ReleaseHoldFill()
        {
            if (holdFill == null || holdFill.fillAmount <= 0f) return;
            if (_holdReleaseDuration <= 0f)
            {
                ResetHoldFill();
                return;
            }
            _holdReleaseTween = Tween.UIFillAmount(holdFill, 0f, _holdReleaseDuration, Ease.OutQuad,
                useUnscaledTime: useUnscaledTime);
        }

        private void SetTimedFill(Image image, float progress)
        {
            if (image == null) return;
            float normalized = Mathf.Clamp01(progress);
            image.fillAmount = _easeProgress ? Easing.Evaluate(normalized, Ease.OutQuad) : normalized;
        }

        private static void SetFill(Image image, float value)
        {
            if (image != null) image.fillAmount = Mathf.Clamp01(value);
        }
    }
}

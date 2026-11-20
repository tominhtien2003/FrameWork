#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrameWork
{
    public enum ApplyEffectType
    {
        Child,
        Parent
    }
    public class UIButtonCustom : Button
    {
        [SerializeField] private Transform renderTransform;
        [SerializeField] private ApplyEffectType applyEffectType = ApplyEffectType.Child;
        
        [SerializeField] private bool hasSound = true;
        [SerializeField] private bool hasEffect = true;
        [SerializeField] private bool hasVibravite;

        public bool HasVibravite
        {
            get => hasVibravite;
            set => hasVibravite = value;
        }
        
        public UnityEvent onEnter = new UnityEvent(), 
            onDown = new UnityEvent(),
            onExit = new UnityEvent(),
            onUp = new UnityEvent();
        
        private Vector3 initScale;
        private int? pressedPointer;
        private const float EffectDuration = 0.2f;
#if PRIME_TWEEN
        private Tween scaleEffect;
#else
        private Coroutine scaleEffect;
#endif
        
        protected override void Awake()
        {
            base.Awake();
            if (renderTransform == null)
            {
                if (applyEffectType == ApplyEffectType.Parent) renderTransform = transform;
                else if (transform.childCount > 0) renderTransform = transform.GetChild(0);
            }
            if (renderTransform != null) initScale = renderTransform.localScale;
        }
        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button != PointerEventData.InputButton.Left || !CanInteract() || pressedPointer.HasValue) return;

            pressedPointer = eventData.pointerId;
            var audioManager = global::FrameWork.AudioManager.Instance;
            if (hasSound && audioManager != null) audioManager.PlayButtonSound();
            if (hasVibravite) HapticManager.Light();

            PlayScaleEffect(initScale * 1.1f);
            onDown.Invoke();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (CanInteract()) onEnter.Invoke();
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (eventData.button != PointerEventData.InputButton.Left || pressedPointer != eventData.pointerId) return;

            pressedPointer = null;
            PlayScaleEffect(initScale);
            if (CanInteract()) onUp.Invoke();
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            if (CanInteract()) onExit.Invoke();
        }

        private bool CanInteract() => isActiveAndEnabled && IsInteractable();

        private void PlayScaleEffect(Vector3 target)
        {
            if (!hasEffect || renderTransform == null || !isActiveAndEnabled) return;

            StopScaleEffect();
#if PRIME_TWEEN
            scaleEffect = Tween.Scale(renderTransform, target, EffectDuration, Ease.OutCubic, useUnscaledTime: true);
#else
            scaleEffect = StartCoroutine(AnimateScale(target));
#endif
        }

        private void StopScaleEffect()
        {
#if PRIME_TWEEN
            if (scaleEffect.isAlive) scaleEffect.Stop();
#else
            if (scaleEffect != null) StopCoroutine(scaleEffect);
#endif
            scaleEffect = default;
        }

#if !PRIME_TWEEN
        private IEnumerator AnimateScale(Vector3 target)
        {
            Vector3 start = renderTransform.localScale;
            float startedAt = Time.unscaledTime;
            while (renderTransform != null)
            {
                yield return null;
                if (renderTransform == null) break;

                float progress = Mathf.Clamp01((Time.unscaledTime - startedAt) / EffectDuration);
                float remaining = 1f - progress;
                float eased = 1f - remaining * remaining * remaining;
                renderTransform.localScale = Vector3.LerpUnclamped(start, target, eased);
                if (progress >= 1f) break;
            }
            scaleEffect = null;
        }
#endif

        protected override void OnDisable()
        {
            base.OnDisable();
            pressedPointer = null;
            if (!Application.isPlaying) return;

            StopScaleEffect();
            if (hasEffect && renderTransform != null) renderTransform.localScale = initScale;
        }

    }
}

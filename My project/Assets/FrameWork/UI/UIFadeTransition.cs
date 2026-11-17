#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
using Ease = FrameWork.UIFallbackEase;
#endif
using UnityEngine;

namespace FrameWork
{
    public class UIFadeTransition : UITransition
    {
        [SerializeField, Min(0f)] private float showDuration = 0.25f;
        [SerializeField, Min(0f)] private float hideDuration = 0.2f;
        [SerializeField] private Ease showEase = Ease.OutCubic;
        [SerializeField] private Ease hideEase = Ease.InCubic;

        [SerializeField] private bool useUnscaledTime = true;

        public float ShowDuration
        {
            get => showDuration;
            set => showDuration = Mathf.Max(0f, value);
        }

        public float HideDuration
        {
            get => hideDuration;
            set => hideDuration = Mathf.Max(0f, value);
        }

#if PRIME_TWEEN
        public override Tween PlayShow(UIView view)
        {
            CanvasGroup target = view.CanvasGroup;
            if (target == null || showDuration <= 0f)
            {
                SnapShown(view);
                return default;
            }

            return Tween.Alpha(target, endValue: 1f, duration: showDuration, ease: showEase, useUnscaledTime: useUnscaledTime);
        }

        public override Tween PlayHide(UIView view)
        {
            CanvasGroup target = view.CanvasGroup;
            if (target == null || hideDuration <= 0f)
            {
                SnapHidden(view);
                return default;
            }

            return Tween.Alpha(target, endValue: 0f, duration: hideDuration, ease: hideEase, useUnscaledTime: useUnscaledTime);
        }
#else
        public override IEnumerator PlayShow(UIView view) =>
            CreateFade(view.CanvasGroup, 1f, showDuration, showEase);

        public override IEnumerator PlayHide(UIView view) =>
            CreateFade(view.CanvasGroup, 0f, hideDuration, hideEase);

        private IEnumerator CreateFade(CanvasGroup target, float end, float duration, Ease ease)
        {
            if (target == null || duration <= 0f || target.alpha == end) return null;
            return Fade(target, target.alpha, end, duration, ease, useUnscaledTime);
        }

        private static IEnumerator Fade(CanvasGroup target, float start, float end, float duration, Ease ease, bool unscaled)
        {
            if (ease == Ease.Default || ease == Ease.Custom) ease = Ease.OutQuad;

            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                yield return null;
                if (target == null) yield break;

                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                target.alpha = Mathf.LerpUnclamped(start, end, UIFallbackEasing.Evaluate(progress, ease));
            }
        }
#endif

        private void OnValidate()
        {
            showDuration = Mathf.Max(0f, showDuration);
            hideDuration = Mathf.Max(0f, hideDuration);
        }
    }
}

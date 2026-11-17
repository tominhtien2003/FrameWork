#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class UINotifyMess : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI txtNotifyMess;
        [SerializeField] private CanvasGroup canvasGroup;
        private Color defaultTextColor;
        private Vector2 destination;
        private float fadeDuration;
        private float expiresAt;
        private UINotify owner;

#if PRIME_TWEEN
        private Tween movement;
        private Sequence lifetime;
#else
        private Coroutine movement;
        private Coroutine lifetime;
#endif

        internal RectTransform Rect { get; private set; }

        internal bool Prepare()
        {
            if (txtNotifyMess == null) txtNotifyMess = GetComponentInChildren<TextMeshProUGUI>(true);
            if (txtNotifyMess == null) return false;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            defaultTextColor = txtNotifyMess.color;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            Rect = (RectTransform)transform;
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0.5f, 1f);
            gameObject.SetActive(false);
            return true;
        }

        internal void Present(UINotify notify, string message, Color? textColor, Vector2 startPosition, float expiresAt, float duration)
        {
            StopAnimations();
            txtNotifyMess.text = message;
            txtNotifyMess.color = textColor ?? defaultTextColor;
            canvasGroup.alpha = 0f;
            Rect.anchoredPosition = destination = startPosition;

            gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(Rect);
            owner = notify;
            this.expiresAt = expiresAt;
            fadeDuration = duration;
            StartLifetime(enter: true);
        }

        internal void MoveTo(Vector2 position, float duration)
        {
            if (destination == position && (duration > 0f || Rect.anchoredPosition == position)) return;
            destination = position;
            StopAnimation(ref movement);
            if (duration <= 0f)
            {
                Rect.anchoredPosition = position;
                return;
            }

#if PRIME_TWEEN
            movement = Tween.UIAnchoredPosition(Rect, endValue: position, duration: duration,
                ease: Ease.OutCubic, useUnscaledTime: true);
#else
            movement = StartCoroutine(AnimateMovement(duration));
#endif
        }

        internal void Release()
        {
            owner = null;
            StopAnimations();
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (owner != null) StartLifetime(enter: false);
        }

        private void OnDisable()
        {
            StopAnimations();
            if (Rect != null) Rect.anchoredPosition = destination;
        }

        private void StartLifetime(bool enter)
        {
            float remaining = expiresAt - Time.unscaledTime;
            if (remaining <= 0f)
            {
                owner.Expire(this);
                return;
            }

            float exitDuration = Mathf.Min(fadeDuration, remaining);
            float enterDuration = enter ? fadeDuration : 0f;
#if PRIME_TWEEN
            lifetime = Sequence.Create(useUnscaledTime: true);
            if (enterDuration > 0f)
                lifetime.Chain(Tween.Alpha(canvasGroup, 1f, enterDuration, Ease.OutCubic));
            else if (remaining > exitDuration)
                canvasGroup.alpha = 1f;

            float hold = remaining - enterDuration - exitDuration;
            if (hold > 0f) lifetime.ChainDelay(hold);
            if (exitDuration > 0f)
                lifetime.Chain(Tween.Alpha(canvasGroup, 0f, exitDuration, Ease.OutCubic));

            lifetime.ChainCallback(this, slot => slot.CompleteLifetime());
#else
            lifetime = StartCoroutine(AnimateLifetime(enterDuration, exitDuration));
#endif
        }

        private void CompleteLifetime()
        {
            lifetime = default;
            if (owner != null) owner.Expire(this);
        }

        private void StopAnimations()
        {
            StopAnimation(ref movement);
#if PRIME_TWEEN
            if (lifetime.isAlive) lifetime.Stop();
            lifetime = default;
#else
            StopAnimation(ref lifetime);
#endif
        }

#if PRIME_TWEEN
        private static void StopAnimation(ref Tween tween)
        {
            if (tween.isAlive) tween.Stop();
            tween = default;
        }
#else
        private void StopAnimation(ref Coroutine coroutine)
        {
            if (coroutine != null) StopCoroutine(coroutine);
            coroutine = null;
        }

        private IEnumerator AnimateLifetime(float enterDuration, float exitDuration)
        {
            if (enterDuration > 0f)
                yield return AnimateAlpha(1f, Time.unscaledTime + enterDuration, enterDuration);

            float exitStart = expiresAt - exitDuration;
            float hold = exitStart - Time.unscaledTime;
            if (hold > 0f)
            {
                canvasGroup.alpha = 1f;
                yield return new WaitForSecondsRealtime(hold);
            }

            float remaining = expiresAt - Time.unscaledTime;
            if (remaining > 0f)
                yield return AnimateAlpha(0f, expiresAt, remaining);

            CompleteLifetime();
        }

        private IEnumerator AnimateAlpha(float target, float end, float duration)
        {
            float from = canvasGroup.alpha;
            while (Time.unscaledTime < end)
            {
                canvasGroup.alpha = Mathf.LerpUnclamped(from, target, EaseOutCubic(end, duration));
                yield return null;
            }

            canvasGroup.alpha = target;
        }

        private IEnumerator AnimateMovement(float duration)
        {
            float end = Time.unscaledTime + duration;
            Vector2 from = Rect.anchoredPosition;
            while (Time.unscaledTime < end)
            {
                yield return null;
                Rect.anchoredPosition = Vector2.LerpUnclamped(from, destination, EaseOutCubic(end, duration));
            }

            Rect.anchoredPosition = destination;
            movement = null;
        }

        private static float EaseOutCubic(float end, float duration)
        {
            float remaining = Mathf.Clamp01((end - Time.unscaledTime) / duration);
            return 1f - remaining * remaining * remaining;
        }
#endif
    }
}

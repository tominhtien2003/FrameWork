using System;
#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using UnityEngine;

namespace FrameWork
{
    /// <summary>Chạy tiến độ từ 0 đến 1 cho các component UI; chỉ tạo bộ chạy khi có hiệu ứng.</summary>
    internal sealed class UIAnimationRunner
    {
        private readonly MonoBehaviour owner;
        private readonly Action<float> apply;
        private readonly Action completed;
        private uint version;
        internal bool IsRunning { get; private set; }
        internal uint Version => version;
#if PRIME_TWEEN
        private Tween tween;
        private static readonly Action<UIAnimationRunner, float> UpdateValue = (runner, progress) => runner.apply(progress);
        private static readonly Action<UIAnimationRunner> CompleteValue = runner => runner.Finish();
#else
        private Coroutine coroutine;
#endif

        internal UIAnimationRunner(MonoBehaviour owner, Action<float> apply, Action completed)
        {
            this.owner = owner;
            this.apply = apply;
            this.completed = completed;
        }

        /// <summary>Dừng lượt cũ và chạy lượt mới. Lượt bị hủy không gọi hàm hoàn tất.</summary>
        internal void Play(float duration, bool unscaled)
        {
            Stop();
            uint request = version;
            if (duration <= 0f || owner == null || !owner.isActiveAndEnabled)
            {
                apply(1f);
                if (request == version) completed?.Invoke();
                return;
            }
            IsRunning = true;
#if PRIME_TWEEN
            tween = Tween.Custom(this, 0f, 1f, duration, UpdateValue, Ease.Linear, useUnscaledTime: unscaled)
                .OnComplete(this, CompleteValue);
#else
            coroutine = owner.StartCoroutine(Animate(duration, unscaled, request, true));
#endif
        }

        internal void Stop()
        {
            ++version;
            IsRunning = false;
#if PRIME_TWEEN
            if (tween.isAlive) tween.Stop();
            tween = default;
#else
            if (coroutine != null && owner != null) owner.StopCoroutine(coroutine);
            coroutine = null;
#endif
        }

        private void Finish()
        {
            if (!IsRunning) return;
            IsRunning = false;
#if PRIME_TWEEN
            tween = default;
#else
            coroutine = null;
#endif
            completed?.Invoke();
        }

        // Khi dùng adapter, UIView sở hữu callback hoàn tất và bộ chạy bên ngoài.
#if PRIME_TWEEN
        internal Tween PlayExternal(float duration, bool unscaled)
        {
            Stop();
            if (duration <= 0f) return default;
            IsRunning = true;
            tween = Tween.Custom(this, 0f, 1f, duration, UpdateValue, Ease.Linear, useUnscaledTime: unscaled);
            return tween;
        }
#else
        internal IEnumerator PlayExternal(float duration, bool unscaled)
        {
            Stop();
            if (duration <= 0f) return null;
            IsRunning = true;
            return Animate(duration, unscaled, version, false);
        }

        private IEnumerator Animate(float duration, bool unscaled, uint request, bool finish)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                if (request != version || owner == null) yield break;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                apply(Mathf.Clamp01(elapsed / duration));
                if (request != version) yield break;
            }
            if (finish && request == version) Finish();
        }
#endif

        internal static float EaseOut(float progress)
        {
            float remaining = 1f - Mathf.Clamp01(progress);
            return 1f - remaining * remaining * remaining;
        }
    }
}

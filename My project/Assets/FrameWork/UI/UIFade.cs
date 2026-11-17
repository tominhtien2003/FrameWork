using System;
using System.Collections;
using UnityEngine;

namespace FrameWork
{
    [RequireComponent(typeof(UIFadeTransition))]
    public class UIFade : UIView
    {
        private Action fadeInCompleted;
        private Action fadeOutCompleted;
        private Coroutine pendingAction;
        private uint requestVersion;

        /// <summary>Hiện dần màn che đến khi che kín, sau đó gọi onComplete.</summary>
        public static bool FadeIn(Action onComplete = null, bool immediately = false, float? duration = null)
        {
            var view = UIService.Get<UIFade>();
            return view != null && view.RequestFade(true, onComplete, immediately, duration);
        }

        /// <summary>Ẩn dần màn che đến khi trong suốt, sau đó gọi onComplete.</summary>
        public static bool FadeOut(Action onComplete = null, bool immediately = false, float? duration = null)
        {
            var view = UIService.Get<UIFade>();
            return view != null && view.RequestFade(false, onComplete, immediately, duration);
        }

        /// <summary>Che kín màn hình, chạy action đồng bộ, rồi mở lại. Lệnh fade mới hủy chuỗi hiện tại.</summary>
        public new static bool Transition(Action action, Action onComplete = null,
            float? fadeInDuration = null, float? fadeOutDuration = null)
        {
            var view = UIService.Get<UIFade>();
            if (view == null) return false;
            return view.RequestFade(true, () =>
            {
                uint version = view.requestVersion;
                action?.Invoke();
                if (view != null && version == view.requestVersion)
                    view.RequestFade(false, onComplete, false, fadeOutDuration);
            }, false, fadeInDuration);
        }

        /// <summary>Che kín màn hình, chờ coroutine hoàn tất, rồi mở lại. Cần giữ view tồn tại khi chuyển scene.</summary>
        public static bool TransitionRoutine(Func<IEnumerator> action, Action onComplete = null,
            float? fadeInDuration = null, float? fadeOutDuration = null)
        {
            var view = UIService.Get<UIFade>();
            if (view == null) return false;
            return view.RequestFade(true, () =>
            {
                uint version = view.requestVersion;
                Coroutine routine = view.StartCoroutine(view.RunAction(action, onComplete, fadeOutDuration, version));
                if (view != null && version == view.requestVersion) view.pendingAction = routine;
            }, false, fadeInDuration);
        }

        private IEnumerator RunAction(Func<IEnumerator> action, Action onComplete, float? duration, uint version)
        {
            // Chờ một frame để lưu tham chiếu coroutine trước khi chạy action do bên gọi cung cấp.
            yield return null;
            if (version != requestVersion) yield break;
            IEnumerator routine = action?.Invoke();
            if (version != requestVersion) yield break;
            if (routine != null) yield return routine;
            if (version != requestVersion) yield break;
            pendingAction = null;
            RequestFade(false, onComplete, false, duration);
        }

        private bool RequestFade(bool show, Action onComplete, bool immediately, float? duration)
        {
            if (!IsInitialized || !enabled) return false;
            var parent = transform.parent;
            if (parent != null && !parent.gameObject.activeInHierarchy) return false;

            ++requestVersion;
            if (pendingAction != null) StopCoroutine(pendingAction);
            pendingAction = null;

            // Yêu cầu mới thay thế callback hoàn tất của yêu cầu trước.
            fadeInCompleted = null;
            fadeOutCompleted = null;

            if (State == (show ? UIState.Visible : UIState.Hidden))
            {
                onComplete?.Invoke();
                return true;
            }

            if (show) fadeInCompleted = onComplete;
            else fadeOutCompleted = onComplete;

            var fade = base.Transition as UIFadeTransition;
            float previousDuration = fade == null ? 0f : (show ? fade.ShowDuration : fade.HideDuration);
            if (fade != null && duration.HasValue)
            {
                if (show) fade.ShowDuration = duration.Value;
                else fade.HideDuration = duration.Value;
            }
            try
            {
                if (show) Show(immediately);
                else Hide(immediately);
            }
            finally
            {
                if (fade != null && duration.HasValue)
                {
                    if (show) fade.ShowDuration = previousDuration;
                    else fade.HideDuration = previousDuration;
                }
            }
            return true;
        }

        protected override void OnBeforeShow()
        {
            base.OnBeforeShow();
            fadeOutCompleted = null;
        }

        protected override void OnBeforeHide()
        {
            base.OnBeforeHide();
            fadeInCompleted = null;
        }

        protected override void OnAfterShow()
        {
            base.OnAfterShow();
            var callback = fadeInCompleted;
            fadeInCompleted = null;
            callback?.Invoke();
        }

        protected override void OnAfterHide()
        {
            base.OnAfterHide();
            var callback = fadeOutCompleted;
            fadeOutCompleted = null;
            callback?.Invoke();
        }

        protected override void SetInteraction(bool enabled)
        {
            base.SetInteraction(enabled);
            // Chặn click xuyên qua màn che cho đến khi màn che ẩn hoàn toàn.
            CanvasGroup.blocksRaycasts = State != UIState.Hidden;
        }

        protected override void OnDestroy()
        {
            ++requestVersion;
            if (pendingAction != null) StopCoroutine(pendingAction);
            pendingAction = null;
            fadeInCompleted = null;
            fadeOutCompleted = null;
            base.OnDestroy();
        }
    }
}

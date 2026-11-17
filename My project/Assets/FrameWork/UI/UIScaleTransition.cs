#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using UnityEngine;

namespace FrameWork
{
    /// <summary>Gắn cùng UIView/UIPopup và chọn trong ô Transition để dùng UIScaleMotion.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIScaleMotion))]
    public sealed class UIScaleTransition : UITransition
    {
        private UIScaleMotion motion;
        public UIScaleMotion Motion => motion != null ? motion : (motion = GetComponent<UIScaleMotion>());

#if PRIME_TWEEN
        public override Tween PlayShow(UIView view)
#else
        public override IEnumerator PlayShow(UIView view)
#endif
        {
            if (view.CanvasGroup != null && !Motion.FadesCanvasGroup(view.CanvasGroup)) view.CanvasGroup.alpha = 1f;
            return Motion.PlayForView(view, true);
        }
#if PRIME_TWEEN
        public override Tween PlayHide(UIView view) => Motion.PlayForView(view, false);
#else
        public override IEnumerator PlayHide(UIView view) => Motion.PlayForView(view, false);
#endif

        public override void SnapShown(UIView view)
        {
            Motion.Bind(view);
            Motion.Snap(true);
            if (view.CanvasGroup != null && !Motion.FadesCanvasGroup(view.CanvasGroup)) view.CanvasGroup.alpha = 1f;
        }

        public override void SnapHidden(UIView view)
        {
            Motion.Bind(view);
            Motion.Snap(false);
            if (view.CanvasGroup != null) view.CanvasGroup.alpha = 0f;
        }

        public override void Stop(UIView view)
        {
            var current = Motion;
            if (current != null) current.Cancel();
        }
    }
}

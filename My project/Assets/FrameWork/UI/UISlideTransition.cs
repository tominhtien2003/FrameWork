#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using UnityEngine;

namespace FrameWork
{
    /// <summary>Kết nối hiệu ứng UISlideMotion với vòng đời hiện, ẩn và hủy hiệu ứng của UIView/UIPopup.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UISlideMotion))]
    public sealed class UISlideTransition : UITransition
    {
        private UISlideMotion motion;
        public UISlideMotion Motion => motion != null ? motion : (motion = GetComponent<UISlideMotion>());

#if PRIME_TWEEN
        public override Tween PlayShow(UIView view)
        {
            PrepareShow(view);
            return Motion.PlayForView(view, true);
        }
        public override Tween PlayHide(UIView view) => Motion.PlayForView(view, false);
#else
        public override IEnumerator PlayShow(UIView view)
        {
            PrepareShow(view);
            return Motion.PlayForView(view, true);
        }
        public override IEnumerator PlayHide(UIView view) => Motion.PlayForView(view, false);
#endif

        public override void SnapShown(UIView view)
        {
            Motion.Bind(view);
            Motion.Snap(true);
            if (view.CanvasGroup != null && !UsesViewFade(view)) view.CanvasGroup.alpha = 1f;
        }

        public override void SnapHidden(UIView view)
        {
            Motion.Bind(view);
            Motion.Snap(false);
            if (view.CanvasGroup != null) view.CanvasGroup.alpha = 0f;
        }

        // UIView vẫn quản lý độ hiển thị của đối tượng gốc, kể cả khi chỉ đối tượng con chạy hiệu ứng.
        private bool UsesViewFade(UIView view) => Motion.FadesCanvasGroup(view.CanvasGroup);

        private void PrepareShow(UIView view)
        {
            if (view.CanvasGroup != null && !UsesViewFade(view)) view.CanvasGroup.alpha = 1f;
        }

        public override void Stop(UIView view) => Motion.Cancel();
    }
}

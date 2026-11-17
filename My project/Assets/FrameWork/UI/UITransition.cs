#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using UnityEngine;

namespace FrameWork
{
    public abstract class UITransition : MonoBehaviour
    {
        /// <summary>Dừng hiệu ứng do transition quản lý khi UIView hủy lệnh hoặc đổi chiều hiện/ẩn.</summary>
        public virtual void Stop(UIView view) { }

#if PRIME_TWEEN
        public abstract Tween PlayShow(UIView view);
        public abstract Tween PlayHide(UIView view);
#else
        public abstract IEnumerator PlayShow(UIView view);
        public abstract IEnumerator PlayHide(UIView view);
#endif
        public virtual void SnapShown(UIView view)
        {
            if (view.CanvasGroup != null)
            {
                view.CanvasGroup.alpha = 1f;
            }
        }
        public virtual void SnapHidden(UIView view)
        {
            if (view.CanvasGroup != null)
            {
                view.CanvasGroup.alpha = 0f;
            }
        }
    }
}

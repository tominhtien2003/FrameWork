using System;
#if PRIME_TWEEN
using PrimeTween;
#else
using System.Collections;
#endif
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UIView : MonoBehaviour
    {
        #region Inspector Fields & Variables
        [Header("References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UITransition transition;
        
        [Tooltip("Nếu bật, view sẽ hiển thị ngay khi khởi tạo mà không cần gọi Show().")]
        [SerializeField] private bool visibleOnInitialize;

        [Tooltip("Tắt GameObject sau khi Hide hoàn tất để giảm Update/Layout/Raycast không cần thiết.")]
        [SerializeField] private bool deactivateGameObjectWhenHidden = true;

#if PRIME_TWEEN
        // Dùng lại hàm xử lý tĩnh thay vì tạo hàm ẩn danh giữ tham chiếu mỗi lần mở/đóng.
        private static readonly Action<UIView> ShowCompletedCallback = HandleShowTweenCompleted;
        private static readonly Action<UIView> HideCompletedCallback = HandleHideTweenCompleted;

        // Giữ hiệu ứng đang chạy để có thể dừng khi người dùng đổi lệnh mở/đóng.
        private Tween activeTween;
#else
        private Coroutine activeCoroutine;
#endif

        private bool initialized;
        private bool destroying;
        // Mỗi lệnh mở/đóng mới tăng số này. Lệnh cũ phải dừng nếu hàm của lớp con đã phát lệnh mới.
        private uint operationVersion;
        #endregion

        #region Properties & Events
        public CanvasGroup CanvasGroup => canvasGroup;
        public UITransition Transition => transition;

        public UIState State { get; private set; } = UIState.Hidden;

        public bool IsInitialized => initialized;
        
        public bool IsVisible => State == UIState.Showing || State == UIState.Visible;
        public bool IsTransitioning => State == UIState.Showing || State == UIState.Hiding;
        
        public UIManager Manager { get; private set; }
        
        // Phát sau khi Show hoàn tất.
        public event Action<UIView> Shown;
        // Phát sau khi Hide hoàn tất.
        public event Action<UIView> Hidden;
        #endregion

        #region Initialization & UIManager Binding

        internal void Attach(UIManager manager)
        {
            Manager = manager;
            Initialize();
        }
        
        internal void Detach()
        {
            Manager = null;
        }
        
        private void Initialize()
        {
            if (initialized || destroying) return;

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (transition == null) transition = GetComponent<UITransition>();
            
            initialized = true;

            if (visibleOnInitialize)
            {
                if (!gameObject.activeSelf) gameObject.SetActive(true);

                State = UIState.Visible;
                ApplyShownVisuals();
                SetInteraction(true);
            }
            else
            {
                State = UIState.Hidden;
                ApplyHiddenVisuals();
                SetInteraction(false);

                if (deactivateGameObjectWhenHidden && gameObject.activeSelf) gameObject.SetActive(false);
            }
            OnInitialize();
        }
        
        protected virtual void OnDestroy()
        {
            destroying = true;
            StopTransition();

            UIManager owner = Manager;
            Manager = null;

            if (owner != null) owner.Unregister(this);

            Shown = null;
            Hidden = null;
        }
        #endregion

        #region Public API (Show & Hide)
        public bool Show(bool immediately = false)
        {
            if (destroying) return false;

            if (State == UIState.Visible) return false;
            
            if (State == UIState.Showing)
            {
                if (!immediately) return false;

                StopTransition();
                CompleteShow();
                return true;
            }

            StopTransition();

            uint version = ++operationVersion;
            State = UIState.Showing;
            // SetActive có thể gọi OnEnable của lớp con, và OnEnable có thể đổi lệnh mở/đóng.
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (destroying || operationVersion != version || State != UIState.Showing) return true;
            SetInteraction(false);

            OnBeforeShow();
            // Lớp con có thể đã gọi Hide hoặc một lệnh Show mới; không cho lệnh cũ ghi đè kết quả đó.
            // Tránh trường hợp gọi Hide trong OnBeforeShow, sau đó gọi Show mới, thì lệnh Show cũ vẫn ghi đè lệnh Show mới.
            if (destroying || operationVersion != version || State != UIState.Showing) return true;

            PlayTransition(true, immediately);

            return true;
        }
        
        public bool Hide(bool immediately = false)
        {
            if (destroying) return false;

            if (State == UIState.Hidden) return false;
            
            if (State == UIState.Hiding)
            {
                if (!immediately) return false;

                StopTransition();
                CompleteHide();
                return true;
            }

            StopTransition();

            uint version = ++operationVersion;
            State = UIState.Hiding;
            SetInteraction(false);

            OnBeforeHide();
            // Nếu lớp con vừa mở lại màn hình, hủy phần còn lại của lệnh đóng cũ.
            if (destroying || operationVersion != version || State != UIState.Hiding) return true;

            PlayTransition(false, immediately);

            return true;
        }
        #endregion

        #region Virtual Lifecycle Hooks
        protected virtual void OnInitialize() { }
        
        protected virtual void OnBeforeShow() { }
        
        protected virtual void OnAfterShow() { }
        
        protected virtual void OnBeforeHide() { }
        
        protected virtual void OnAfterHide() { }
        #endregion

        #region Transition & State Visuals
        private void PlayTransition(bool show, bool immediately)
        {
            if (!immediately && transition != null && isActiveAndEnabled)
            {
#if PRIME_TWEEN
                activeTween = show ? transition.PlayShow(this) : transition.PlayHide(this);
                if (activeTween.isAlive)
                {
                    // Truyền đối tượng và hàm tĩnh để không phải tạo hàm ẩn danh giữ "this".
                    activeTween = activeTween.OnComplete(this, show ? ShowCompletedCallback : HideCompletedCallback);
                    return;
                }
#else
                uint version = operationVersion;
                IEnumerator routine = show ? transition.PlayShow(this) : transition.PlayHide(this);
                if (routine != null)
                {
                    Coroutine coroutine = StartCoroutine(RunTransition(routine, show, version));
                    if (operationVersion == version && IsTransitioning) activeCoroutine = coroutine;
                    return;
                }
#endif
            }

            if (show) CompleteShow();
            else CompleteHide();
        }

#if PRIME_TWEEN
        private static void HandleShowTweenCompleted(UIView view)
        {
            if (view == null || view.destroying) return;

            view.activeTween = default;
            if (view.State == UIState.Showing) view.CompleteShow();
        }

        private static void HandleHideTweenCompleted(UIView view)
        {
            if (view == null || view.destroying) return;

            view.activeTween = default;
            if (view.State == UIState.Hiding) view.CompleteHide();
        }
#else
        private IEnumerator RunTransition(IEnumerator routine, bool show, uint version)
        {
            yield return routine;
            if (destroying || operationVersion != version) yield break;

            activeCoroutine = null;
            if (show && State == UIState.Showing) CompleteShow();
            else if (!show && State == UIState.Hiding) CompleteHide();
        }
#endif

        private void CompleteShow()
        {
            uint version = operationVersion;
            State = UIState.Visible;
            ApplyShownVisuals();
            SetInteraction(true);

            OnAfterShow();

            // Không phát Shown cho lệnh cũ nếu OnAfterShow vừa đóng hoặc mở lại màn hình.
            if (!destroying && operationVersion == version && State == UIState.Visible) Shown?.Invoke(this);
        }

        private void CompleteHide()
        {
            uint version = operationVersion;
            State = UIState.Hidden;
            ApplyHiddenVisuals();
            SetInteraction(false);

            OnAfterHide();

            // Lớp con có thể mở lại màn hình trong OnAfterHide; khi đó không tắt GameObject nữa.
            if (destroying || operationVersion != version || State != UIState.Hidden) return;

            if (deactivateGameObjectWhenHidden && gameObject.activeSelf) gameObject.SetActive(false);

            if (!destroying && operationVersion == version && State == UIState.Hidden) Hidden?.Invoke(this);
        }

        private void StopTransition()
        {
            if (transition != null) transition.Stop(this);
#if PRIME_TWEEN
            if (activeTween.isAlive) activeTween.Stop();
            activeTween = default;
#else
            if (activeCoroutine != null) StopCoroutine(activeCoroutine);
            activeCoroutine = null;
#endif
        }

        private void ApplyShownVisuals()
        {
            if (transition != null) 
            {
                transition.SnapShown(this); 
                return;
            }
            canvasGroup.alpha = 1f;
        }

        private void ApplyHiddenVisuals()
        {
            if (transition != null)
            {
                transition.SnapHidden(this); 
                return;
            }
            canvasGroup.alpha = 0f;
        }

        protected virtual void SetInteraction(bool enabled)
        {
            canvasGroup.interactable = enabled;
            canvasGroup.blocksRaycasts = enabled;
        }
        #endregion

        #region Editor Validation
#if UNITY_EDITOR
        private void Reset()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            transition = GetComponent<UITransition>();
        }

        private void OnValidate()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (transition == null) transition = GetComponent<UITransition>();
        }
#endif
        #endregion
    }
}

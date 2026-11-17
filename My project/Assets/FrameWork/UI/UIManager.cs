using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; protected set; }
        
        [Header("Registration")]
        [SerializeField] private List<UIView> views = new List<UIView>(32);

        [Tooltip("Tự tìm mọi UIView con, kể cả GameObject đang inactive.")]
        [SerializeField] private bool collectChildrenOnInitialize = false;

        [SerializeField] private bool initializeOnAwake = false;
    
        [SerializeField] private bool dontDestroy = false;
        
        private readonly Dictionary<Type, UIView> registry = new Dictionary<Type, UIView>(32);

        // Các popup đang mở, bao gồm cả popup đang Showing/Visible/Hiding; phần tử cuối cùng là popup trên cùng.
        private readonly List<UIPopup> openPopups = new List<UIPopup>(8);

        // Các popup đang chờ mở theo thứ tự Queue; phần tử đầu tiên là popup sắp mở tiếp theo.
        private readonly List<PopupRequest> popupQueue = new List<PopupRequest>(8);

        // Chỉ số đọc trong popupQueue; các phần tử trước chỉ số này đã được xử lý và có thể bị bỏ qua.
        private int popupQueueReadIndex;

        // Popup Replace sẽ mở sau khi toàn bộ popup cũ đã Hidden.
        private UIPopup pendingReplacement;
        private bool pendingReplacementImmediately;
        // Lớn hơn 0 nghĩa là đang đóng nhiều popup: chưa được mở popup tiếp theo giữa chừng.
        private int popupFlowSuspension;

        // Lưu cả tùy chọn mở tức thì để popup chờ vẫn mở đúng cách khi đến lượt.
        private readonly struct PopupRequest
        {
            public readonly UIPopup Popup;
            public readonly bool Immediately;

            public PopupRequest(UIPopup popup, bool immediately)
            {
                Popup = popup;
                Immediately = immediately;
            }
        }

        private bool initialized;
        private bool initializing;
        private bool shuttingDown;
        
        public IReadOnlyList<UIView> Views => views;
        public bool IsInitialized => initialized;

        /// <summary>
        /// Popup trên cùng, bao gồm cả popup đang Showing/Hiding.
        /// </summary>
        public UIPopup CurrentPopup
        {
            get
            {
                ClearOpenPopups();
                int count = openPopups.Count;
                return count > 0 ? openPopups[count - 1] : null;
            }
        }
        #region Lifecycle & Initialization
        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (dontDestroy) DontDestroyOnLoad(gameObject);

            if (initializeOnAwake) Initialize();
        }
        
        public void Initialize()
        {
            if (initialized || initializing || shuttingDown) return;

            initializing = true;

            try
            {
                if (collectChildrenOnInitialize) CollectChildViews();

                registry.Clear();
                openPopups.Clear();
                ClearPopupQueue();
                pendingReplacement = null;
            
                for (int i = 0; i < views.Count; i++)
                {
                    TryAddRegistryEntry(views[i]);
                }
                
                CachePopupCapacity();
            
                for (int i = 0; i < views.Count; i++)
                {
                    UIView view = views[i];

                    if (view == null) continue;

                    AttachRegisteredView(view);
                }

                initialized = true;
            }
            finally
            {
                initializing = false;
            }
        }
        
        [FrameWork.Button]
        public void CollectChildViews()
        {
            views.Clear();

            GetComponentsInChildren(includeInactive: true, result: views);
        }

        protected virtual void OnDestroy()
        {
            Release();
        }
        
        protected virtual void Release()
        {
            shuttingDown = true;

            for (int i = 0; i < views.Count; i++)
            {
                UIView view = views[i];

                if (view == null) continue;

                view.Hidden -= HandleViewHidden;
                view.Detach();
            }

            registry.Clear();
            openPopups.Clear();
            ClearPopupQueue();
            pendingReplacement = null;

            if (Instance == this) Instance = null;
        }
        #endregion

        #region Configuration
        private bool TryAddRegistryEntry(UIView view)
        {
            if (view == null) return false;
            
            Type type = view.GetType();
            if (registry.TryGetValue(type, out UIView registeredView))
            {
                if (ReferenceEquals(registeredView, view)) return true;
                
                return false;
            }

            registry.Add(type, view);
            
            return true;
        }
        
        private void AttachRegisteredView(UIView view)
        {
            view.Attach(this);
            
            view.Hidden -= HandleViewHidden;
            view.Hidden += HandleViewHidden;

            if (view is UIPopup popup && popup.IsVisible)
            {
                AddOpenPopupIfNeeded(popup);
                RefreshPopupSorting();
            }
        }
        
        public bool Unregister(UIView view)
        {
            if (ReferenceEquals(view, null)) return false;

            Type type = view.GetType();

            if (!registry.TryGetValue(type, out UIView registeredView) || registeredView != view) return false;

            registry.Remove(type);
            views.Remove(view);

            view.Hidden -= HandleViewHidden;
            view.Detach();

            if (view is UIPopup popup)
            {
                openPopups.Remove(popup);
                RefreshPopupSorting();
                CancelQueuedPopup(popup);

                if (pendingReplacement == popup) pendingReplacement = null;

                if (!shuttingDown) ContinuePopupFlow();
            }

            return true;
        }
        #endregion

        #region API
        public bool TryGet<T>(out T view) where T : UIView
        {
            Type type = typeof(T);

            if (registry.TryGetValue(type, out UIView registeredView))
            {
                if (registeredView != null)
                {
                    view = (T)registeredView;
                    return true;
                }
                // Nếu view đã bị hủy, xóa khỏi registry
                registry.Remove(type);
            }

            view = null;
            return false;
        }
        
        public T Get<T>() where T : UIView
        {
            if (TryGet(out T view)) return view;

            return null;
        }
        public bool Show<T>(PopupOpenMode mode = PopupOpenMode.Queue, bool immediately = false) where T : UIView
        {
            if (!TryGet(out T view))
            {
                return false;
            }

            return Show(view, mode, immediately);
        }
        
        public bool Show(UIView view, PopupOpenMode mode = PopupOpenMode.Queue, bool immediately = false)
        {
            if (view == null) return false;

            Type type = view.GetType();

            if (registry.TryGetValue(type, out UIView registeredView))
            {
                if (!ReferenceEquals(registeredView, view))
                {
                    return false;
                }
            }

            if (view is UIPopup popup) return ShowPopup(popup, mode, immediately);

            return view.Show(immediately);
        }

        public bool Hide<T>(bool immediately = false) where T : UIView
        {
            if (!TryGet(out T view)) return false;
            return Hide(view, immediately);
        }

        public bool Hide(UIView view, bool immediately = false)
        {
            if (view == null) return false;

            bool canceledScheduledOpen = false;

            // Nếu popup đang chờ mở, hủy nó để không mở lại sau khi đã gọi Hide.
            if (view is UIPopup popup)
            {
                canceledScheduledOpen = CancelQueuedPopup(popup);

                if (ReferenceEquals(pendingReplacement, popup))
                {
                    pendingReplacement = null;
                    canceledScheduledOpen = true;
                }
            }

            bool hideStarted = view.Hide(immediately);
            return hideStarted || canceledScheduledOpen;
        }
        #endregion

        #region Popup Open Modes
        private bool ShowPopup(UIPopup popup, PopupOpenMode mode, bool immediately)
        {
            ClearOpenPopups();

            switch (mode)
            {
                case PopupOpenMode.Queue:
                    return ShowPopupQueued(popup, immediately);
                case PopupOpenMode.Replace:
                    return ShowPopupReplacing(popup, immediately);
                case PopupOpenMode.Overlay:
                    return ShowPopupOverlay(popup, immediately);
                default:
                    return false;
            }
        }

        private bool ShowPopupQueued(UIPopup popup, bool immediately)
        {
            if (popup.IsVisible) return false;
            
            //Nếu popup đang đóng nhưng vẫn còn trong danh sách mở, mở lại nó ngay lập tức.(Đang đóng tức là đang trong openPopups, không phải đang chờ hàng đợi)
            if (popup.State == UIState.Hiding && openPopups.Contains(popup))
            {
                return OpenPopup(popup, immediately);
            }

            //Nếu popup này đã là Replace đang chờ, không cần thêm vào hàng chờ nữa.
            if (pendingReplacement == popup) return true;
    
            // Xóa popup khỏi hàng chờ nếu nó đã được yêu cầu mở trước đó, để tránh mở trùng lặp.
            CancelQueuedPopup(popup);

            // Nếu còn popup đang mở hoặc đang chờ Replace, thêm popup này vào hàng chờ.
            if (openPopups.Count > 0 || pendingReplacement != null)
            {
                EnqueuePopup(popup, immediately);
                return true;
            }

            return OpenPopup(popup, immediately);
        }

        private bool ShowPopupReplacing(UIPopup popup, bool immediately)
        {
            // Replace sẽ mở popup đích ngay sau khi tất cả popup khác đã Hidden; nếu popup đích đang mở, chỉ cần đóng các popup khác.
            ClearPopupQueue();
            pendingReplacement = null;

            bool targetAlreadyActive = popup.State == UIState.Showing || popup.State == UIState.Visible || popup.State == UIState.Hiding;
            bool changed = false;

            // Nếu popup đích đang mở, đưa nó lên trên và chỉ đóng các popup khác; nếu popup đích đang đóng, mở lại nó ngay lập tức.
            if (targetAlreadyActive)
            {
                // Popup đích đã mở: đưa nó lên trên và chỉ đóng những popup khác.
                openPopups.Remove(popup);
                AddOpenPopupIfNeeded(popup);
                popup.transform.SetAsLastSibling();

                // Nếu popup đang đóng, mở lại nó ngay lập tức.
                if (popup.State == UIState.Hiding) changed |= OpenPopup(popup, immediately);// Phép or

                // Đóng các popup khác, kể cả popup đang mở và đang đóng; không chờ hiệu ứng đóng.
                for (int i = openPopups.Count - 1; i >= 0; i--)
                {
                    //Tránh trường hợp Hide(bên trong gọi Hide tiếp) làm thay đổi openPopups.Count, nên kiểm tra chỉ số i trước khi truy cập phần tử.
                    if (i >= openPopups.Count) continue;
                    UIPopup current = openPopups[i];
                    if (current != null && current != popup) changed |= current.Hide(immediately);
                }

                return changed;
            }

            pendingReplacement = popup;
            pendingReplacementImmediately = immediately;

            // Nếu popup đích đang Hidden, đóng các popup khác ngay lập tức; khi tất cả đã Hidden, popup đích sẽ được mở.
            popupFlowSuspension++;
            try
            {
                // Hide(true) phát Hidden ngay trong lời gọi này và làm danh sách thay đổi.
                // Tạm chặn mở popup tiếp theo cho đến khi đã yêu cầu đóng hết popup cũ.
                for (int i = openPopups.Count - 1; i >= 0; i--)
                {
                    UIPopup current = openPopups[i];
                    if (current != null) current.Hide(immediately);
                }
            }
            finally
            {
                popupFlowSuspension--;
            }

            ContinuePopupFlow();
            // true nghĩa là yêu cầu thay thế đã được nhận, kể cả khi còn chờ hiệu ứng đóng.
            return true;
        }

        private bool ShowPopupOverlay(UIPopup popup, bool immediately)
        {
            // Overlay mở ngay trên các popup hiện tại, không chờ chúng đóng.
            if (popup.IsVisible) return false;

            // Nếu popup đang chờ mở trong hàng chờ, hủy nó để không mở lại sau khi đã gọi Show.
            CancelQueuedPopup(popup);
            
            // Nếu popup đang chờ thay thế, hủy nó để không thay thế sau khi đã gọi Show.
            if (ReferenceEquals(pendingReplacement, popup)) pendingReplacement = null;

            return OpenPopup(popup, immediately);
        }

        #endregion

        #region Popup Stack & Flow
        private bool OpenPopup(UIPopup popup, bool immediately)
        {
            openPopups.Remove(popup);
            AddOpenPopupIfNeeded(popup);
            // Thứ tự các đối tượng cùng cha quyết định thứ tự vẽ popup trong cùng lớp Canvas.
            popup.transform.SetAsLastSibling();
            bool started = popup.Show(immediately);

            if (!started && popup.State == UIState.Hidden) openPopups.Remove(popup);

            return started;
        }

        // Thêm popup vào danh sách mở nếu chưa có; không mở popup ngay lập tức.
        private void AddOpenPopupIfNeeded(UIPopup popup)
        {
            if (!openPopups.Contains(popup)) openPopups.Add(popup);
        }
        
        internal void RefreshPopupSorting()
        {
            // Sắp xếp theo danh sách mở; popup cuối nằm trên cùng khi các popup có chung cha.
            for (int i = 0; i < openPopups.Count; i++)
            {
                var popup = openPopups[i];
                popup?.transform.SetAsLastSibling();
            }
        }

        private void HandleViewHidden(UIView view)
        {
            if (shuttingDown || !(view is UIPopup popup)) return;

            if (popup.State != UIState.Hidden) return;

            openPopups.Remove(popup);
            ContinuePopupFlow();
        }
        
        // Tiếp tục mở popup tiếp theo trong hàng chờ hoặc popup Replace đang chờ, nếu không còn popup đang mở.
        private void ContinuePopupFlow()
        {
            if (shuttingDown || popupFlowSuspension > 0) return;

            // Xóa các popup không còn hợp lệ khỏi danh sách mở; nếu còn popup đang mở, không mở popup tiếp theo.
            ClearOpenPopups();
            if (openPopups.Count > 0) return;

            // Ưu tiên mở popup đang chờ Replace; nếu không có, mở popup tiếp theo trong hàng chờ.
            //While là nếu trong lúc mở popup đang chờ Replace, có thể có popup khác cũng đang chờ Replace, thì tiếp tục mở popup Replace tiếp theo.
            while (pendingReplacement != null)
            {
                UIPopup replacement = pendingReplacement;
                bool immediately = pendingReplacementImmediately;
                pendingReplacement = null;

                if (!replacement) continue;

                if (OpenPopup(replacement, immediately) || replacement.IsVisible) return;
            }

            // Nếu không còn popup đang mở và không có Replace đang chờ, mở popup tiếp theo trong hàng chờ.
            while (TryDequeuePopup(out PopupRequest request))
            {
                UIPopup next = request.Popup;
                if (next == null) continue;

                if (next.State != UIState.Hidden && next.State != UIState.Hiding) continue;

                if (OpenPopup(next, request.Immediately) || next.IsVisible) return;
            }
        }

        private void ClearOpenPopups()
        {
            // Tên hàm là Clear nhưng chỉ lọc phần tử không còn hợp lệ, không đóng các popup còn lại.
            for (int i = openPopups.Count - 1; i >= 0; i--)
            {
                UIPopup popup = openPopups[i];
                if (popup == null || popup.State == UIState.Hidden) openPopups.RemoveAt(i);
            }
        }
        #endregion

        #region Popup Queue
        private void EnqueuePopup(UIPopup popup, bool immediately)
        {
            if (IsPopupQueued(popup)) return;
            popupQueue.Add(new PopupRequest(popup, immediately));
        }

        // Lấy popup tiếp theo trong hàng chờ; bỏ qua các phần tử đã bị hủy.
        private bool TryDequeuePopup(out PopupRequest request)
        {
            while (popupQueueReadIndex < popupQueue.Count)
            {
                request = popupQueue[popupQueueReadIndex];
                // Bỏ tham chiếu đã đọc để hàng chờ không giữ đối tượng lâu hơn cần thiết.
                popupQueue[popupQueueReadIndex] = default;
                popupQueueReadIndex++;

                if (request.Popup != null)
                {
                    ClearQueueIfFullyRead();
                    return true;
                }
            }

            request = default;
            ClearQueueIfFullyRead();
            return false;
        }
        
        // Hủy popup đang chờ mở trong hàng chờ; trả về true nếu có popup bị hủy.
        private bool CancelQueuedPopup(UIPopup popup)
        {
            bool removed = false;
            for (int i = popupQueueReadIndex; i < popupQueue.Count; i++)
            {
                if (popupQueue[i].Popup == popup)
                {
                    // Đánh dấu ô đã hủy thay vì xóa giữa danh sách; thứ tự những popup khác được giữ nguyên.
                    popupQueue[i] = default;
                    removed = true;
                }
            }

            SkipCanceledQueueEntries();
            return removed;
        }

        private bool IsPopupQueued(UIPopup popup)
        {
            for (int i = popupQueueReadIndex; i < popupQueue.Count; i++)
            {
                if (popupQueue[i].Popup == popup) return true;
            }
            return false;
        }
        
        // Bỏ qua các phần tử đã bị hủy trong hàng chờ để chỉ số đọc luôn trỏ đến phần tử hợp lệ tiếp theo.
        private void SkipCanceledQueueEntries()
        {
            while (popupQueueReadIndex < popupQueue.Count && popupQueue[popupQueueReadIndex].Popup == null)
            {
                popupQueueReadIndex++;
            }
            ClearQueueIfFullyRead();
        }
        // Khi đã đọc hết hàng chờ, dọn sạch danh sách để không giữ tham chiếu đến các popup đã bị hủy.
        private void ClearQueueIfFullyRead()
        {
            // Chỉ dọn toàn bộ khi đã đọc hết để chỉ số đọc luôn khớp các phần tử còn chờ.
            if (popupQueueReadIndex < popupQueue.Count) return;
            popupQueue.Clear();
            popupQueueReadIndex = 0;
        }

        private void ClearPopupQueue()
        {
            popupQueue.Clear();
            popupQueueReadIndex = 0;
        }

        #endregion
        
        private void CachePopupCapacity()
        {
            int popupCount = 0;
            for (int i = 0; i < views.Count; i++)
            {
                UIView view = views[i];
                if (!(view is UIPopup)) continue;

                Type type = view.GetType();
                if (registry.TryGetValue(type, out UIView registeredView) && ReferenceEquals(registeredView, view)) popupCount++;
            }

            if (openPopups.Capacity < popupCount) openPopups.Capacity = popupCount;
            if (popupQueue.Capacity < popupCount) popupQueue.Capacity = popupCount;
        }
    }
}

using System;
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FloatingTextManager : MonoBehaviour
    {
        [Tooltip("Prefab chữ chứa TextMeshProUGUI và FloatingTextView, dùng để tạo các instance trong pool.")]
        [SerializeField] private FloatingTextView prefab;
        
        [Tooltip("Capacity cố định của pool. Nếu pool đầy thì chữ mới sẽ bị bỏ qua.")]
        [SerializeField, Min(1)] private int capacity = 32;

        [Tooltip("Thời gian hiển thị của mỗi chữ, tính bằng giây. Hết thời gian, chữ tự trả về pool.")]
        [SerializeField, Min(0.01f)] private float duration = 0.8f;

        [Tooltip("Tổng quãng đường và hướng bay theo đơn vị UI. X dương: sang phải; Y dương: lên trên. Ví dụ (0, 80) bay lên 80 đơn vị.")]
        [SerializeField] private Vector2 movement = new Vector2(0f, 80f);

        [Tooltip("Tỷ lệ thời gian sống đã trôi qua trước khi chữ bắt đầu mờ. Ví dụ 0.3: giữ nguyên độ rõ trong 30% đầu, rồi mờ dần đến hết thời gian.")]
        [SerializeField, Range(0f, 0.99f)] private float fadeStart = 0.3f;
        
        [Tooltip("Bật: hiệu ứng vẫn chạy khi Time.timeScale = 0. Tắt: hiệu ứng chạy theo thời gian của game.")]
        [SerializeField] private bool useUnscaledTime = true;

        private ComponentPool<FloatingTextView> pool;
        private RectTransform container;
        private Canvas canvas;
        // Giữ lại delegate để không tạo callback mới trong mỗi lần Update.
        private Action<FloatingTextView> advance;
        private float frameDelta;

        /// <summary>Số chữ đang được lấy ra sử dụng từ pool.</summary>
        public int ActiveCount => pool != null ? pool.CountActive : 0;
        /// <summary>Sức chứa cố định của pool; trước khi khởi tạo thì trả về giá trị cấu hình.</summary>
        public int Capacity => pool != null ? pool.Capacity : Mathf.Max(1, capacity);

        private void Awake() => Initialize();
        
        public bool Initialize()
        {
            if (pool != null) return true;
            if (prefab == null)
            {
#if UNITY_EDITOR
                Debug.LogError("Thiếu Prefab.", this);
                
#endif
                return false;
            }

            container = (RectTransform)transform;
            RefreshCanvas();
            advance = AdvanceView;
            int size = Mathf.Max(1, capacity);
          
            pool = new ComponentPool<FloatingTextView>(prefab, container, size, size);
            return true;
        }

        private void OnTransformParentChanged() => RefreshCanvas();
        private void OnCanvasHierarchyChanged() => RefreshCanvas();

        private void RefreshCanvas()
        {
            // Lưu Canvas gốc để xác định camera chuyển đổi tọa độ, không tìm lại mỗi frame.
            // Tìm cả Canvas đang tắt để Initialize vẫn dùng được trong màn loading.
            Canvas parentCanvas = GetComponentInParent<Canvas>(true);
            canvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
        }
        /// <summary>
        /// Hiện chữ tại tọa độ local của manager, lấy pivot của manager làm gốc.
        /// color = null, fontSize = 0 và size = null dùng mặc định của prefab.
        /// size là kích thước khung (rộng, cao) theo đơn vị UI. scale là hệ số phóng đồng đều.
        /// Trả false nếu manager đang tắt, nội dung rỗng, thiếu prefab hoặc pool đã đầy.
        /// </summary>
        public bool ShowLocal(string content, Vector2 position, Color? color = null, int fontSize = 0,
            Vector2? size = null, float scale = 1f)
        {
            if (!isActiveAndEnabled || string.IsNullOrEmpty(content)) return false;
            // Lấy chữ rảnh từ pool; không Instantiate trực tiếp ở đây.
            if (!Initialize() || !pool.TryGet(out FloatingTextView view)) return false;
            view.Play(content, position, color, fontSize, movement,
                Mathf.Max(0.01f, duration), Mathf.Clamp(fadeStart, 0f, 0.99f), size, scale);
            return true;
        }
        
        /// <summary>
        /// Hiện chữ tại tọa độ màn hình tính bằng pixel, ví dụ vị trí chuột hoặc điểm chạm.
        /// Hàm chuyển tọa độ màn hình về tọa độ local trước khi gọi ShowLocal.
        /// </summary>
        public bool ShowScreen(string content, Vector2 screenPosition, Color? color = null, int fontSize = 0,
            Vector2? size = null, float scale = 1f)
        {
            if (!isActiveAndEnabled || !Initialize() || canvas == null || !canvas.isActiveAndEnabled || RewardFlyManager.FindCanvas(transform) == null) return false;
            // Canvas Overlay không cần camera; các chế độ còn lại dùng World Camera của Canvas.
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && uiCamera == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                container, screenPosition, uiCamera, out Vector2 position)) return false;
            return ShowLocal(content, position, color, fontSize, size, scale);
        }
        
        /// <summary>
        /// Hiện chữ từ vị trí trong thế giới game, dùng camera gameplay để chiếu ra màn hình.
        /// Chỉ lấy vị trí tại lúc gọi; chữ không bám theo vật thể hoặc camera sau đó.
        /// </summary>
        public bool ShowWorld(string content, Vector3 worldPosition, Camera worldCamera, Color? color = null, int fontSize = 0,
            Vector2? size = null, float scale = 1f)
        {
            if (worldCamera == null) return false;
            Vector3 screen = worldCamera.WorldToScreenPoint(worldPosition);
            // Không hiện chữ nếu vị trí nằm phía sau camera.
            if (screen.z <= 0f) return false;
            return ShowScreen(content, screen, color, fontSize, size, scale);
        }

        private void Update()
        {
            // Không duyệt pool khi không có chữ đang dùng.
            if (pool == null || pool.CountActive == 0) return;
            frameDelta = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            // Một vòng cập nhật chung, mỗi chữ không cần Update hoặc coroutine riêng.
            pool.ForEachActive(advance);
        }

        private void AdvanceView(FloatingTextView view) => view.Advance(frameDelta);
        
        /// <summary>Ngắt toàn bộ hiệu ứng và trả các chữ đang dùng về pool.</summary>
        public void Clear() => pool?.ReturnAll();

        // Tắt manager thì dọn chữ ngay, tránh hiệu ứng cũ xuất hiện lại khi bật manager.
        private void OnDisable() => Clear();
    }
}

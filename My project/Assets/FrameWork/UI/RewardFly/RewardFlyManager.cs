using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    /// <summary>
    /// Lấy icon từ pool, cho bung ra rồi bay về một RectTransform trên UI.
    /// Chỉ hiển thị hiệu ứng; game tự trừ/cộng tiền và vật phẩm độc lập với animation.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class RewardFlyManager : MonoBehaviour
    {
        [Tooltip("Prefab chứa Image và RewardFlyView. Có thể để Sprite trên prefab trống rồi truyền sprite khi gọi Show.")]
        [SerializeField] private RewardFlyView prefab;
        [Tooltip("Số icon tạo sẵn và sức chứa cố định của pool. Khi đầy, giảm số icon mới; không mở rộng pool.")]
        [SerializeField, Min(1)] private int capacity = 64;
        [Tooltip("Số icon tối đa cho một lần gọi. Số icon chỉ minh họa, không phải số tiền được cộng.")]
        [SerializeField, Min(1)] private int maxIconsPerBurst = 16;
        [Tooltip("Kích thước icon theo đơn vị UI, chịu ảnh hưởng của CanvasScaler.")]
        [SerializeField] private Vector2 iconSize = new Vector2(48f, 48f);
        [Tooltip("Bán kính bung ngẫu nhiên quanh điểm xuất phát, tính theo đơn vị UI.")]
        [SerializeField, Min(0f)] private float scatterRadius = 60f;
        [Tooltip("Thời gian bung ra trước khi bay về đích, tính bằng giây. Đặt 0 để bỏ qua giai đoạn bung.")]
        [SerializeField, Min(0f)] private float scatterDuration = 0.15f;
        [Tooltip("Thời gian bay từ điểm bung về đích, tính bằng giây.")]
        [SerializeField, Min(0.01f)] private float flightDuration = 0.6f;
        [Tooltip("Độ trễ giữa hai icon liên tiếp, tính bằng giây. Đặt 0 để tất cả bay cùng lúc.")]
        [SerializeField, Min(0f)] private float stagger = 0.03f;
        [Tooltip("Độ cong đường bay theo trục Y của manager. Số dương cong lên, số âm cong xuống; 0 bay thẳng.")]
        [SerializeField] private float curveHeight = 80f;
        [Tooltip("Tỷ lệ kích thước còn lại khi đến đích. Ví dụ 0.25 nghĩa là còn 25% kích thước ban đầu.")]
        [SerializeField, Range(0f, 1f)] private float endScale = 0.25f;
        [Tooltip("Bật để hiệu ứng vẫn chạy khi Time.timeScale = 0; tắt để dùng thời gian của game.")]
        [SerializeField] private bool useUnscaledTime = true;

        private ComponentPool<RewardFlyView> pool;
        private RectTransform container;
        private Canvas canvas;
        private Sprite defaultSprite;
        private System.Random random;
        private Action<RewardFlyView> advance;
        private RectTransform[] arrivals;
        private int arrivalCount;
        private float frameDelta;
        private uint version;
        private Dictionary<RectTransform, Vector2?> targetPositions;
        private bool samplingTargets;

        /// <summary>
        /// Gọi một lần cho mỗi icon thật sự đến đích, sau khi icon đã trả về pool.
        /// Dùng để nảy icon ví/phát âm thanh; không dùng làm nơi duy nhất cấp thưởng.
        /// Hủy hiệu ứng hoặc tắt đích không phát sự kiện này.
        /// </summary>
        public event Action<RectTransform> IconArrived;

        public int ActiveCount => pool != null ? pool.CountActive : 0;
        public int Capacity => pool != null ? pool.Capacity : Mathf.Max(1, capacity);

        private void Awake() => Initialize();
        private void OnTransformParentChanged() => RefreshCanvas();
        private void OnCanvasHierarchyChanged() => RefreshCanvas();

        /// <summary>Tạo sẵn toàn bộ pool một lần. Có thể gọi trước khi bật UI trong màn loading.</summary>
        public bool Initialize()
        {
            if (pool != null) return true;
            if (prefab == null)
            {
                Debug.LogError("RewardFlyManager: chưa gán prefab icon.", this);
                return false;
            }

            container = (RectTransform)transform;
            RefreshCanvas();
            defaultSprite = prefab.GetComponent<Image>().sprite;
            random = new System.Random();
            advance = AdvanceView;
            int size = Mathf.Max(1, capacity);
            arrivals = new RectTransform[size];
            targetPositions = new Dictionary<RectTransform, Vector2?>(size);
            pool = new ComponentPool<RewardFlyView>(prefab, container, size, size);
            return true;
        }

        /// <summary>Cập nhật Canvas của manager và xóa vị trí đích đã lấy trong frame.</summary>
        public void RefreshCanvas()
        {
            targetPositions?.Clear();
            canvas = FindCanvas(transform);
        }

        internal static Canvas FindCanvas(Transform source)
        {
            Canvas root = null;
            for (var node = source; node != null; node = node.parent)
            {
                if (!node.TryGetComponent<Canvas>(out var current)) continue;
                if (!current.isActiveAndEnabled) return null;
                root = current;
            }
            return root;
        }

        /// <summary>
        /// Bay từ tâm một icon UI đến tâm icon đích, kể cả khi nằm trên các Canvas khác nhau.
        /// Chụp vị trí nguồn lúc gọi; UI nguồn có thể đóng ngay sau đó. Trả số icon thực sự được tạo.
        /// sprite = null dùng sprite của prefab; nếu cả hai trống thì trả 0, không hiện ô trắng.
        /// </summary>
        public int ShowUI(RectTransform source, RectTransform target, Sprite sprite = null, int count = 8,
            Vector2? size = null, float scale = 1f)
        {
            if (!isActiveAndEnabled || count <= 0 || source == null || target == null) return 0;
            if (!TryGetScreenPoint(source, FindCanvas(source), out Vector2 screen)) return 0;
            return ShowScreen(screen, target, sprite, count, size, scale);
        }

        /// <summary>
        /// Bay từ tọa độ màn hình tính bằng pixel đến icon UI. Trả số icon thực sự được tạo.
        /// size là khung (rộng, cao) theo đơn vị UI; null dùng iconSize của manager.
        /// scale là hệ số phóng ban đầu. endScale vẫn tính theo tỷ lệ của scale này.
        /// </summary>
        public int ShowScreen(Vector2 screenPosition, RectTransform target, Sprite sprite = null, int count = 8,
            Vector2? size = null, float scale = 1f)
        {
            if (!isActiveAndEnabled || count <= 0 || target == null || !Initialize()) return 0;
            Sprite shownSprite = sprite != null ? sprite : defaultSprite;
            if (shownSprite == null || !TryScreenToLocal(screenPosition, out Vector2 origin)) return 0;
            if (!TryGetTargetPosition(target, out _)) return 0;

            int limit = Mathf.Min(count, Mathf.Max(1, maxIconsPerBurst));
            Vector2 bounds = Vector2.Max(Vector2.one, size ?? iconSize);
            float initialScale = Mathf.Max(0f, scale);
            float burstDuration = Mathf.Max(0f, scatterDuration);
            float radiusLimit = burstDuration > 0f ? Mathf.Max(0f, scatterRadius) : 0f;
            float delayBetweenIcons = Mathf.Max(0f, stagger);
            float travelDuration = Mathf.Max(0.01f, flightDuration);
            float finalScale = Mathf.Clamp01(endScale);
            int spawned = 0;
            for (int i = 0; i < limit && pool.TryGet(out RewardFlyView view); i++)
            {
                // Bộ random riêng tránh làm đổi chuỗi Random của gameplay chỉ vì chạy VFX.
                Vector2 offset = Vector2.zero;
                if (radiusLimit > 0f)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float radius = Mathf.Sqrt((float)random.NextDouble()) * radiusLimit;
                    offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                view.Play(this, target, shownSprite, origin, offset, bounds, initialScale,
                    i * delayBetweenIcons, burstDuration, travelDuration, curveHeight, finalScale);
                spawned++;
            }
            return spawned;
        }

        /// <summary>Chụp vị trí world qua camera gameplay rồi cho icon bay trên Canvas về đích UI.</summary>
        public int ShowWorld(Vector3 worldPosition, Camera worldCamera, RectTransform target,
            Sprite sprite = null, int count = 8,
            Vector2? size = null, float scale = 1f)
        {
            if (worldCamera == null) return 0;
            Vector3 screen = worldCamera.WorldToScreenPoint(worldPosition);
            return screen.z > 0f ? ShowScreen(screen, target, sprite, count, size, scale) : 0;
        }

        internal bool TryGetTargetPosition(RectTransform target, out Vector2 position)
        {
            if (target == null) { position = default; return false; }
            if (samplingTargets && targetPositions.TryGetValue(target, out Vector2? cached))
            {
                position = cached.GetValueOrDefault();
                return cached.HasValue;
            }
            position = default;
            Canvas targetCanvas = FindCanvas(target);
            bool valid = TryGetScreenPoint(target, targetCanvas, out Vector2 screen) && TryScreenToLocal(screen, out position);
            if (samplingTargets) targetPositions[target] = valid ? position : (Vector2?)null;
            return valid;
        }

        private bool TryScreenToLocal(Vector2 screen, out Vector2 position)
        {
            position = default;
            if (canvas == null || !canvas.isActiveAndEnabled) return false;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && camera == null) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screen, camera, out position);
        }

        private static bool TryGetScreenPoint(RectTransform rect, Canvas rootCanvas, out Vector2 screen)
        {
            screen = default;
            if (rect == null || !rect.gameObject.activeInHierarchy || rootCanvas == null || !rootCanvas.isActiveAndEnabled)
                return false;
            Vector3 center = rect.TransformPoint(rect.rect.center);
            if (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                screen = RectTransformUtility.WorldToScreenPoint(null, center);
                return true;
            }
            Camera camera = rootCanvas.worldCamera;
            if (camera == null) return false;
            Vector3 projected = camera.WorldToScreenPoint(center);
            if (projected.z <= 0f) return false;
            screen = projected;
            return true;
        }

        private void LateUpdate()
        {
            if (pool == null || pool.CountActive == 0) return;
            frameDelta = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            samplingTargets = true;
            try { pool.ForEachActive(advance); }
            finally
            {
                samplingTargets = false;
                targetPositions.Clear();
            }

            // Phát sự kiện sau khi duyệt xong pool, để callback có thể Show/Clear mà không làm hỏng vòng lặp.
            int count = arrivalCount;
            arrivalCount = 0;
            uint requestVersion = version;
            try
            {
                for (int i = 0; i < count && requestVersion == version; i++)
                {
                    RectTransform target = arrivals[i];
                    arrivals[i] = null;
                    if (target == null || FindCanvas(target) == null) continue;
                    try { IconArrived?.Invoke(target); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
            }
            finally { Array.Clear(arrivals, 0, count); }
        }

        private void AdvanceView(RewardFlyView view)
        {
            RectTransform target = view.Target;
            if (view.Advance(frameDelta)) arrivals[arrivalCount++] = target;
        }

        /// <summary>Hủy toàn bộ hiệu ứng, trả icon về pool và không phát sự kiện đến đích.</summary>
        public void Clear()
        {
            ++version;
            pool?.ReturnAll();
            if (arrivals != null) Array.Clear(arrivals, 0, arrivals.Length);
            arrivalCount = 0;
            targetPositions?.Clear();
        }

        private void OnDisable() => Clear();
    }
}

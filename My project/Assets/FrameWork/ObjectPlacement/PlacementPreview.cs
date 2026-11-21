using UnityEngine;

namespace FrameWork
{
    /// <summary>Đổi kích thước và màu của một mesh đơn vị XZ để xem trước vùng chiếm ô.</summary>
    public sealed class PlacementPreview : MonoBehaviour
    {
        [Tooltip("Renderer của mesh preview, ví dụ cube đơn vị. Bỏ collider. Để trống để tự tìm Renderer trên cùng GameObject.")]
        [SerializeField] private Renderer footprintRenderer;
        [Tooltip("Độ dày của preview theo phương vuông góc với lưới, tính theo đơn vị Unity. Giá trị này cũng nâng preview khỏi mặt lưới để giảm nhấp nháy do hai mặt trùng nhau.")]
        [SerializeField, Min(0.001f)] private float thickness = 0.035f;
        [Tooltip("Màu preview khi toàn bộ footprint nằm trong lưới và các ô đều trống.")]
        [SerializeField] private Color validColor = new Color(0.24f, 0.86f, 0.49f);
        [Tooltip("Màu preview khi footprint vượt biên, chạm ô cấm hoặc chồng lên vật thể đã đặt.")]
        [SerializeField] private Color invalidColor = new Color(0.94f, 0.28f, 0.26f);

        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock properties;
        private Transform meshTransform;
        private bool hasTint;
        private bool lastValid;
        private Vector3 lastCenter;
        private Quaternion lastRotation;
        private Vector3 lastScale;

        private void Awake()
        {
            if (footprintRenderer == null)
                TryGetComponent(out footprintRenderer);

            if (footprintRenderer == null)
                return;

            // Tạo block một lần để đổi màu riêng cho preview mà không tạo bản sao material.
            properties = new MaterialPropertyBlock();
            meshTransform = footprintRenderer.transform;
            Hide();
        }

        public void Show(Vector3 center, Quaternion rotation, Vector2Int size, float cellSize, bool valid)
        {
            if (footprintRenderer == null || !isActiveAndEnabled)
                return;

            var position = center + rotation * Vector3.up * thickness;
            var scale = new Vector3(size.x * cellSize, thickness, size.y * cellSize);
            // Con trỏ có thể di chuyển trong cùng một ô nhiều frame. Chỉ ghi Transform khi tư thế đổi.
            if (!footprintRenderer.enabled || position != lastCenter || rotation != lastRotation)
            {
                meshTransform.SetPositionAndRotation(position, rotation);
                lastCenter = position;
                lastRotation = rotation;
            }

            if (!footprintRenderer.enabled || scale != lastScale)
            {
                meshTransform.localScale = scale;
                lastScale = scale;
            }
            if (!hasTint || lastValid != valid)
            {
                Color color = valid ? validColor : invalidColor;
                footprintRenderer.GetPropertyBlock(properties);
                properties.SetColor(ColorProperty, color);
                properties.SetColor(BaseColorProperty, color);
                footprintRenderer.SetPropertyBlock(properties);
                hasTint = true;
                lastValid = valid;
            }

            if (!footprintRenderer.enabled)
                footprintRenderer.enabled = true;
        }

        public void Hide()
        {
            if (footprintRenderer != null && footprintRenderer.enabled)
                footprintRenderer.enabled = false;
        }

        private void OnDisable() => Hide();
    }
}

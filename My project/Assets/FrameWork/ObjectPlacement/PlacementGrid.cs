using UnityEngine;

namespace FrameWork
{
    public sealed class PlacementGrid : MonoBehaviour
    {
        [Tooltip("Số cột theo trục X cục bộ. Ví dụ 8 cột có chỉ số từ 0 đến 7.")]
        [SerializeField, Min(1)] private int width = 8;
        [Tooltip("Số hàng theo trục Z trên lưới XZ hoặc trục Y trên lưới XY.")]
        [SerializeField, Min(1)] private int height = 8;
        [Tooltip("Cạnh của một ô vuông tính theo đơn vị Unity. Ví dụ ô cỡ 1.5 thì footprint 2 × 1 rộng 3 đơn vị.")]
        [SerializeField, Min(0.01f)] private float cellSize = 1f;
        [Tooltip("Bật để dùng mặt phẳng XY cho game 2D. Tắt để dùng mặt phẳng XZ cho sàn 3D. Vị trí và góc xoay của Transform xác định gốc và hướng lưới.")]
        [SerializeField] private bool useXYPlane;
        [Tooltip("Danh sách ô cấm đặt, tính từ góc gốc (0, 0). X là cột, Y là hàng, kể cả trên mặt phẳng XZ. Danh sách được đọc khi khởi tạo lưới.")]
        [SerializeField] private Vector2Int[] blockedCells;

        private PlacementBoard board;
        private static readonly Quaternion XYPreviewRotation = Quaternion.Euler(-90f, 0f, 0f);

        public PlacementBoard Board => board ??= CreateBoard();
        public float CellSize => Mathf.Max(0.01f, cellSize);

        /// <summary>
        /// Hướng của mesh preview có mặt phẳng cục bộ XZ.
        /// Trên lưới XY, xoay mesh để trục Z cục bộ trùng hướng tăng số hàng.
        /// </summary>
        public Quaternion FootprintRotation => useXYPlane ? transform.rotation * XYPreviewRotation : transform.rotation;

        private PlacementBoard CreateBoard()
        {
            var result = new PlacementBoard(Mathf.Max(1, width), Mathf.Max(1, height));
            if (blockedCells != null)
            {
                foreach (var cell in blockedCells)
                    result.TrySetBlocked(cell, true);
            }

            return result;
        }

        /// <summary>
        /// Cắt tia với mặt phẳng lưới để tìm ô đang trỏ. Kết quả có thể nằm ngoài biên.
        /// </summary>
        public bool TryGetCell(Ray ray, out Vector2Int cell)
        {
            var rotation = FootprintRotation;
            var origin = transform.position;
            var plane = new Plane(rotation * Vector3.up, origin);
            if (!plane.Raycast(ray, out float distance))
            {
                cell = default;
                return false;
            }

            var local = Quaternion.Inverse(rotation) * (ray.GetPoint(distance) - origin);
            float size = CellSize;
            // Làm tròn xuống để điểm ngay trước gốc lưới thuộc ô -1, không rơi nhầm vào ô 0.
            cell = new Vector2Int(Mathf.FloorToInt(local.x / size), Mathf.FloorToInt(local.z / size));
            return true;
        }

        /// <summary>Cộng nửa footprint vào ô góc để tìm vị trí đặt pivot ở tâm.</summary>
        public Vector3 GetCenter(Vector2Int origin, Vector2Int size)
        {
            float unit = CellSize;
            var local = new Vector3((origin.x + size.x * 0.5f) * unit, 0f, (origin.y + size.y * 0.5f) * unit);
            return transform.position + FootprintRotation * local;
        }

        public Pose GetPose(Vector2Int origin, Vector2Int size, int quarterTurns)
        {
            // XZ xoay quanh trục Y. XY xoay quanh trục Z với dấu ngược để giữ cùng chiều xoay trên lưới.
            float angle = (quarterTurns & 3) * 90f;
            var rotation = useXYPlane ? Quaternion.AngleAxis(-angle, Vector3.forward) :
                Quaternion.AngleAxis(angle, Vector3.up);
            return new Pose(GetCenter(origin, size), transform.rotation * rotation);
        }
    }
}

using UnityEngine;

namespace FrameWork
{
    public sealed class PlacementController : MonoBehaviour
    {
        [Tooltip("Lưới sẽ dùng để bắt ô, kiểm tra ô trống và ghi nhận các vật thể đã đặt.")]
        [SerializeField] private PlacementGrid grid;
        [Tooltip("Hình xem trước dùng chung khi rê con trỏ. Có thể để trống nếu game tự vẽ preview.")]
        [SerializeField] private PlacementPreview preview;
        [Tooltip("Transform cha chứa các vật thể đã đặt. Có thể để trống để tạo tại root scene. Nên giữ scale của cha ở (1, 1, 1).")]
        [SerializeField] private Transform placedParent;

        private PlacementObject prefab;
        private Transform prefabRoot;
        private Vector2Int itemSize;
        private Vector2Int cell;
        private bool hasCell;
        private Pose? snap;
        private Pose AimPose => snap.HasValue
            ? new Pose(snap.Value.position, snap.Value.rotation * Quaternion.Euler(0, QuarterTurns * 90f, 0))
            : grid.GetPose(cell, RotatedSize, QuarterTurns);

        public PlacementStatus AimSnap(Transform anchor)
        {
            if (anchor == null) { ClearAim(); return Status; }
            return AimPoseAt(new Pose(anchor.position, anchor.rotation));
        }

        public PlacementStatus AimSurface(Ray ray, float distance, LayerMask layers)
        {
            if (!Physics.Raycast(ray, out var hit, distance, layers, QueryTriggerInteraction.Ignore))
            {
                ClearAim();
                return Status;
            }
            return AimPoseAt(new Pose(hit.point, Quaternion.FromToRotation(Vector3.up, hit.normal)));
        }

        private PlacementStatus AimPoseAt(Pose pose)
        {
            if (!IsPlacing || grid == null) return PlacementStatus.NoTarget;
            var local = Quaternion.Inverse(grid.FootprintRotation) * (pose.position - grid.transform.position) / grid.CellSize;
            var size = RotatedSize;
            cell = new Vector2Int(Mathf.FloorToInt(local.x - (size.x - 1) * 0.5f),
                Mathf.FloorToInt(local.z - (size.y - 1) * 0.5f));
            hasCell = true;
            snap = pose;
            RefreshPreview();
            return Status;
        }

        public PlacementStatus Status { get; private set; }
        public int QuarterTurns { get; private set; }
        public bool IsPlacing { get; private set; }

        public void Configure(PlacementGrid placementGrid, PlacementPreview placementPreview = null,
            Transform parent = null)
        {
            Cancel();
            grid = placementGrid;
            preview = placementPreview;
            placedParent = parent;
        }

        /// <summary>Chọn vật thể cần đặt. Gọi Aim hoặc AimCell để cập nhật vị trí trước khi xác nhận.</summary>
        public bool Begin(PlacementItem item) =>
            item != null && item.Prefab != null && Begin(item.Footprint, item.Prefab);

        /// <summary>
        /// Có thể chỉ truyền kích thước nếu game tự sinh vật thể hoặc lấy từ pool.
        /// Sau đó gọi TryReserveCurrent để lấy chỗ và tư thế đặt.
        /// </summary>
        public bool Begin(Vector2Int footprint, PlacementObject objectPrefab = null)
        {
            if (!isActiveAndEnabled || grid == null || footprint.x <= 0 || footprint.y <= 0)
                return false;

            prefab = objectPrefab;
            prefabRoot = objectPrefab != null ? objectPrefab.transform : null;
            itemSize = footprint;
            QuarterTurns = 0;
            IsPlacing = true;
            ClearAim();
            return true;
        }

        // Các góc 90° và 270° đổi số cột với số hàng. Ô góc đang trỏ vẫn giữ nguyên.
        private Vector2Int RotatedSize => (QuarterTurns & 1) == 0 ? itemSize :
            new Vector2Int(itemSize.y, itemSize.x);

        public PlacementStatus Aim(Ray ray)
        {
            if (IsPlacing && grid != null && grid.TryGetCell(ray, out var target))
                return AimCell(target);

            ClearAim();
            return Status;
        }

        /// <summary>Chọn ô góc trực tiếp, phù hợp với tay cầm hoặc puzzle chọn ô.</summary>
        public PlacementStatus AimCell(Vector2Int target)
        {
            if (!IsPlacing || grid == null)
                return PlacementStatus.NoTarget;

            snap = null;
            cell = target;
            hasCell = true;
            RefreshPreview();
            return Status;
        }

        /// <summary>Ẩn preview và bỏ ô đang trỏ. Vật thể được chọn vẫn giữ nguyên.</summary>
        public void ClearAim()
        {
            snap = null;
            hasCell = false;
            Status = PlacementStatus.NoTarget;
            if (preview != null)
                preview.Hide();
        }

        public void Rotate(int quarterTurns = 1)
        {
            if (!IsPlacing || grid == null)
                return;

            QuarterTurns = (QuarterTurns + (quarterTurns & 3)) & 3;
            if (snap.HasValue) AimPoseAt(snap.Value);
            else if (hasCell) RefreshPreview();
        }

        /// <summary>Kiểm tra lại ô, giữ chỗ và tạo prefab. Có thể tiếp tục đặt cùng loại sau khi thành công.</summary>
        public bool TryPlace(out PlacementObject placed)
        {
            placed = null;
            if (placedParent != null && !placedParent.gameObject.activeInHierarchy) return false;
            if (prefab == null || !TryReserveCurrent(out var reservation, out var pose))
                return false;

            try
            {
                placed = Instantiate(prefab, pose.position, pose.rotation * prefabRoot.localRotation, placedParent);
                placed.Bind(reservation);
                placed.gameObject.SetActive(true);
                return true;
            }
            finally
            {
                // Trả lại ô nếu tạo prefab thất bại để lưới không giữ chỗ của vật thể chưa tồn tại.
                if (placed == null)
                {
                    reservation.Release();
                    RefreshPreview();
                }
            }
        }

        /// <summary>
        /// Chỉ giữ chỗ và trả về tư thế đặt. Bên gọi sở hữu reservation và phải gọi Release
        /// khi vật thể rời lưới, được trả về pool hoặc khi không lấy được vật thể để đặt.
        /// </summary>
        public bool TryReserveCurrent(out PlacementReservation reservation, out Pose pose)
        {
            reservation = default;
            pose = default;
            if (!IsPlacing || !hasCell || grid == null)
                return false;

            var size = RotatedSize;
            bool reserved = grid.Board.TryReserve(cell, size, out reservation);
            if (reserved)
                pose = AimPose;

            RefreshPreview();
            return reserved;
        }

        public void Cancel()
        {
            IsPlacing = false;
            prefab = null;
            prefabRoot = null;
            ClearAim();
        }

        private void OnDisable() => Cancel();

        private void RefreshPreview()
        {
            var size = RotatedSize;
            Status = grid.Board.Check(cell, size);
            if (preview != null)
            {
                preview.Show(AimPose.position, snap?.rotation ?? grid.FootprintRotation,
                    size, grid.CellSize, Status == PlacementStatus.Available);
            }
        }
    }
}

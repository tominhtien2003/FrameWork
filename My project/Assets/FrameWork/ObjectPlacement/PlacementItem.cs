using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(menuName = "FrameWork/Object Placement/Item")]
    public sealed class PlacementItem : ScriptableObject
    {
        [Tooltip("Prefab cần có PlacementObject ở root. Đặt pivot tại tâm vùng chiếm ô, ngang mặt lưới. Đẩy mesh con lên nếu vật thể cần đứng trên sàn.")]
        [SerializeField] private PlacementObject prefab;
        [Tooltip("Số ô vật thể chiếm khi chưa xoay. X là số cột, Y là số hàng. Ví dụ (2, 1) đổi thành (1, 2) sau khi xoay 90°.")]
        [SerializeField] private Vector2Int footprint = Vector2Int.one;

        public PlacementObject Prefab => prefab;
        public Vector2Int Footprint => footprint;
    }
}

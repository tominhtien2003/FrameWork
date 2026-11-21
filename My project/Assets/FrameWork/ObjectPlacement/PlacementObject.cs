using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public sealed class PlacementObject : MonoBehaviour
    {
        private PlacementReservation reservation;

        internal void Bind(PlacementReservation value) => reservation = value;

        /// <summary>Giải phóng ô ngay để có thể đặt lại trong cùng frame, rồi dọn GameObject.</summary>
        public void Remove()
        {
            Release();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        // Nếu game hủy object trực tiếp, trả ô khi Unity gọi OnDestroy.
        private void OnDestroy() => Release();

        private void Release()
        {
            reservation.Release();
            reservation = default;
        }
    }
}

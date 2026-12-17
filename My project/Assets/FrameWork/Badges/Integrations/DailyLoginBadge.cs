using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Nối trạng thái thưởng đăng nhập với BadgeService. Gắn lên object gameplay luôn hoạt động,
    /// không gắn lên panel thường đóng. Tắt component dừng theo dõi nhưng không xóa badge toàn cục.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("FrameWork/Badges/Daily Login Badge")]
    [MovedFrom("FrameWork.Badges")]
    public sealed class DailyLoginBadge : MonoBehaviour
    {
        [SerializeField, Tooltip("Manager đăng nhập cần theo dõi. Để trống để tự tìm DailyLoginManager trên cùng object.")]
        private DailyLoginManager manager;
        [SerializeField, BadgeKey, Tooltip("Key lá báo thưởng đăng nhập có thể nhận. Mặc định Task/DailyLogin; key cha Task tự tổng hợp.")]
        private string key = "Task/DailyLogin";

        private DailyLoginManager subscribedManager;

        private void Reset() => manager = GetComponent<DailyLoginManager>();
        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();

        private void Connect()
        {
            Disconnect();
            if (manager == null) manager = GetComponent<DailyLoginManager>();
            try
            {
                ValidateConfiguration();
                // Khởi tạo và kiểm tra key trước khi đăng ký để tránh liên kết dở dang khi cấu hình sai.
                _ = manager.Service;
                Badge.Service.GetState(key);
                subscribedManager = manager;
                subscribedManager.Changed += Refresh;
                Refresh();
            }
            catch (Exception exception)
            {
                Disconnect();
                ReportError(exception);
            }
        }

        /// <summary>
        /// Đồng bộ ngay trạng thái có thể nhận thưởng. Manager tự thông báo sau khi nhận thưởng hoặc sang ngày mới.
        /// Component chỉ hiển thị điều kiện CanClaim, không cấp thưởng hoặc đánh dấu đã nhận.
        /// </summary>
        public void Refresh()
        {
            try
            {
                ValidateConfiguration();
                Badge.Service.Set(key, !manager.HasPending && manager.Service.CanClaim);
            }
            catch (Exception exception) { ReportError(exception); }
        }

        private void ValidateConfiguration()
        {
            if (manager == null)
                throw new InvalidOperationException("Assign a DailyLoginManager with a valid DailyLoginConfig.");
            if (string.IsNullOrEmpty(key))
                throw new InvalidOperationException("Select a Badge Key from BadgeCatalog.");
        }

        private void Disconnect()
        {
            if (subscribedManager != null) subscribedManager.Changed -= Refresh;
            subscribedManager = null;
        }

        private void ReportError(Exception exception)
        {
            Debug.LogError("DailyLoginBadge could not update '" + key + "': " + exception.Message, this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RestoreAdapters()
        {
            // OnEnable có thể không chạy lại khi tắt cả Domain Reload và Scene Reload.
            foreach (DailyLoginBadge adapter in UnityEngine.Object.FindObjectsByType<DailyLoginBadge>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (adapter.isActiveAndEnabled) adapter.Connect();
        }
    }
}

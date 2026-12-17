using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Cập nhật số nhiệm vụ đang hiển thị có thưởng chưa nhận. Gắn component lên object gameplay luôn
    /// hoạt động, không gắn lên panel thường đóng. Tắt component sẽ dừng cập nhật nhưng không xóa số đếm.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("FrameWork/Badges/Daily Task Badge")]
    [MovedFrom("FrameWork.Badges")]
    public sealed class DailyTaskBadge : MonoBehaviour
    {
        [SerializeField, Tooltip("Bảng nhiệm vụ cần theo dõi. Để trống để tự tìm DailyTaskManager trên cùng object.")]
        private DailyTaskManager manager;
        [SerializeField, BadgeKey, Tooltip("Key lá nhận số nhiệm vụ có thể nhận thưởng. Mỗi bảng nên dùng key riêng; key cha tự tổng hợp.")] private string key = "Task/DailyTask";

        private DailyTaskManager subscribedManager;
        private bool refreshing;
        private bool refreshAgain;

        private void Reset() => manager = GetComponent<DailyTaskManager>();
        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();

        private void Connect()
        {
            Disconnect();
            if (manager == null) manager = GetComponent<DailyTaskManager>();
            try
            {
                ValidateConfiguration();
                // Khởi tạo trước khi nghe Changed vì quá trình này có thể làm mới ngày của bảng.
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

        /// <summary>Cập nhật lại sau khi tải dữ liệu tài khoản; sự kiện manager.Changed cũng tự kích hoạt cập nhật.</summary>
        public void Refresh()
        {
            if (refreshing)
            {
                refreshAgain = true;
                return;
            }

            refreshing = true;
            try
            {
                ValidateConfiguration();
                DailyTaskService tasks = manager.Service;
                do
                {
                    refreshAgain = false;
                    int count = 0;
                    int slots = manager.HasPending ? 0 : tasks.SlotCount;
                    for (int slot = 0; slot < slots; slot++)
                    {
                        TaskDefinition task = tasks.GetTask(slot);
                        if (task != null && tasks.CanClaim(slot, task.Id)) count++;
                    }
                    // Đọc trạng thái nhiệm vụ có thể làm mới ngày và gọi lồng sự kiện Changed.
                    // Khi đó, tính lại trước khi gửi số đếm.
                    if (!refreshAgain) Badge.Service.SetCount(key, count);
                }
                while (refreshAgain);
            }
            catch (Exception exception)
            {
                ReportError(exception);
            }
            finally
            {
                refreshing = false;
                refreshAgain = false;
            }
        }

        private void ValidateConfiguration()
        {
            if (manager == null)
                throw new InvalidOperationException("Assign a DailyTaskManager with a valid DailyTaskConfig.");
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
            Debug.LogError("DailyTaskBadge could not update '" + key + "': " + exception.Message, this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RestoreAdapters()
        {
            // Khi tắt cả hai tùy chọn reload, OnEnable không đủ để khởi tạo phiên Play mới.
            foreach (DailyTaskBadge adapter in UnityEngine.Object.FindObjectsByType<DailyTaskBadge>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (adapter.isActiveAndEnabled) adapter.Connect();
        }
    }
}

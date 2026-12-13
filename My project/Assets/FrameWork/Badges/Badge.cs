using System;
using UnityEngine;

namespace FrameWork
{
    /// <summary>API gọi nhanh cho service dùng chung. Service riêng vẫn có thể kiểm thử độc lập.</summary>
    public static class Badge
    {
        private static BadgeService service;

        public static BadgeService Service
        {
            get
            {
                if (service != null)
                {
                    if (service.IsDisposed)
                        throw new InvalidOperationException("The shared Badge.Service was disposed. Use Badge.Reset() to clear shared counts; only dispose independently owned services.");
                    return service;
                }
                BadgeCatalog catalog = Resources.Load<BadgeCatalog>(BadgeCatalog.ResourcePath);
                if (catalog == null)
                    throw new InvalidOperationException("BadgeCatalog is missing. Use Tools/FrameWork/Badges/Setup Catalog.");
                service = catalog.CreateService();
                return service;
            }
        }

        public static void Set(string key, bool active) => Service.Set(key, active);
        public static void SetCount(string key, int count) => Service.SetCount(key, count);
        public static int GetCount(string key) => Service.GetCount(key);
        public static bool IsActive(string key) => Service.IsActive(key);
        public static IDisposable Subscribe(string key, Action<BadgeState> callback, bool notifyImmediately = true)
            => Service.Subscribe(key, callback, notifyImmediately);

        /// <summary>Xóa số đếm; không tạo service nếu hệ thống chưa được sử dụng.</summary>
        public static void Reset()
        {
            if (service != null && !service.IsDisposed) service.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            service?.Dispose();
            service = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RestoreViews()
        {
            // OnEnable có thể không chạy lại khi tắt cả Domain Reload và Scene Reload.
            foreach (BadgeView view in UnityEngine.Object.FindObjectsByType<BadgeView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                view.RefreshDefaultBinding();
        }
    }
}

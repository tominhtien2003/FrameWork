using UnityEngine;

namespace FrameWork
{
    /// <summary>Inspector-configured adapter for the existing ComponentPool. Exhaustion never steals a live effect.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("FrameWork/Feedback VFX Pool")]
    public sealed class FeedbackVfxPool : PoolManager
    {
        [Tooltip("Prefab có component FeedbackVfx trên object gốc. Pool tạo và tái sử dụng prefab này; không tự chuyển sang Instantiate khi hết chỗ.")]
        [SerializeField] private FeedbackVfx prefab;
        [Tooltip("Số instance tạo sẵn khi pool khởi tạo. Được giới hạn trong khoảng 0 đến Capacity.")]
        [SerializeField, Min(0)] private int initialSize = 5;
        [Tooltip("Số instance tối đa. Khi hết chỗ, bỏ qua hiệu ứng mới và giữ nguyên các hiệu ứng đang chạy.")]
        [SerializeField, Min(1)] private int capacity = 30;
        [Tooltip("Bật: tạo sẵn pool trong Awake. Tắt: chỉ khởi tạo khi Feedback yêu cầu VFX lần đầu.")]
        [SerializeField] private bool initializeOnAwake = true;

        private ComponentPool<FeedbackVfx> pool;
        private bool shuttingDown;
        private bool initializing;
        private bool invalidWarningShown;

        public int CountActive => pool != null ? pool.CountActive : 0;
        public int Capacity => pool != null ? pool.Capacity : Mathf.Max(1, capacity);

        private void Awake()
        {
            if (initializeOnAwake) Initialize();
        }

        public bool Initialize()
        {
            if (pool != null) return true;
            if (shuttingDown || initializing || !Application.isPlaying) return false;
            if (prefab == null || capacity < 1 || initialSize < 0 || prefab.gameObject.scene.IsValid())
            {
                if (!invalidWarningShown)
                {
                    Debug.LogWarning("FeedbackVfxPool cần prefab asset hợp lệ, Capacity > 0 và Initial Size >= 0.", this);
                    invalidWarningShown = true;
                }
                return false;
            }
            if (!prefab.HasParticles || prefab.HasExternalSubEmitters)
            {
                if (!invalidWarningShown)
                {
                    Debug.LogWarning("FeedbackVfxPool cần ParticleSystem và mọi sub-emitter nằm trong hierarchy của prefab.", this);
                    invalidWarningShown = true;
                }
                return false;
            }
            initializing = true;
            try
            {
                pool = Create(prefab, Mathf.Min(initialSize, capacity), capacity, PoolExhaustionPolicy.ReturnNull);
                return true;
            }
            finally { initializing = false; }
        }

        public FeedbackVfx Rent()
        {
            if (!isActiveAndEnabled || !Initialize() || !isActiveAndEnabled) return null;
            var item = pool.Get();
            // OnEnable/OnGet may return or disable an item before Get finishes.
            if (item == null || !pool.IsActive(item)) return null;
            if (!isActiveAndEnabled || !item.gameObject.activeInHierarchy)
            {
                pool.Return(item);
                return null;
            }
            return item;
        }

        public bool OwnsActive(FeedbackVfx item, uint version)
        {
            return pool != null && item != null && item.RentalVersion == version && pool.IsActive(item);
        }

        public bool Return(FeedbackVfx item, uint version)
        {
            if (!OwnsActive(item, version)) return false;
            pool.Return(item);
            return true;
        }

        protected override void ReturnAll() => ReturnAllManagedPools();

        private void OnDisable()
        {
            if (Application.isPlaying) ReturnAllManagedPools();
        }

        protected override void OnDestroy()
        {
            shuttingDown = true;
            base.OnDestroy();
            pool = null;
        }
    }
}

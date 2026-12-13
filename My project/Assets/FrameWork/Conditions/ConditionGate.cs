using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    [AddComponentMenu("FrameWork/Condition Gate"), DisallowMultipleComponent]
    public sealed class ConditionGate : MonoBehaviour
    {
        [Tooltip("Kéo asset tạo từ Create > FrameWork > Condition Set vào đây. Thiếu bộ điều kiện thì cổng đóng.")]
        [SerializeField] private ConditionSet conditions;
        [Tooltip("Nguồn chỉ số cho điều kiện Stat. Để trống để tự tìm StatBlock trên cùng GameObject.")]
        [SerializeField] private StatBlock stats;
        [Tooltip("Bảng nhiệm vụ cho điều kiện Đã nhận. Có thể để trống nếu không dùng nhiệm vụ.")]
        [SerializeField] private DailyTaskManager tasks;
        [Tooltip("Số giây thực giữa hai lần kiểm tra. Đặt 0 để chỉ kiểm tra khi bật hoặc gọi Refresh từ code.")]
        [SerializeField, Min(0f)] private float interval = 0.25f;
        [Tooltip("Gọi khi điều kiện chuyển sang đúng, kể cả lần đầu bật nếu đã đủ yêu cầu. Ví dụ bật nút mua.")]
        [SerializeField] private UnityEvent onPassed = new UnityEvent();
        [Tooltip("Gọi khi chuyển sang sai hoặc lần đầu kiểm tra chưa đạt. Ví dụ hiện hình ổ khóa.")]
        [SerializeField] private UnityEvent onFailed = new UnityEvent();

        public ConditionContext Context { get; } = new ConditionContext();
        public bool IsOpen { get; private set; }
        private float next;
        private bool evaluated, checking;

        private void Awake()
        {
            if (stats == null) TryGetComponent(out stats);
        }

        private void OnEnable() { evaluated = false; next = 0; }
        private void Update()
        {
            if (!evaluated || interval > 0 && Time.unscaledTime >= next) Refresh();
        }

        public void SetValue(string key, double value)
        {
            Context.Set(key, value);
            Refresh();
        }

        public void BindInventory(InventoryService inventory)
        {
            Context.Inventory = inventory;
            Refresh();
        }

        public void Refresh()
        {
            if (checking) return;
            checking = true;
            try
            {
                if (stats != null) Context.Stats = stats.Stats;
                if (tasks != null) Context.Tasks = tasks.Service;
                bool result = conditions != null && conditions.Evaluate(Context);
                next = Time.unscaledTime + interval;
                if (evaluated && result == IsOpen) return;
                evaluated = true;
                IsOpen = result;
                if (result) onPassed.Invoke();
                else onFailed.Invoke();
            }
            finally { checking = false; }
        }
    }
}

using System;
using UnityEngine;

namespace FrameWork
{
    [Serializable]
    public sealed class StatDefinition
    {
        [Tooltip("Mã chỉ số duy nhất trên nhân vật. Phân biệt hoa thường, ví dụ speed hoặc hp.")]
        public string Key = "speed";
        [Tooltip("Giá trị ban đầu trước khi cộng trang bị và áp dụng hiệu ứng.")]
        public float Base = 10;
        [Tooltip("Giới hạn dưới sau khi tính toàn bộ hiệu ứng. Ví dụ máu không nhỏ hơn 0.")]
        public float Min;
        [Tooltip("Giới hạn trên sau khi tính toàn bộ hiệu ứng. Ví dụ tốc độ tối đa là 50.")]
        public float Max = 50;
    }

    [DisallowMultipleComponent, AddComponentMenu("FrameWork/Stat Block")]
    public sealed class StatBlock : MonoBehaviour
    {
        [Tooltip("Danh sách chỉ số riêng của đối tượng. Đặt mã khác nhau cho từng dòng, sau đó đọc qua Stats.Get(mã).")]
        [SerializeField] private StatDefinition[] definitions = { new StatDefinition() };
        [Tooltip("Bật nếu thời hạn buff vẫn đếm khi game tạm dừng. Tắt để thời hạn thay đổi theo tốc độ game.")]
        [SerializeField] private bool unscaledTime;
        [Tooltip("Không bắt buộc. Gán MovementController để tự điều chỉnh hệ số tốc độ theo chỉ số bên dưới.")]
        [SerializeField] private MovementController movement;
        [Tooltip("Mã chỉ số điều khiển di chuyển. Hệ số bằng giá trị hiện tại chia tốc độ chuẩn.")]
        [SerializeField] private string speedKey = "speed";
        [Tooltip("Giá trị ứng với tốc độ gốc của Movement. Ví dụ chuẩn 10, hiện tại 15 thì chạy nhanh 1,5 lần.")]
        [SerializeField, Min(0.001f)] private float referenceSpeed = 10;
        [Tooltip("Không bắt buộc. Gán ScanTarget để cập nhật tỷ lệ máu cho TargetScanner.LowestHealth.")]
        [SerializeField] private ScanTarget target;
        [Tooltip("Mã chỉ số máu hiện tại. Cần khai báo trong danh sách khi gán ScanTarget.")]
        [SerializeField] private string healthKey = "hp";
        [Tooltip("Lượng máu ứng với 100%. Tỷ lệ máu được giới hạn trong khoảng 0 đến 1.")]
        [SerializeField, Min(0.001f)] private float maxHealth = 100;

        private StatService stats;
        public StatService Stats
        {
            get
            {
                if (stats != null) return stats;
                var created = new StatService();
                foreach (var item in definitions) created.Define(item.Key, item.Base, item.Min, item.Max);
                return stats = created;
            }
        }

        public float Get(string key) => Stats.Get(key);
        public void SetBase(string key, float value) => Stats.SetBase(key, value);

        private void OnEnable()
        {
            Stats.Changed += Apply;
            if (movement != null) Apply(speedKey, Get(speedKey));
            if (target != null) Apply(healthKey, Get(healthKey));
        }

        private void Apply(string key, float value)
        {
            if (movement != null && speedKey == key)
                movement.SpeedMultiplier = Mathf.Max(0.001f, value / Mathf.Max(0.001f, referenceSpeed));
            if (target != null && healthKey == key)
                target.HealthFraction = Mathf.Clamp01(value / Mathf.Max(0.001f, maxHealth));
        }

        private void OnDisable()
        {
            if (stats != null) stats.Changed -= Apply;
        }

        private void Update()
        {
            if (stats != null && stats.HasTimedModifiers) stats.Tick(unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
        }
    }
}

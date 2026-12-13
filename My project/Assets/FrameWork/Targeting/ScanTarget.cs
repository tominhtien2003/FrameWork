using UnityEngine;

namespace FrameWork
{
    [AddComponentMenu("FrameWork/Targeting/Scan Target")]
    [DisallowMultipleComponent]
    public sealed class ScanTarget : MonoBehaviour
    {
        [SerializeField, Tooltip("Điểm ngắm và đo khoảng cách. Để trống dùng vị trí của object này.")]
        private Transform aimPoint;
        [SerializeField, Range(0, 31), Tooltip("Chỉ số phe từ 0 đến 31. Scanner có thể chọn các phe bằng bitmask.")]
        private int team;
        [SerializeField, Tooltip("Bỏ chọn để mọi scanner bỏ qua mục tiêu này, kể cả khi collider còn bật.")]
        private bool targetable = true;

        [field: SerializeField] public int Priority { get; set; }
        [field: SerializeField, Range(0f, 1f)] public float HealthFraction { get; set; } = 1f;

        public int Team => Mathf.Clamp(team, 0, 31);
        public Vector3 AimPosition => (aimPoint != null ? aimPoint : transform).position;
        public bool IsTargetable => isActiveAndEnabled && targetable;

        public void SetTargetable(bool value) => targetable = value;
        public void SetTeam(int value) => team = Mathf.Clamp(value, 0, 31);
    }
}

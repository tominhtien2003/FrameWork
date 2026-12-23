namespace FrameWork
{
    /// <summary>Gói dữ liệu sát thương dạng struct, không boxing khi truyền qua API gameplay.</summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly bool IsCritical;
        public readonly int SourceId;
        public readonly int Type;

        public DamageInfo(float amount, bool isCritical = false, int sourceId = 0, int type = 0)
        {
            Amount = amount;
            IsCritical = isCritical;
            SourceId = sourceId;
            Type = type;
        }
    }

    /// <summary>Hợp đồng đối tượng có thể nhận sát thương dùng chung cho 2D/3D.</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        float CurrentHp { get; }
        float MaxHp { get; }
        float TakeDamage(in DamageInfo damage);
    }
}

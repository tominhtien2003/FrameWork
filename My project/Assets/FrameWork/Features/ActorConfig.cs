using UnityEngine;

namespace FrameWork
{
    public enum ActorRole { Player, Melee, Turret }

    public sealed class ActorConfig : ScriptableObject
    {
        public ActorRole role;
        [Min(1)] public int health = 100;
        [Min(1)] public int damage = 10;
        [Min(0.01f)] public float speed = 3f, radius = 10f, range = 1.5f, cooldown = 1f;

        static bool Positive(float value) => value > 0 && !float.IsInfinity(value);

        public string Error()
        {
            if (health <= 0) return "Máu phải lớn hơn 0.";
            if (role == ActorRole.Player) return null;
            if (role != ActorRole.Melee && role != ActorRole.Turret) return "Vai trò không hợp lệ.";
            if (damage <= 0 || !Positive(cooldown)) return "Sát thương và hồi chiêu phải lớn hơn 0.";
            if (!Positive(range) || !Positive(radius) || range > radius) return "Cần 0 < tầm đánh ≤ bán kính quét.";
            if (role == ActorRole.Melee && !Positive(speed)) return "Tốc độ phải lớn hơn 0.";
            return null;
        }
    }
}

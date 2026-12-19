using System;

namespace FrameWork
{
    public sealed class Combatant
    {
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int Defense { get; }
        public int Mana { get; private set; }
        public bool IsAlive => Hp > 0;

        public Combatant(int maxHp, int defense = 0, int mana = 0)
        {
            if (maxHp <= 0 || defense < 0 || mana < 0) throw new ArgumentOutOfRangeException();
            MaxHp = Hp = maxHp;
            Defense = defense;
            Mana = mana;
        }

        public int TakeDamage(int damage, bool critical = false)
        {
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            int loss = (int)Math.Min(Hp, Math.Max(0L, damage * (critical ? 2L : 1L) - Defense));
            Hp -= loss;
            return loss;
        }

        public int Heal(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int gain = IsAlive ? Math.Min(MaxHp - Hp, amount) : 0;
            Hp += gain;
            return gain;
        }

        public bool Revive(int hp)
        {
            if (IsAlive || hp <= 0) return false;
            Hp = Math.Min(MaxHp, hp);
            return true;
        }

        internal void Spend(int cost)
        {
            if (cost < 0 || cost > Mana) throw new ArgumentOutOfRangeException(nameof(cost));
            Mana -= cost;
        }
    }

    // Mỗi nhân vật giữ một instance cho mỗi kỹ năng. Dùng cùng đồng hồ khi mô phỏng và chơi.
    public sealed class Ability
    {
        readonly int damage, manaCost;
        readonly float cooldown, range;
        float readyAt;

        public Ability(int damage, int manaCost, float cooldown, float range)
        {
            if (damage < 0 || manaCost < 0 || !(cooldown >= 0) || !(range >= 0) ||
                float.IsInfinity(range) || float.IsInfinity(cooldown)) throw new ArgumentOutOfRangeException();
            this.damage = damage;
            this.manaCost = manaCost;
            this.cooldown = cooldown;
            this.range = range;
        }

        internal void ResetCooldown() => readyAt = 0f;

        public bool TryCast(Combatant caster, Combatant target, float distance, float now, bool critical = false)
        {
            if (caster == null || target == null || !caster.IsAlive || !target.IsAlive ||
                !(distance >= 0 && distance <= range) || !(now >= readyAt) ||
                float.IsInfinity(now) || caster.Mana < manaCost) return false;
            caster.Spend(manaCost);
            readyAt = now + cooldown;
            target.TakeDamage(damage, critical);
            return true;
        }
    }
}

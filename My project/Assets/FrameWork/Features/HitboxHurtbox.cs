using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Hurtbox gắn trên collider con/root, chuyển tiếp sát thương tới IDamageable sở hữu hoặc event riêng.
    /// Hỗ trợ nhân sát thương theo vùng (VD: headshot 2x).
    /// </summary>
    [AddComponentMenu("FrameWork/Features/Hurtbox")]
    public sealed class Hurtbox : MonoBehaviour, IDamageable
    {
        [SerializeField] private MonoBehaviour ownerDamageable;
        [SerializeField, Min(0f)] private float damageMultiplier = 1f;
        [SerializeField] private int team;

        private IDamageable _owner;

        public int Team { get => team; set => team = value; }
        public float DamageMultiplier { get => damageMultiplier; set => damageMultiplier = Mathf.Max(0f, value); }

        public event Action<DamageInfo, float> Damaged;

        private IDamageable Owner
        {
            get
            {
                if (_owner != null) return _owner;
                if (ownerDamageable is IDamageable explicitOwner) return _owner = explicitOwner;
                return _owner = GetComponentInParent<IDamageable>() == (IDamageable)this ? null : FindParentDamageable();
            }
        }

        private IDamageable FindParentDamageable()
        {
            Transform parent = transform.parent;
            while (parent != null)
            {
                var found = parent.GetComponent<IDamageable>();
                if (found != null) return found;
                parent = parent.parent;
            }
            return null;
        }

        public void SetOwner(IDamageable owner) => _owner = owner;

        public bool IsAlive => Owner != null && Owner.IsAlive;
        public float CurrentHp => Owner != null ? Owner.CurrentHp : 0f;
        public float MaxHp => Owner != null ? Owner.MaxHp : 0f;

        public float TakeDamage(in DamageInfo damage)
        {
            IDamageable owner = Owner;
            if (owner == null || !owner.IsAlive) return 0f;

            var scaled = new DamageInfo(damage.Amount * damageMultiplier, damage.IsCritical, damage.SourceId, damage.Type);
            float lost = owner.TakeDamage(in scaled);
            Damaged?.Invoke(scaled, lost);
            return lost;
        }
    }

    /// <summary>
    /// Hitbox dùng cho đòn cận chiến/vùng sát thương cả 2D và 3D.
    /// Chống hit trùng cùng một mục tiêu trong một đợt kích hoạt (BeginSwing / EndSwing).
    /// </summary>
    [AddComponentMenu("FrameWork/Features/Hitbox")]
    public sealed class Hitbox : MonoBehaviour
    {
        [SerializeField] private LayerMask targetLayers = -1;
        [SerializeField] private bool use2D;
        [SerializeField] private bool activeOnEnable;

        private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>(16);
        private DamageInfo _currentDamage;
        private bool _isActive;

        public bool IsActive => _isActive;
        public event Action<IDamageable, float> TargetHit;

        private void OnEnable()
        {
            if (activeOnEnable) _isActive = true;
        }

        private void OnDisable()
        {
            EndSwing();
        }

        public void BeginSwing(in DamageInfo damage)
        {
            _hitTargets.Clear();
            _currentDamage = damage;
            _isActive = true;
        }

        public void EndSwing()
        {
            _isActive = false;
            _hitTargets.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (use2D || !_isActive || other == null) return;
            TryHit(other, other.gameObject.layer);
        }

        private void OnTriggerStay(Collider other)
        {
            if (use2D || !_isActive || other == null) return;
            TryHit(other, other.gameObject.layer);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!use2D || !_isActive || other == null) return;
            TryHit(other, other.gameObject.layer);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!use2D || !_isActive || other == null) return;
            TryHit(other, other.gameObject.layer);
        }

        private void TryHit(Component hitComponent, int layer)
        {
            if ((targetLayers.value & (1 << layer)) == 0) return;

            IDamageable target = hitComponent.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) return;

            if (!_hitTargets.Add(target)) return;

            float lost = target.TakeDamage(in _currentDamage);
            TargetHit?.Invoke(target, lost);
        }
    }
}

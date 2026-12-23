using System;
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Đạn dùng chung cho cả 2D (OnTriggerEnter2D) và 3D (OnTriggerEnter).
    /// Tích hợp PoolItem, IDamageable và DamageInfo. Tự trả về pool khi hết tầm/hết xuyên thấu.
    /// </summary>
    [AddComponentMenu("FrameWork/Features/Projectile")]
    public sealed class Projectile : PoolItem, IPoolable
    {
        [SerializeField, Min(0.01f)] private float speed = 15f;
        [SerializeField, Min(0.05f)] private float maxLifetime = 3f;
        [SerializeField, Min(0)] private int pierceCount;
        [SerializeField] private LayerMask hitLayers = -1;
        [SerializeField] private bool use2D;

        private Transform _cachedTransform;
        private Vector3 _direction = Vector3.forward;
        private DamageInfo _damage;
        private float _remainingLife;
        private int _remainingPierce;
        private bool _active;

        public event Action<Projectile, Component> Hit;

        public bool IsLaunched => _active;
        public DamageInfo Damage => _damage;
        public int SourceId => _damage.SourceId;

        private Transform Target => _cachedTransform != null ? _cachedTransform : (_cachedTransform = transform);

        private void Awake()
        {
            _cachedTransform = transform;
        }

        public void Launch(Vector3 position, Vector3 direction, in DamageInfo damage, float overrideSpeed = -1f, float overrideLifetime = -1f)
        {
            if (use2D) direction.z = 0f;
            float sqr = direction.sqrMagnitude;
            _direction = sqr > 0.000001f ? direction / Mathf.Sqrt(sqr) : (use2D ? Vector3.right : Vector3.forward);

            if (overrideSpeed > 0f && !float.IsInfinity(overrideSpeed)) speed = overrideSpeed;
            if (overrideLifetime > 0f && !float.IsInfinity(overrideLifetime)) maxLifetime = overrideLifetime;

            _damage = damage;
            _remainingLife = maxLifetime;
            _remainingPierce = pierceCount;
            _active = true;

            Transform t = Target;
            t.position = position;
            if (use2D)
            {
                float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
                t.rotation = Quaternion.Euler(0f, 0f, angle);
            }
            else
            {
                t.forward = _direction;
            }

            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public override void OnGet() => OnSpawned();
        public override void OnReturn() => OnDespawned();

        public void OnSpawned()
        {
            _active = false;
            _remainingLife = maxLifetime;
            _remainingPierce = pierceCount;
        }

        public void OnDespawned()
        {
            _active = false;
            _damage = default;
            _remainingLife = 0f;
        }

        private void Update()
        {
            if (!_active) return;

            float dt = Time.deltaTime;
            if (!(dt > 0f)) return;

            Target.position += _direction * (speed * dt);
            _remainingLife -= dt;
            if (_remainingLife <= 0f)
                Finish();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (use2D || !_active || other == null) return;
            HandleHit(other, other.gameObject.layer);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!use2D || !_active || other == null) return;
            HandleHit(other, other.gameObject.layer);
        }

        private void HandleHit(Component hitComponent, int layer)
        {
            if ((hitLayers.value & (1 << layer)) == 0) return;

            IDamageable damageable = hitComponent.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                if (!damageable.IsAlive) return;
                damageable.TakeDamage(in _damage);
            }

            Hit?.Invoke(this, hitComponent);

            if (_remainingPierce > 0)
            {
                _remainingPierce--;
                return;
            }

            Finish();
        }

        private void Finish()
        {
            if (!_active) return;
            _active = false;
            if (OwnerPool != null) ReturnToPool();
            else gameObject.SetActive(false);
        }
    }
}

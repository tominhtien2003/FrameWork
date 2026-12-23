using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Backend di chuyển 2D (mặt phẳng XY, giữ nguyên Z) cho MovementController.
    /// Tự dùng Rigidbody2D nếu có, hoặc cập nhật Transform trực tiếp khi không có Rigidbody2D.
    /// </summary>
    [AddComponentMenu("FrameWork/Movement/Steering 2D Movement")]
    [DisallowMultipleComponent]
    public sealed class Steering2DMovement : MovementSystem
    {
        [SerializeField, Min(0.001f)] private float speed = 5f;
        [SerializeField, Min(0f)] private float stopDistance = 0.05f;
        [SerializeField] private bool rotateTowardsDirection;
        [SerializeField] private float rotationOffsetDegrees;
        [SerializeField] private bool useRigidbody2D = true;
        [SerializeField] private bool useUnscaledTime;

        private Transform _cachedTransform;
        private Rigidbody2D _body2D;
        private Vector2 _destination;
        private MovementStatus _status = MovementStatus.Idle;

        public float Speed
        {
            get => speed;
            set => speed = IsFinite(value) && value > 0f ? value : 0.001f;
        }

        public float StopDistance
        {
            get => stopDistance;
            set => stopDistance = IsFinite(value) && value >= 0f ? value : 0f;
        }

        public override MovementStatus Status => !CanMove ? MovementStatus.Unavailable : _status;

        private Transform Target => _cachedTransform != null ? _cachedTransform : (_cachedTransform = transform);

        private void Awake()
        {
            _cachedTransform = transform;
            if (useRigidbody2D) _body2D = GetComponent<Rigidbody2D>();
        }

        protected override bool TryMoveTo(Vector3 destination)
        {
            if (!IsFinite(speed) || speed <= 0f) return false;
            _destination = new Vector2(destination.x, destination.y);

            Vector2 current = GetCurrentPosition2D();
            if ((_destination - current).sqrMagnitude <= stopDistance * stopDistance)
            {
                _status = MovementStatus.Arrived;
                ClearBodyVelocity();
                return true;
            }

            _status = MovementStatus.Moving;
            return true;
        }

        protected override bool TryWarp(Vector3 position)
        {
            Stop();
            Vector3 current = Target.position;
            Vector3 next = new Vector3(position.x, position.y, current.z);
            if (_body2D != null && useRigidbody2D)
                _body2D.position = new Vector2(next.x, next.y);
            Target.position = next;
            _status = MovementStatus.Idle;
            return true;
        }

        public override void Stop()
        {
            ClearBodyVelocity();
            _status = MovementStatus.Idle;
        }

        protected override void ApplyPlayback()
        {
            if (Paused) ClearBodyVelocity();
        }

        private void Update()
        {
            if (useRigidbody2D && _body2D != null) return;
            Step(useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime, useBody: false);
        }

        private void FixedUpdate()
        {
            if (!useRigidbody2D || _body2D == null) return;
            Step(Time.fixedDeltaTime, useBody: true);
        }

        private void Step(float deltaTime, bool useBody)
        {
            if (!CanMove || Paused || _status != MovementStatus.Moving) return;
            if (!(deltaTime > 0f) || float.IsInfinity(deltaTime)) return;

            Vector2 current = GetCurrentPosition2D();
            Vector2 delta = _destination - current;
            float sqrDist = delta.sqrMagnitude;
            float stopSqr = stopDistance * stopDistance;

            if (sqrDist <= stopSqr)
            {
                SetPosition2D(_destination, useBody);
                ClearBodyVelocity();
                _status = MovementStatus.Arrived;
                return;
            }

            float dist = Mathf.Sqrt(sqrDist);
            Vector2 dir = delta / dist;
            float maxStep = speed * SpeedScale * deltaTime;

            if (maxStep >= dist)
            {
                SetPosition2D(_destination, useBody);
                ClearBodyVelocity();
                _status = MovementStatus.Arrived;
            }
            else
            {
                Vector2 next = current + dir * maxStep;
                SetPosition2D(next, useBody);
                if (rotateTowardsDirection)
                {
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + rotationOffsetDegrees;
                    if (useBody && _body2D != null) _body2D.MoveRotation(angle);
                    else Target.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        private Vector2 GetCurrentPosition2D()
        {
            if (useRigidbody2D && _body2D != null) return _body2D.position;
            Vector3 p = Target.position;
            return new Vector2(p.x, p.y);
        }

        private void SetPosition2D(Vector2 pos, bool useBody)
        {
            if (useBody && _body2D != null)
            {
                _body2D.MovePosition(pos);
            }
            else
            {
                Vector3 current = Target.position;
                Target.position = new Vector3(pos.x, pos.y, current.z);
            }
        }

        private void ClearBodyVelocity()
        {
            if (_body2D != null)
            {
#if UNITY_6000_0_OR_NEWER
                _body2D.linearVelocity = Vector2.zero;
#else
                _body2D.velocity = Vector2.zero;
#endif
            }
        }
    }
}

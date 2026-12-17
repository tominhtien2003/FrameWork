using UnityEngine;
using UnityEngine.Pool;

namespace FrameWork
{
    /// <summary>Routes movement commands to the backend selected on this GameObject.</summary>
    [AddComponentMenu("FrameWork/Movement/Movement Controller")]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class MovementController : MonoBehaviour
    {
        [SerializeField] private MovementSystem movementSystem;

        private float speedMultiplier = 1f;
        public bool IsPaused { get; private set; }
        public float SpeedMultiplier
        {
            get => speedMultiplier;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value)) throw new System.ArgumentOutOfRangeException(nameof(value));
                speedMultiplier = value;
                ApplyPlayback();
            }
        }

        public void Pause() { IsPaused = true; ApplyPlayback(); }
        public void Resume() { IsPaused = false; ApplyPlayback(); }

        private void ApplyPlayback()
        {
            if (movementSystem != null) movementSystem.SetPlayback(IsPaused, speedMultiplier);
        }

        public MovementSystem ActiveSystem => movementSystem;
        public Vector3 Position => transform.position;
        public MovementStatus Status => CanMove ? movementSystem.Status : MovementStatus.Unavailable;

        private bool CanMove => isActiveAndEnabled && movementSystem != null && movementSystem.isActiveAndEnabled;

        internal ulong CommandVersion { get; private set; }

        public bool MoveTo(Vector3 destination)
        {
            if (!CanMove || !movementSystem.MoveTo(destination)) return false;
            CommandVersion++;
            return true;
        }

        public bool Dash(Vector3 direction, float distance) =>
            distance > 0 && !float.IsInfinity(distance) && direction.sqrMagnitude > 0.000001f &&
            MoveTo(Position + direction.normalized * distance);

        public bool Knockback(Vector3 origin, float distance) => Dash(Position - origin, distance);

        public bool FollowTarget(Transform target, float stopDistance = 0)
        {
            if (target == null || !(stopDistance >= 0) || float.IsInfinity(stopDistance)) return false;
            var delta = target.position - Position;
            if (delta.sqrMagnitude <= stopDistance * stopDistance) { Stop(); return true; }
            return MoveTo(target.position - delta.normalized * stopDistance);
        }

        public bool Orbit(Transform center, float radius, float angleDegrees)
        {
            if (center == null || !(radius > 0)) return false;
            return MoveTo(center.position + Quaternion.AngleAxis(angleDegrees, Vector3.up) * Vector3.forward * radius);
        }

        public bool Warp(Vector3 position)
        {
            if (!CanMove || !movementSystem.Warp(position)) return false;
            CommandVersion++;
            return true;
        }

        public void Stop()
        {
            CommandVersion++;
            if (movementSystem != null) movementSystem.Stop();
        }

        /// <summary>Stops the old backend and assigns another on the same GameObject. Null detaches it.</summary>
        public bool SetSystem(MovementSystem system)
        {
            if (system != null && system.gameObject != gameObject) return false;
            if (movementSystem == system) return true;
            CommandVersion++;
            if (movementSystem != null) movementSystem.SetControl(false);
            movementSystem = system;
            if (movementSystem != null) movementSystem.SetControl(isActiveAndEnabled);
            ApplyPlayback();
            return true;
        }

        private void Awake()
        {
            if (movementSystem != null && movementSystem.gameObject != gameObject)
            {
                Debug.LogWarning("MovementController requires a movement system on the same GameObject.", this);
                movementSystem = null;
            }

            var systems = ListPool<MovementSystem>.Get();
            try
            {
                GetComponents(systems);
                for (int i = 0; i < systems.Count; i++)
                {
                    MovementSystem system = systems[i];
                    if (system != null) system.SetControl(system == movementSystem && isActiveAndEnabled);
                }
            }
            finally { ListPool<MovementSystem>.Release(systems); }
        }

        private void Reset() => movementSystem = GetComponent<MovementSystem>();

        private void OnEnable()
        {
            if (movementSystem != null) movementSystem.SetControl(true);
            ApplyPlayback();
        }

        private void OnDisable()
        {
            if (movementSystem != null) movementSystem.SetControl(false);
        }
    }
}

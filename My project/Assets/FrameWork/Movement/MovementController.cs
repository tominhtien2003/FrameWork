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

        public MovementSystem ActiveSystem => movementSystem;
        public Vector3 Position => transform.position;
        public MovementStatus Status => CanMove ? movementSystem.Status : MovementStatus.Unavailable;

        private bool CanMove => isActiveAndEnabled && movementSystem != null && movementSystem.isActiveAndEnabled;

        public bool MoveTo(Vector3 destination) => CanMove && movementSystem.MoveTo(destination);
        public bool Warp(Vector3 position) => CanMove && movementSystem.Warp(position);

        public void Stop()
        {
            if (movementSystem != null) movementSystem.Stop();
        }

        /// <summary>Stops the old backend and assigns another on the same GameObject. Null detaches it.</summary>
        public bool SetSystem(MovementSystem system)
        {
            if (system != null && system.gameObject != gameObject) return false;
            if (movementSystem == system) return true;
            if (movementSystem != null) movementSystem.SetControl(false);
            movementSystem = system;
            if (movementSystem != null) movementSystem.SetControl(isActiveAndEnabled);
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
        }

        private void OnDisable()
        {
            if (movementSystem != null) movementSystem.SetControl(false);
        }
    }
}

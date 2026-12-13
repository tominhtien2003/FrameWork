using UnityEngine;
using UnityEngine.AI;

namespace FrameWork
{
    /// <summary>Movement driven by Unity's NavMeshAgent.</summary>
    [AddComponentMenu("FrameWork/Movement/NavMesh Movement")]
    [RequireComponent(typeof(NavMeshAgent))]
    [DisallowMultipleComponent]
    public sealed class NavMeshMovement : MovementSystem
    {
        [Tooltip("Bỏ qua đích gần giống yêu cầu đang chạy. Đặt 0 để chỉ bỏ qua đích trùng hoàn toàn.")]
        [SerializeField, Min(0f)] private float destinationThreshold = 0.15f;
        [SerializeField, Min(0f)] private float arrivalTolerance = 0.05f;

        private NavMeshAgent agent;
        private Vector3 destination;
        private float baseSpeed;
        private bool resetOnEnable;
        private bool restoreAgent;
        private MovementStatus requestStatus;

        public override MovementStatus Status => CanMove && IsBound
            ? ReadPathStatus()
            : MovementStatus.Unavailable;

        private bool IsBound => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            requestStatus = MovementStatus.Idle;
        }

        private void OnEnable()
        {
            if (CanMove && resetOnEnable && IsBound) Halt();
        }

        protected override void OnControlChanged(bool value)
        {
            // A controller can select its backend before this component's Awake.
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (!value)
            {
                restoreAgent = agent.enabled;
                if (restoreAgent) agent.enabled = false;
            }
            else if (restoreAgent)
            {
                restoreAgent = false;
                agent.enabled = true;
                if (resetOnEnable && IsBound) Halt();
            }
        }

        protected override bool TryMoveTo(Vector3 position)
        {
            if (!IsBound) return false;

            float threshold = Mathf.Max(0f, destinationThreshold);
            if (requestStatus == MovementStatus.Pending && (position - destination).sqrMagnitude <= threshold * threshold)
            {
                MovementStatus status = ReadPathStatus();
                if (status is MovementStatus.Pending or MovementStatus.Moving or MovementStatus.PartialPath ||
                    (status == MovementStatus.Arrived && position.Equals(destination))) return true;
            }

            if (requestStatus != MovementStatus.Pending) baseSpeed = agent.speed;
            if (!agent.SetDestination(position))
            {
                agent.speed = baseSpeed;
                Halt();
                requestStatus = MovementStatus.Unreachable;
                return false;
            }

            destination = position;
            resetOnEnable = false;
            requestStatus = MovementStatus.Pending;
            ApplyPlayback();
            return true;
        }

        protected override bool TryWarp(Vector3 position)
        {
            if (!IsBound || !agent.Warp(position)) return false;
            Stop();
            return true;
        }

        protected override void ApplyPlayback()
        {
            if (requestStatus != MovementStatus.Pending || !IsBound) return;
            agent.speed = baseSpeed * SpeedScale;
            agent.isStopped = Paused;
        }

        public override void Stop()
        {
            // Once stopped, the inactive backend no longer owns the agent's movement command.
            if (requestStatus == MovementStatus.Pending || resetOnEnable)
            {
                if (agent != null) agent.speed = baseSpeed;
                resetOnEnable = !IsBound;
                if (!resetOnEnable) Halt();
            }
            requestStatus = MovementStatus.Idle;
        }

        private MovementStatus ReadPathStatus()
        {
            if (requestStatus != MovementStatus.Pending) return requestStatus;
            if (agent.pathPending) return MovementStatus.Pending;

            float stoppingRange = agent.stoppingDistance + Mathf.Max(0f, arrivalTolerance);
            if (!agent.hasPath)
                return (agent.nextPosition - destination).sqrMagnitude <= stoppingRange * stoppingRange
                    ? MovementStatus.Arrived
                    : MovementStatus.Unreachable;

            switch (agent.pathStatus)
            {
                case NavMeshPathStatus.PathPartial:
                    return MovementStatus.PartialPath;
                case NavMeshPathStatus.PathInvalid:
                    return MovementStatus.Unreachable;
                default:
                    return agent.remainingDistance <= stoppingRange ? MovementStatus.Arrived : MovementStatus.Moving;
            }
        }

        private void Halt()
        {
            // ResetPath would complete an active OffMeshLink and move the agent instantly.
            if (!agent.isOnOffMeshLink) agent.ResetPath();
            // ResetPath clears isStopped on Unity 6.
            agent.isStopped = true;
            resetOnEnable = false;
        }
    }
}

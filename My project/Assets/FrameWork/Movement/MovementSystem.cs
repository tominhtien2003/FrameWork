using UnityEngine;

namespace FrameWork
{
    public enum MovementStatus
    {
        Unavailable,
        Idle,
        Pending,
        Moving,
        Arrived,
        PartialPath,
        Unreachable
    }

    /// <summary>Movement backend for one GameObject. Commands take world-space positions.</summary>
    public abstract class MovementSystem : MonoBehaviour
    {
        private bool hasControl = true;

        protected bool CanMove => hasControl && isActiveAndEnabled;
        protected bool Paused { get; private set; }
        protected float SpeedScale { get; private set; } = 1f;

        internal void SetPlayback(bool paused, float scale)
        {
            Paused = paused;
            SpeedScale = scale;
            ApplyPlayback();
        }

        protected virtual void ApplyPlayback() { }
        public abstract MovementStatus Status { get; }

        public bool MoveTo(Vector3 destination) => CanMove && IsFinite(destination) && TryMoveTo(destination);
        public bool Warp(Vector3 position) => CanMove && IsFinite(position) && TryWarp(position);
        public abstract void Stop();

        internal void SetControl(bool value)
        {
            if (hasControl == value) return;
            hasControl = value;
            if (!value) Stop();
            OnControlChanged(value);
        }

        protected abstract bool TryMoveTo(Vector3 destination);
        protected abstract bool TryWarp(Vector3 position);

        protected virtual void OnControlChanged(bool value) { }
        protected virtual void OnDisable() => Stop();

        protected static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        protected static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

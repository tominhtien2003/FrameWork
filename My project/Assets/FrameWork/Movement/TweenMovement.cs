using System;
using PrimeTween;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Tweens the object's position in a straight line through PrimeTween.</summary>
    [AddComponentMenu("FrameWork/Movement/Tween Movement")]
    [DisallowMultipleComponent]
    public sealed class TweenMovement : MovementSystem
    {
        [SerializeField, Min(0.001f)] private float speed = 5f;
        [SerializeField] private Ease ease = Ease.Linear;
        [SerializeField] private bool useUnscaledTime;

        private static readonly Action<TweenMovement> OnTweenCompleted = movement => movement.Complete();

        private Transform cachedTransform;
        private Tween tween;
        private Vector3 destination;
        private MovementStatus status = MovementStatus.Idle;

        private Transform Target => cachedTransform ??= transform;

        public override MovementStatus Status
        {
            get
            {
                if (!CanMove) return MovementStatus.Unavailable;
                return status == MovementStatus.Moving && !tween.isAlive ? MovementStatus.Idle : status;
            }
        }

        protected override bool TryMoveTo(Vector3 position)
        {
            if (!IsFinite(speed) || speed <= 0f) return false;
            if (tween.isAlive && position.Equals(destination)) return true;
            return MoveToOver(position, Vector3.Distance(Target.position, position) / speed);
        }

        /// <summary>Moves in an explicit number of seconds. A duration of zero places the object immediately.</summary>
        public bool MoveToOver(Vector3 position, float duration)
        {
            if (!CanMove || !IsFinite(position) || !IsFinite(duration) || duration < 0f) return false;

            Stop();
            destination = position;
            Transform target = Target;
            Vector3 start = target.position;
            if (duration == 0f || start.Equals(position))
            {
                target.position = position;
                status = MovementStatus.Arrived;
                return true;
            }

            status = MovementStatus.Moving;
            tween = Tween.Position(target, start, position, duration, ease == Ease.Custom ? Ease.Linear : ease,
                    useUnscaledTime: useUnscaledTime)
                .OnComplete(this, OnTweenCompleted);
            ApplyPlayback();
            return tween.isAlive || status == MovementStatus.Arrived;
        }

        protected override bool TryWarp(Vector3 position)
        {
            Stop();
            Target.position = position;
            return true;
        }

        public override void Stop()
        {
            if (tween.isAlive) tween.Stop();
            tween = default;
            status = MovementStatus.Idle;
        }

        protected override void ApplyPlayback()
        {
            if (!tween.isAlive) return;
            tween.timeScale = SpeedScale;
            tween.isPaused = Paused;
        }

        private void Complete()
        {
            tween = default;
            status = MovementStatus.Arrived;
        }
    }
}

using UnityEngine;

namespace FrameWork
{
    public enum InputProfile
    {
        Pointer = 0,
        TapDragSwipe = 1,
        Joystick = 2
    }

    public enum SwipeDirection
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4
    }

    public readonly struct PointerSample
    {
        public readonly bool IsActive;
        public readonly bool IsDown;
        public readonly bool IsUp;
        public readonly Vector2 ScreenPosition;
        public readonly Vector2 Delta;

        public PointerSample(bool isActive, bool isDown, bool isUp, Vector2 screenPosition, Vector2 delta)
        {
            IsActive = isActive;
            IsDown = isDown;
            IsUp = isUp;
            ScreenPosition = screenPosition;
            Delta = delta;
        }
    }

    public readonly struct SwipeEvent
    {
        public readonly Vector2 StartPosition;
        public readonly Vector2 EndPosition;
        public readonly SwipeDirection Direction;
        public readonly float Distance;
        public readonly float Duration;

        public SwipeEvent(Vector2 startPosition, Vector2 endPosition, SwipeDirection direction, float distance, float duration)
        {
            StartPosition = startPosition;
            EndPosition = endPosition;
            Direction = direction;
            Distance = distance;
            Duration = duration;
        }
    }

    public readonly struct InputSnapshot
    {
        public readonly Vector2 Move;
        public readonly PointerSample Pointer;
        public readonly SwipeEvent Swipe;
        public readonly bool HasSwipe;
        public readonly bool ConfirmPressed;
        public readonly bool CancelPressed;
        public readonly bool PausePressed;

        public InputSnapshot(
            Vector2 move,
            PointerSample pointer,
            SwipeEvent swipe,
            bool hasSwipe,
            bool confirmPressed,
            bool cancelPressed,
            bool pausePressed)
        {
            Move = move;
            Pointer = pointer;
            Swipe = swipe;
            HasSwipe = hasSwipe;
            ConfirmPressed = confirmPressed;
            CancelPressed = cancelPressed;
            PausePressed = pausePressed;
        }
    }

    /// <summary>Hợp đồng đọc input thống nhất, không cấp phát GC mỗi frame.</summary>
    public interface IInputReader
    {
        InputProfile Profile { get; set; }
        InputSnapshot Current { get; }
        void Poll(float unscaledDeltaTime);
        void ResetState();
    }
}

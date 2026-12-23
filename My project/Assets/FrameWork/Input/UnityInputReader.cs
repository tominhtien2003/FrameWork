using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FrameWork
{
    /// <summary>
    /// Đọc input thống nhất cho cả Legacy Input Manager và New Input System.
    /// Hỗ trợ 3 profile cơ bản: Pointer, TapDragSwipe và Joystick (nhận VirtualMove từ UI).
    /// </summary>
    public sealed class UnityInputReader : IInputReader
    {
        public InputProfile Profile { get; set; }
        public InputSnapshot Current { get; private set; }

        public float SwipeMinDistance { get; set; } = 48f;
        public float SwipeMaxDuration { get; set; } = 0.6f;

        /// <summary>Vector di chuyển từ Virtual Joystick UI (ghi đè bàn phím nếu có độ lớn &gt; 0).</summary>
        public Vector2 VirtualMove { get; set; }

        private bool _pointerTracking;
        private Vector2 _pointerStart;
        private Vector2 _lastPointerPos;
        private float _pointerHoldDuration;

        public UnityInputReader(InputProfile profile = InputProfile.Pointer)
        {
            Profile = profile;
        }

        public void ResetState()
        {
            _pointerTracking = false;
            _pointerStart = Vector2.zero;
            _lastPointerPos = Vector2.zero;
            _pointerHoldDuration = 0f;
            VirtualMove = Vector2.zero;
            Current = default;
        }

        public void Poll(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime < 0f || float.IsNaN(unscaledDeltaTime) || float.IsInfinity(unscaledDeltaTime))
                unscaledDeltaTime = 0f;

            Vector2 move = VirtualMove.sqrMagnitude > 0.0001f ? Vector2.ClampMagnitude(VirtualMove, 1f) : ReadMoveVector();
            bool confirm = ReadConfirmPressed();
            bool cancel = ReadCancelPressed();
            bool pause = ReadPausePressed();

            PointerSample pointer = ReadPointer();
            SwipeEvent swipe = default;
            bool hasSwipe = false;

            if (pointer.IsDown)
            {
                _pointerTracking = true;
                _pointerStart = pointer.ScreenPosition;
                _pointerHoldDuration = 0f;
            }
            else if (_pointerTracking && pointer.IsActive)
            {
                _pointerHoldDuration += unscaledDeltaTime;
            }

            if (pointer.IsUp && _pointerTracking)
            {
                Vector2 delta = pointer.ScreenPosition - _pointerStart;
                float dist = delta.magnitude;
                if (Profile == InputProfile.TapDragSwipe &&
                    dist >= SwipeMinDistance &&
                    _pointerHoldDuration <= SwipeMaxDuration)
                {
                    SwipeDirection dir = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                        ? (delta.x >= 0f ? SwipeDirection.Right : SwipeDirection.Left)
                        : (delta.y >= 0f ? SwipeDirection.Up : SwipeDirection.Down);
                    swipe = new SwipeEvent(_pointerStart, pointer.ScreenPosition, dir, dist, _pointerHoldDuration);
                    hasSwipe = true;
                }
                _pointerTracking = false;
                _pointerHoldDuration = 0f;
            }

            Current = new InputSnapshot(move, pointer, swipe, hasSwipe, confirm, cancel, pause);
        }

        private PointerSample ReadPointer()
        {
            bool down = false;
            bool held = false;
            bool up = false;
            Vector2 pos = _lastPointerPos;

#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current;
            if (touch != null)
            {
                var primary = touch.primaryTouch;
                down = primary.press.wasPressedThisFrame;
                held = primary.press.isPressed;
                up = primary.press.wasReleasedThisFrame;
                if (down || held || up)
                    pos = primary.position.ReadValue();
            }
            if (!down && !held && !up)
            {
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    down = mouse.leftButton.wasPressedThisFrame;
                    held = mouse.leftButton.isPressed;
                    up = mouse.leftButton.wasReleasedThisFrame;
                    pos = mouse.position.ReadValue();
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.touchCount > 0)
            {
                var t = UnityEngine.Input.GetTouch(0);
                pos = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = !up;
            }
            else
            {
                down = UnityEngine.Input.GetMouseButtonDown(0);
                held = UnityEngine.Input.GetMouseButton(0);
                up = UnityEngine.Input.GetMouseButtonUp(0);
                pos = UnityEngine.Input.mousePosition;
            }
#endif
            Vector2 delta = (held && !down) ? (pos - _lastPointerPos) : Vector2.zero;
            _lastPointerPos = pos;
            return new PointerSample(down || held, down, up, pos, delta);
        }

        private static Vector2 ReadMoveVector()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float x = 0f, y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Vector2.ClampMagnitude(new Vector2(UnityEngine.Input.GetAxisRaw("Horizontal"), UnityEngine.Input.GetAxisRaw("Vertical")), 1f);
#else
            return Vector2.zero;
#endif
        }

        private static bool ReadConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        private static bool ReadCancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private static bool ReadPausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.pKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(KeyCode.P);
#else
            return false;
#endif
        }
    }

    /// <summary>Input reader giả lập cho unit test, bot AI hoặc replay.</summary>
    public sealed class ManualInputReader : IInputReader
    {
        public InputProfile Profile { get; set; }
        public InputSnapshot Current { get; private set; }
        private InputSnapshot _next;

        public ManualInputReader(InputProfile profile = InputProfile.Pointer)
        {
            Profile = profile;
        }

        public void SetNext(in InputSnapshot snapshot) => _next = snapshot;

        public void Poll(float unscaledDeltaTime)
        {
            Current = _next;
        }

        public void ResetState()
        {
            _next = default;
            Current = default;
        }
    }
}

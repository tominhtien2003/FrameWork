using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    public enum TransformTweenProperty { Position, Rotation, Scale, AnchoredPosition }
    public enum TweenPlayTrigger { Manual, OnEnable, Start }
    public enum TweenReplayBehaviour { Restart, Ignore }

    [Serializable]
    public sealed class TransformTweenTrack
    {
        [Tooltip("Bật để chạy track này. Tắt để bỏ qua mà không cần xóa cấu hình.")]
        public bool Enabled = true;
        [Tooltip("Thuộc tính cần tạo animation: Position = vị trí, Rotation = góc xoay, Scale = tỷ lệ, AnchoredPosition = vị trí UI theo anchors. Mỗi target chỉ được có một track cho mỗi thuộc tính; Position và AnchoredPosition không dùng chung target.")]
        public TransformTweenProperty Property;
        [Tooltip("Để trống để dùng Transform của TweenAnimator.")]
        public Transform Target;
        [Tooltip("Bật: Position và Rotation tính theo parent. Tắt: tính theo tọa độ thế giới. Scale luôn dùng local scale.")]
        public bool LocalSpace = true;
        [Tooltip("Chỉ animation trục X khi bật. Khi tắt, track không thay đổi hoặc reset X; gameplay vẫn có thể điều khiển trục này.")]
        public bool AnimateX = true;
        [Tooltip("Chỉ animation trục Y khi bật. Khi tắt, track không thay đổi hoặc reset Y; gameplay vẫn có thể điều khiển trục này.")]
        public bool AnimateY = true;
        [Tooltip("Chỉ animation trục Z khi bật. Khi tắt, track không thay đổi hoặc reset Z; gameplay vẫn có thể điều khiển trục này.")]
        public bool AnimateZ = true;
        [Tooltip("Bật: lấy From từ trạng thái trước lần Play đầu tiên. Các lần Play lại dùng cùng trạng thái gốc để tránh cộng dồn. Nhấn Reset để khôi phục và cho phép lấy lại trạng thái gốc.")]
        public bool FromCurrent = true;
        [Tooltip("Giá trị bắt đầu khi tắt From Current. Position dùng đơn vị Unity, Rotation dùng độ Euler, Scale dùng tỷ lệ theo từng trục.")]
        public Vector3 From;
        [Tooltip("To là độ lệch so với From. Rotation dùng độ Euler; Scale cộng theo từng trục.")]
        public bool Relative;
        [Tooltip("Giá trị đích khi tắt Relative; độ lệch cộng với From khi bật Relative. Ví dụ xoay thêm một vòng: Rotation, Relative bật, To Z = 360. Scale tương đối cộng, không nhân.")]
        public Vector3 To;
        [Tooltip("Số giây chờ trước khi track bắt đầu, tính từ đầu mỗi lượt animation. Các track có cùng Delay chạy đồng thời.")]
        [Min(0)] public float Delay;
        [Tooltip("Thời gian chạy track, tính bằng giây và không bao gồm Delay. Phải lớn hơn 0.")]
        [Min(0.001f)] public float Duration = 0.3f;
        [Tooltip("Đường cong tốc độ: Linear = đều, In = chậm ở đầu, Out = chậm ở cuối, InOut = chậm ở hai đầu. Default dùng OutQuad; Custom không được hỗ trợ.")]
        public Ease Ease = Ease.OutCubic;
    }

    [AddComponentMenu("FrameWork/Tween Animator")]
    [DisallowMultipleComponent]
    public sealed class TweenAnimator : MonoBehaviour
    {
        [Tooltip("Thời điểm tự chạy trong Play Mode: Manual = gọi Play bằng nút, UnityEvent hoặc code; OnEnable = mỗi lần bật component/GameObject; Start = một lần khi component bắt đầu hoạt động.")]
        [SerializeField] private TweenPlayTrigger trigger;
        [Tooltip("Khi gọi Play trong lúc đang chạy: Restart = khôi phục trạng thái gốc rồi chạy lại; Ignore = tiếp tục lượt hiện tại và bỏ qua yêu cầu mới.")]
        [SerializeField] private TweenReplayBehaviour replayBehaviour;
        [Tooltip("Bật: chạy theo thời gian thực, vẫn chạy khi Time.timeScale = 0. Tắt: tốc độ animation phụ thuộc Time.timeScale.")]
        [SerializeField] private bool useUnscaledTime = true;
        [Tooltip("Số lượt chạy toàn bộ animation: 1 = một lượt, 2 = hai lượt, -1 = lặp vô hạn. Không dùng 0 hoặc số nhỏ hơn -1. Preview luôn chỉ chạy một lượt tiến.")]
        [SerializeField] private int cycles = 1;
        [Tooltip("Bật: các lượt chạy đổi chiều tiến/lùi xen kẽ. Tắt: mỗi lượt chạy lại từ đầu. Chỉ có tác dụng khi Cycles lớn hơn 1 hoặc bằng -1.")]
        [SerializeField] private bool yoyo;
        [Tooltip("Bật: dừng và khôi phục trạng thái trước khi Play khi component/GameObject bị tắt, phù hợp object pool. Tắt: chỉ dừng và giữ trạng thái hiện tại. Preview luôn khôi phục.")]
        [SerializeField] private bool resetOnDisable = true;
        [Tooltip("Danh sách animation cho các target. Mỗi track điều khiển một thuộc tính; dùng Delay để sắp thời điểm chạy. Thời lượng một lượt bằng Delay + Duration lớn nhất trong các track đang bật.")]
        [SerializeField] private List<TransformTweenTrack> tracks = new List<TransformTweenTrack>();
        [Tooltip("Gọi một lần khi chạy xong tất cả lượt trong Play Mode. Không gọi khi Stop, Reset, disable hoặc Preview trong Edit Mode. Lặp vô hạn sẽ không gọi sự kiện này.")]
        [SerializeField] private UnityEvent onComplete = new UnityEvent();

        private readonly List<TrackState> states = new List<TrackState>();
        private Tween clock;
        public bool IsPlaying => clock.isAlive;
        /// <summary>Changes whenever playback is stopped or restarted, so external owners cannot stop a newer run.</summary>
        public uint PlaybackVersion { get; private set; }
        public float Duration { get; private set; }

#if UNITY_EDITOR
        public static event Action<TweenAnimator> PreviewRequested;
        public static event Action<TweenAnimator> PreviewStopRequested;
#endif

        private static readonly HashSet<Ease> ValidEases = new HashSet<Ease>((Ease[])Enum.GetValues(typeof(Ease)));

        private struct TrackState
        {
            public Transform Target;
            public RectTransform Rect;
            public TransformTweenProperty Property;
            public bool Local;
            public bool AnimateX, AnimateY, AnimateZ;
            public Vector3 Original, From, To;
            public float Delay, Duration;
            public Ease Ease;
        }

        private void OnEnable()
        {
            if (Application.isPlaying && trigger == TweenPlayTrigger.OnEnable) Play();
        }

        private void Start()
        {
            if (trigger == TweenPlayTrigger.Start) Play();
        }

        [FrameWork.Button("Play")]
        public void Play()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (IsPlaying && replayBehaviour == TweenReplayBehaviour.Ignore) return;
            ResetAnimation();
            if (!Prepare()) return;
            clock = Tween.Custom(this, 0f, Duration, Duration,
                (owner, time) => owner.Evaluate(time), Ease.Linear,
                cycles: cycles, cycleMode: yoyo ? CycleMode.Yoyo : CycleMode.Restart,
                useUnscaledTime: useUnscaledTime)
                .OnComplete(this, owner => owner.onComplete.Invoke());
        }

        [FrameWork.Button("Preview")]
        public void Preview()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) PreviewRequested?.Invoke(this);
            else Play();
#else
            Play();
#endif
        }

        [FrameWork.Button("Stop")]
        public void Stop()
        {
            PlaybackVersion = unchecked(PlaybackVersion + 1);
            if (PlaybackVersion == 0) PlaybackVersion = 1;
#if UNITY_EDITOR
            if (!Application.isPlaying) PreviewStopRequested?.Invoke(this);
#endif
            if (clock.isAlive) clock.Stop();
        }

        [FrameWork.Button("Reset")]
        public void ResetAnimation()
        {
            Stop();
            Restore();
        }

        /// <summary>Captures a stable baseline. Conflicting tracks are rejected before playback.</summary>
        public bool Prepare()
        {
            if (IsPlaying) return false;
            states.Clear();
            Duration = 0;
            if (cycles == 0 || cycles < -1) return Invalid("Cycles phải là -1 hoặc lớn hơn 0.");
            foreach (var track in tracks)
            {
                if (track == null || !track.Enabled || (!track.AnimateX && !track.AnimateY && !track.AnimateZ)) continue;
                if (!Finite(track.Delay) || track.Delay < 0 || !Finite(track.Duration) || track.Duration <= 0 ||
                    !Finite(track.From) || !Finite(track.To) || !Finite(track.Delay + track.Duration) ||
                    (uint)track.Property > (uint)TransformTweenProperty.AnchoredPosition || !ValidEases.Contains(track.Ease) || track.Ease == Ease.Custom)
                    return Invalid("Track có giá trị không hợp lệ. Duration phải lớn hơn 0.");
                Transform target = track.Target != null ? track.Target : transform;
                RectTransform rect = target as RectTransform;
                if (track.Property == TransformTweenProperty.AnchoredPosition && rect == null)
                    return Invalid("AnchoredPosition yêu cầu target là RectTransform.");
                // Reject all duplicate properties, including non-overlapping tracks: their From values are captured together.
                foreach (var state in states)
                    if (state.Target == target && (state.Property == track.Property ||
                        ((state.Property == TransformTweenProperty.Position || state.Property == TransformTweenProperty.AnchoredPosition) &&
                         (track.Property == TransformTweenProperty.Position || track.Property == TransformTweenProperty.AnchoredPosition))))
                        return Invalid("Mỗi target chỉ được có một track cho mỗi thuộc tính.");
                var next = new TrackState {
                    Target = target, Rect = rect, Property = track.Property, Local = track.LocalSpace,
                    AnimateX = track.AnimateX, AnimateY = track.AnimateY, AnimateZ = track.AnimateZ,
                    Delay = track.Delay, Duration = track.Duration,
                    Ease = track.Ease == Ease.Default ? Ease.OutQuad : track.Ease
                };
                next.Original = Read(next);
                next.From = track.FromCurrent ? next.Original : track.From;
                next.To = track.Relative ? next.From + track.To : track.To;
                states.Add(next);
                Duration = Mathf.Max(Duration, track.Delay + track.Duration);
            }
            return states.Count > 0;
        }

        private bool Invalid(string message)
        {
            states.Clear();
            Duration = 0;
            Debug.LogWarning(message, this);
            return false;
        }

        /// <summary>Shared sampling for PrimeTween playback and the Editor preview clock.</summary>
        public void Evaluate(float time)
        {
            foreach (var state in states)
            {
                if (state.Target == null) continue;
                // Reset delayed tracks on every cycle; do not leave values from the preceding cycle.
                if (time < state.Delay) { Write(state, state.Original); continue; }
                float progress = Mathf.Clamp01((time - state.Delay) / state.Duration);
                Write(state, Vector3.LerpUnclamped(state.From, state.To, Easing.Evaluate(progress, state.Ease)));
            }
        }

        public void Restore()
        {
            if (IsPlaying) Stop();
            foreach (var state in states)
                if (state.Target != null) Write(state, state.Original);
            states.Clear();
        }

        public void CollectTargets(List<Transform> result)
        {
            foreach (var state in states)
                if (state.Target != null && !result.Contains(state.Target)) result.Add(state.Target);
        }

        private static Vector3 Read(in TrackState state)
        {
            switch (state.Property)
            {
                case TransformTweenProperty.AnchoredPosition: return state.Rect.anchoredPosition3D;
                case TransformTweenProperty.Position: return state.Local ? state.Target.localPosition : state.Target.position;
                case TransformTweenProperty.Rotation: return state.Local ? state.Target.localEulerAngles : state.Target.eulerAngles;
                default: return state.Target.localScale;
            }
        }

        private static void Write(in TrackState state, Vector3 value)
        {
            // Merge with the current pose on every write, including Reset, so gameplay owns unselected axes.
            if (!state.AnimateX || !state.AnimateY || !state.AnimateZ)
            {
                Vector3 current = Read(state);
                if (!state.AnimateX) value.x = current.x;
                if (!state.AnimateY) value.y = current.y;
                if (!state.AnimateZ) value.z = current.z;
            }
            switch (state.Property)
            {
                case TransformTweenProperty.AnchoredPosition:
                    state.Rect.anchoredPosition3D = value;
                    break;
                case TransformTweenProperty.Position:
                    if (state.Local) state.Target.localPosition = value; else state.Target.position = value;
                    break;
                case TransformTweenProperty.Rotation:
                    if (state.Local) state.Target.localEulerAngles = value; else state.Target.eulerAngles = value;
                    break;
                default: state.Target.localScale = value; break;
            }
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);

        private void OnDisable()
        {
            Stop();
            if (!Application.isPlaying || resetOnDisable) Restore();
        }
    }
}

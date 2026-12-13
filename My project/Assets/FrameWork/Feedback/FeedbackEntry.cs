using System;
using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    public enum FeedbackType { Audio, Tween, Vfx, Haptic, Event }
    public enum FeedbackTrigger { Manual, OnEnable, Start }
    public enum FeedbackReplay { Ignore, Restart }
    public enum FeedbackVfxMode { Instantiate, Pool, Placed }
    public enum FeedbackVfxEnd { ParticlesFinished, Duration }
    public enum FeedbackPlacedMode { PlayParticles, SetActive }
    public enum FeedbackHaptic { Light, Medium, Heavy }

    [Serializable]
    public sealed class FeedbackEntry
    {
        [Tooltip("Tên gợi nhớ cho entry, ví dụ Hit Sound hoặc Coin Burst.")]
        public string Label;
        [Tooltip("Tắt để bỏ qua entry mà vẫn giữ cấu hình.")]
        public bool Enabled = true;
        [Tooltip("Chọn loại phản hồi. Inspector chỉ hiện cấu hình của loại này.")]
        public FeedbackType Type;
        [Min(0), Tooltip("Thời gian chờ tính từ lúc Feedback nhận Play. Entry cùng Delay chạy đồng thời.")]
        public float Delay;

        [Tooltip("Âm thanh SFX phát qua AudioManager hiện có. Cần AudioManager trong scene và nguồn SFX.")]
        public AudioClip Clip;
        [Range(0, 1), Tooltip("Âm lượng riêng của entry. Vẫn tuân theo mute và AudioMixer của AudioManager.")]
        public float Volume = 1;
        [Range(0.01f, 3), Tooltip("Cao độ và tốc độ phát âm thanh. 1 là tốc độ gốc.")]
        public float Pitch = 1;

        [Tooltip("TweenAnimator cần chạy. Feedback chỉ dừng lượt do nó khởi động; bỏ qua nếu target đang chạy.")]
        public TweenAnimator Tween;

        [Tooltip("Instantiate: tạo rồi hủy. Pool: mượn rồi trả về FeedbackVfxPool. Placed: dùng object đã đặt sẵn.")]
        public FeedbackVfxMode VfxMode;
        [Tooltip("Prefab có component FeedbackVfx. Chỉ dùng khi chọn Instantiate.")]
        public FeedbackVfx Prefab;
        [Tooltip("Pool VFX dùng lại ComponentPool của framework. Hết chỗ thì bỏ qua, không tự chuyển sang Instantiate.")]
        public FeedbackVfxPool Pool;
        [Tooltip("Placed có thể chạy lại ParticleSystem, hoặc bật/tắt một GameObject.")]
        public FeedbackPlacedMode PlacedMode;
        [Tooltip("FeedbackVfx đã đặt sẵn trong scene. Nên dành riêng cho Feedback này, tắt Play On Awake trên ParticleSystem.")]
        public FeedbackVfx PlacedVfx;
        [Tooltip("Object đặt sẵn cần bật. Nên để tắt ban đầu. Khi kết thúc sẽ khôi phục activeSelf ban đầu.")]
        public GameObject PlacedObject;
        [Tooltip("Điểm phát VFX. Bỏ trống để dùng Transform của Feedback. Không áp dụng cho Placed.")]
        public Transform Anchor;
        [Tooltip("Độ lệch vị trí theo hệ trục của Anchor, không phải tọa độ thế giới.")]
        public Vector3 PositionOffset;
        [Tooltip("Độ lệch góc Euler so với Anchor, tính bằng độ.")]
        public Vector3 RotationOffset;
        [Tooltip("Bật để VFX đi theo Anchor. Tắt để giữ vị trí và góc tại thời điểm phát.")]
        public bool FollowAnchor;
        [Tooltip("Particles Finished: chờ mọi hạt kết thúc, không dùng cho particle lặp. Duration: dừng sau thời gian nhập tay.")]
        public FeedbackVfxEnd EndMode;
        [Min(0.01f), Tooltip("Thời gian giữ hiệu ứng khi chọn Duration, hoặc Placed/Set Active. Hết thời gian sẽ thu hồi.")]
        public float Duration = 1;
        [Min(0.01f), Tooltip("Giới hạn chờ Particles Finished, phòng VFX không kết thúc. Khi hết giới hạn sẽ dừng và thu hồi.")]
        public float MaxLifetime = 10;

        [Tooltip("Mức rung qua HapticManager. Tôn trọng cài đặt rung của người chơi; không rung trong Editor.")]
        public FeedbackHaptic Haptic;
        [Tooltip("Hành động riêng của game. Chạy một lần khi tới Delay. Stop không hoàn tác hành động đã gọi.")]
        public UnityEvent Action = new UnityEvent();

        // Preserve delayed playback when the caller changes the original entry.
        internal void CopyFrom(FeedbackEntry source)
        {
            Label = source.Label;
            Enabled = source.Enabled;
            Type = source.Type;
            Delay = source.Delay;
            Clip = source.Clip;
            Volume = source.Volume;
            Pitch = source.Pitch;
            Tween = source.Tween;
            VfxMode = source.VfxMode;
            Prefab = source.Prefab;
            Pool = source.Pool;
            PlacedMode = source.PlacedMode;
            PlacedVfx = source.PlacedVfx;
            PlacedObject = source.PlacedObject;
            Anchor = source.Anchor;
            PositionOffset = source.PositionOffset;
            RotationOffset = source.RotationOffset;
            FollowAnchor = source.FollowAnchor;
            EndMode = source.EndMode;
            Duration = source.Duration;
            MaxLifetime = source.MaxLifetime;
            Haptic = source.Haptic;
            Action = source.Action;
        }
    }
}

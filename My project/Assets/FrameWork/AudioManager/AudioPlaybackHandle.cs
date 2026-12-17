using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Điều khiển đúng một lượt PlayFeedbackShot. Nguồn được tái sử dụng qua AudioManager sẽ làm handle cũ hết hiệu lực.
    /// Không điều khiển AudioSource trực tiếp trong khi Feedback đang sở hữu lượt phát.
    /// </summary>
    public readonly struct AudioPlaybackHandle
    {
        private readonly AudioManager owner;
        private readonly AudioSource source;
        private readonly AudioClip clip;
        private readonly ulong version;

        internal AudioPlaybackHandle(AudioManager owner, AudioSource source, AudioClip clip, ulong version)
        {
            this.owner = owner;
            this.source = source;
            this.clip = clip;
            this.version = version;
        }

        /// <summary>True khi lượt âm này còn phát và nguồn chưa bị AudioManager dùng cho lượt mới.</summary>
        public bool IsPlaying => owner != null && owner.IsFeedbackPlaybackPlaying(source, clip, version);

        internal bool IsPlayingOrLoading => owner != null &&
            owner.IsFeedbackPlaybackPlaying(source, clip, version, includeLoading: true);

        /// <summary>Dừng đúng lượt âm này. Handle mặc định hoặc đã hết hiệu lực không làm gì.</summary>
        public void Stop()
        {
            if (owner != null) owner.StopFeedbackPlayback(source, clip, version);
        }
    }
}

using System;
using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(menuName = "FrameWork/Feedback Library")]
    public sealed class FeedbackLibrary : ScriptableObject
    {
        [Tooltip("Mỗi preset dùng tên asset làm mã. Tên trùng sẽ bị từ chối.")]
        public FeedbackPreset[] presets = Array.Empty<FeedbackPreset>();
        public bool Play(string key, Feedback player)
        {
            if (player == null || presets == null) return false;
            FeedbackPreset match = null;
            foreach (var preset in presets)
                if (preset != null && preset.name == key)
                {
                    if (match != null) return false;
                    match = preset;
                }
            if (match == null) return false;
            player.Preset = match;
            return player.TryPlay();
        }
    }
}

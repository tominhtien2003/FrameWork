using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(menuName = "FrameWork/Feedback Preset")]
    public sealed class FeedbackPreset : ScriptableObject
    {
        public List<FeedbackEntry> Entries = new List<FeedbackEntry>();
    }
}

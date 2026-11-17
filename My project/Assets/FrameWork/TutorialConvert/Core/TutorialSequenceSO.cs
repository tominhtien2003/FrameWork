using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(fileName = "TutorialSequence_", menuName = "FrameWork/Tutorial Convert/Sequence")]
    public sealed class TutorialSequenceSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("ID dùng để lưu tiến độ. Giữ nguyên sau khi Release game.")]
        [SerializeField] private string sequenceID;

        [Header("Progress")]
        [Tooltip("Chỉ chạy một lần sau khi hoàn tất toàn bộ Sequence. Nếu bị ngắt, lần sau bắt đầu từ Step đầu tiên. Yêu cầu SequenceID duy nhất.")]
        [SerializeField] private bool playOnce = true;

        [Header("Steps")]
        [SerializeField] private List<TutorialStepData> steps = new List<TutorialStepData>();
    
        public string SequenceID => sequenceID;
        public bool PlayOnce => playOnce;
        public int StepCount => steps?.Count ?? 0;
        public IReadOnlyList<TutorialStepData> Steps => steps;

        public bool TryValidate(out string error)
        {
            error = null;
            if (playOnce && string.IsNullOrWhiteSpace(sequenceID))
                error = "PlayOnce requires a stable SequenceID.";
            else if (StepCount == 0)
                error = "Sequence requires at least one step.";
            else
            {
                for (int i = 0; i < StepCount; i++)
                {
                    var step = steps[i];
                    if (step == null || step.CompletionData == null)
                    {
                        error = $"Step {i} has no completion data.";
                        break;
                    }
                    if (!step.CompletionData.TryValidate(out string reason))
                    {
                        error = $"Step {i} ({step.StepName}): {reason}";
                        break;
                    }
                }
            }
            return error == null;
        }

        public TutorialStepData GetStep(int index)
        {
            if (steps == null || index < 0 || index >= steps.Count)
            {
                return null;
            }

            return steps[index];
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            sequenceID = sequenceID?.Trim();
        }
#endif
    }
}

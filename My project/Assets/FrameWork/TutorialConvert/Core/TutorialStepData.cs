using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace FrameWork
{
    [Serializable]
    public sealed class TutorialStepData
    {
        [Header("Identity")]
        [SerializeField] private string stepName = "New Step";

        [Header("Instruction")]
        [TextArea(2, 5)]
        [SerializeField] private string instruction;

        [Header("Target")]
        [Tooltip("Có thể để trống nếu Step không cần highlight object.")]
        [SerializeField] private TutorialTargetID targetID;

        [FormerlySerializedAs("completion")]
        [Header("Completion")]
        [SerializeField] private TutorialCompletionData completionData = new TutorialCompletionData();

        public string StepName => stepName;
        public string Instruction => instruction;
        public TutorialTargetID TargetID => targetID;
        public TutorialCompletionData CompletionData => completionData;
    }
}
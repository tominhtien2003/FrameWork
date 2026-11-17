using System;
using UnityEngine;

namespace FrameWork
{
    public enum TutorialCompletionType
    {
        Continue = 0,
        Signal = 1
    }

    [Serializable]
    public sealed class TutorialCompletionData
    {
        [SerializeField] private TutorialCompletionType type;
    
        [SerializeField] private TutorialSignal signal;

        [SerializeField, Min(1)] private int requiredCount = 1;

        public TutorialCompletionType Type => type;

        public bool TryValidate(out string error)
        {
            error = null;
            if (type != TutorialCompletionType.Continue && type != TutorialCompletionType.Signal)
                error = "Unknown completion type.";
            else if (type == TutorialCompletionType.Signal && signal == null)
                error = "Signal completion requires a signal asset.";
            else if (type == TutorialCompletionType.Signal && requiredCount < 1)
                error = "Signal count must be at least one.";
            return error == null;
        }

        public ITutorialCondition CreateRuntime(ITutorialContinueSource continueSource)
        {
            switch (type)
            {
                case TutorialCompletionType.Continue:
                    return continueSource != null ? new TutorialContinueCondition(continueSource) : null;

                case TutorialCompletionType.Signal:
                    return signal != null ? new TutorialSignalCondition(signal, requiredCount) : null;

                default:
                    return null;
            }
        }
    }
}

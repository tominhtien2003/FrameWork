using UnityEngine;

namespace FrameWork
{
    public sealed class PlayerPrefsTutorialCompletionStore : ITutorialCompletionStore
    {
        private const string KeyPrefix = "TMT.Tutorial.Completed.";

        public bool IsCompleted(string sequenceID)
        {
            return !string.IsNullOrWhiteSpace(sequenceID) && PlayerPrefs.GetInt(KeyPrefix + sequenceID, 0) == 1;
        }

        public void MarkCompleted(string sequenceID)
        {
            if (string.IsNullOrWhiteSpace(sequenceID)) return;

            PlayerPrefs.SetInt(KeyPrefix + sequenceID, 1);
            PlayerPrefs.Save();
        }
    }
}

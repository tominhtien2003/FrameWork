using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Đối soát bằng cặp SaveKey và Id trước khi cấp lại một giao dịch bị gián đoạn.</summary>
    [Serializable]
    public sealed class PendingReward
    {
        [NonSerialized] public int Id;
        public string Source;
        public int Index;
        public TaskReward[] Rewards;

        internal static string Encode(string source, int index, IReadOnlyList<TaskReward> rewards)
        {
            var items = new TaskReward[rewards.Count];
            for (int i = 0; i < items.Length; i++) items[i] = rewards[i];
            return JsonUtility.ToJson(new PendingReward { Source = source, Index = index, Rewards = items });
        }
    }

    // Keep service observers out of the gap between a claim and its persisted reward.
    internal struct RewardChanges
    {
        internal bool Deferred;
        private bool pending;

        internal void Notify(Action changed)
        {
            if (Deferred) pending = true;
            else changed?.Invoke();
        }

        internal void Publish(Action changed)
        {
            Deferred = false;
            if (!pending) return;
            pending = false;
            RewardJournal.Notify(changed);
        }
    }

    internal sealed class RewardJournal
    {
        private readonly string pendingKey, sequenceKey;
        internal RewardJournal(string key)
        {
            pendingKey = key + ".pending";
            sequenceKey = key + ".sequence";
        }

        internal bool HasPending => PlayerPrefs.HasKey(pendingKey);
        internal int Id => PlayerPrefs.GetInt(sequenceKey, 0);
        internal PendingReward Read()
        {
            if (!HasPending) return null;
            var pending = JsonUtility.FromJson<PendingReward>(PlayerPrefs.GetString(pendingKey));
            pending.Id = Id;
            return pending;
        }

        internal int Begin(string json)
        {
            if (HasPending) throw new InvalidOperationException("Unresolved reward.");
            int id = checked(Id + 1);
            PlayerPrefs.SetInt(sequenceKey, id);
            PlayerPrefs.SetString(pendingKey, json);
            PlayerPrefs.Save();
            return id;
        }

        internal bool Acknowledge(int id)
        {
            if (!HasPending || id != Id) return false;
            PlayerPrefs.DeleteKey(pendingKey);
            PlayerPrefs.Save();
            return true;
        }

        internal static bool HasSingleReceiver(Delegate receiver) => receiver?.GetInvocationList().Length == 1;

        internal static void Notify(Action changed)
        {
            try { changed?.Invoke(); }
            catch (Exception error) { Debug.LogException(error); }
        }
    }
}

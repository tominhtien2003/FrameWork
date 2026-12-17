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
        internal int Id
        {
            get
            {
                int value = PlayerPrefs.GetInt(sequenceKey, 0);
                // Unity Windows có thể đọc chuỗi ba byte và ký tự kết thúc như một Int32.
                return value > 0 && string.IsNullOrEmpty(PlayerPrefs.GetString(sequenceKey, "")) ? value : 0;
            }
        }
        internal bool CanBegin
        {
            get
            {
                if (HasPending) return false;
                int id = Id;
                return id > 0 ? id < int.MaxValue : !PlayerPrefs.HasKey(sequenceKey);
            }
        }
        internal PendingReward Read()
        {
            if (!HasPending) return null;
            int id = Id;
            string json = PlayerPrefs.GetString(pendingKey);
            if (id <= 0 || string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("Incomplete reward journal: " + pendingKey);
            PendingReward pending;
            try { pending = JsonUtility.FromJson<PendingReward>(json); }
            catch (ArgumentException error)
            {
                throw new InvalidOperationException("Invalid reward JSON: " + pendingKey, error);
            }
            if (pending == null || string.IsNullOrWhiteSpace(pending.Source) || pending.Rewards == null)
                throw new InvalidOperationException("Invalid reward record: " + pendingKey);
            foreach (var item in pending.Rewards)
                if (item == null || string.IsNullOrWhiteSpace(item.Key) || item.Amount <= 0)
                    throw new InvalidOperationException("Invalid reward item: " + pendingKey);
            pending.Id = id;
            return pending;
        }

        internal int Begin(string json)
        {
            if (!CanBegin) throw new InvalidOperationException("Unresolved reward or invalid sequence: " + sequenceKey);
            int id = checked(Id + 1);
            PlayerPrefs.SetInt(sequenceKey, id);
            PlayerPrefs.SetString(pendingKey, json);
            PlayerPrefs.Save();
            return id;
        }

        internal bool Acknowledge(int id)
        {
            if (!HasPending || id <= 0 || id != Id) return false;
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

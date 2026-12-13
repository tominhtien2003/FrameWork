using System;
using UnityEngine;

namespace FrameWork
{
    public readonly struct WheelReward
    {
        public readonly string Key;
        public readonly int Amount;

        internal WheelReward(TaskReward reward)
        {
            Key = reward.Key;
            Amount = reward.Amount;
        }
    }

    public delegate void WheelRewardHandler(int index, ReadOnlySpan<WheelReward> rewards);

    internal sealed class LuckyWheelService
    {
        private readonly LuckyWheelConfig config;
        private readonly string usedKey, dayKey;
        private readonly WheelReward[][] prizes;
        private WheelReward[] buffer;
        private readonly double totalWeight;
        internal readonly RewardJournal Journal;
        internal string SaveKey { get; }
        private readonly string[] snapshots;
        private readonly int[] weights;
        internal int TransactionId { get; private set; }
        internal bool HasRewards { get; private set; }

        public LuckyWheelService(LuckyWheelConfig config)
        {
            this.config = config;
            SaveKey = config.SaveKey;
            usedKey = config.SaveKey + ".used";
            dayKey = config.SaveKey + ".day";
            Journal = new RewardJournal(config.SaveKey);
            snapshots = new string[config.SlotCount];
            weights = new int[config.SlotCount];
            int index = 0;
            prizes = new WheelReward[config.SlotCount][];
            foreach (var slot in config.Slots)
            {
                weights[index] = slot.Weight;
                totalWeight += slot.Weight;
                HasRewards |= slot.Weight > 0 && slot.Rewards.Count > 0;
                snapshots[index] = PendingReward.Encode("wheel", index, slot.Rewards);
                prizes[index] = new WheelReward[slot.Rewards.Count];
                for (int i = 0; i < slot.Rewards.Count; i++) prizes[index][i] = new WheelReward(slot.Rewards[i]);
                index++;
            }
        }

        public int Remaining => IsNewDay(out _) ? Mathf.Max(0, config.FreeSpins)
            : Mathf.Max(0, config.FreeSpins - PlayerPrefs.GetInt(usedKey, 0));

        private bool IsNewDay(out int today)
        {
            today = 0;
            if (!config.ResetFreeSpinsDaily) return false;
            today = GameTime.DayKey;
            return today > PlayerPrefs.GetInt(dayKey, 0);
        }

        private void RefreshDay()
        {
            if (!IsNewDay(out int today)) return;
            PlayerPrefs.SetInt(dayKey, today);
            PlayerPrefs.SetInt(usedKey, 0);
        }

        public ReadOnlySpan<WheelReward> Rewards => buffer.AsSpan();

        public int Spin(bool free)
        {
            double pick = UnityEngine.Random.value * totalWeight;
            int index = -1;
            for (int i = 0; i < weights.Length; i++)
            {
                int weight = weights[i];
                if (weight <= 0) continue;
                index = i;
                pick -= weight;
                if (pick < 0) break;
            }

            buffer = prizes[index];
            if (free)
            {
                RefreshDay();
                PlayerPrefs.SetInt(usedKey, PlayerPrefs.GetInt(usedKey, 0) + 1);
            }
            TransactionId = Journal.Begin(snapshots[index]);
            return index;
        }
    }
}

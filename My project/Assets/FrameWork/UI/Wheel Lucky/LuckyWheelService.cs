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

        public int Remaining
        {
            get
            {
                if (!TryCounter(usedKey, out int used)) return 0;
                if (config.ResetFreeSpinsDaily)
                {
                    if (!TryDay(out int day)) return 0;
                    if (GameTime.DayKey > day) used = 0;
                }
                return Mathf.Max(0, config.FreeSpins - used);
            }
        }

        internal bool ValidCounters => TryCounter(usedKey, out _) && (!config.ResetFreeSpinsDaily || TryDay(out _));

        private static bool TryCounter(string key, out int value)
        {
            value = 0;
            if (!PlayerPrefs.HasKey(key)) return true;
            value = PlayerPrefs.GetInt(key, -1);
            return value >= 0 && string.IsNullOrEmpty(PlayerPrefs.GetString(key, ""));
        }

        private bool TryDay(out int day)
        {
            if (!TryCounter(dayKey, out day)) return false;
            if (day == 0) return !PlayerPrefs.HasKey(dayKey);
            int year = day / 10000, month = day / 100 % 100, date = day % 100;
            return year >= 1 && year <= 9999 && month >= 1 && month <= 12 &&
                date >= 1 && date <= DateTime.DaysInMonth(year, month);
        }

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
            if (!Journal.CanBegin || !ValidCounters || (free && Remaining <= 0))
                throw new InvalidOperationException("Reward journal or spin unavailable.");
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

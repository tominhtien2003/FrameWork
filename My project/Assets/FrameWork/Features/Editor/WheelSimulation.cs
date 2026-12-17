using System;
using Random = UnityEngine.Random;

namespace FrameWork
{
    public static class WheelSimulation
    {
        // Chạy trên main thread. Không gọi Spin vì Spin ghi số lượt và giao dịch.
        public static int[] Draw(LuckyWheelConfig config, int runs, int seed)
        {
            if (!config) throw new ArgumentNullException(nameof(config));
            if (runs <= 0) throw new ArgumentOutOfRangeException(nameof(runs));
            double total = 0;
            int[] counts = new int[config.SlotCount];
            for (int i = 0; i < counts.Length; i++)
            {
                var slot = config.Slots[i];
                if (slot == null || slot.Weight < 0) throw new ArgumentException($"Ô {i} không hợp lệ.");
                total += slot.Weight;
            }
            if (total <= 0) throw new ArgumentException("Tổng trọng số phải lớn hơn 0.");

            var original = Random.state;
            try
            {
                Random.InitState(seed);
                for (int draw = 0; draw < runs; draw++)
                {
                    double pick = Random.value * total;
                    int selected = -1;
                    for (int i = 0; i < counts.Length; i++)
                    {
                        int weight = config.Slots[i].Weight;
                        if (weight <= 0) continue;
                        selected = i;
                        pick -= weight;
                        if (pick < 0) break;
                    }
                    counts[selected]++;
                }
                return counts;
            }
            finally { Random.state = original; }
        }
    }
}

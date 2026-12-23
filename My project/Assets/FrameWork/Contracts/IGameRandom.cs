using System;

namespace FrameWork
{
    /// <summary>Bộ sinh số ngẫu nhiên có seed, không cấp phát GC và tái hiện được kết quả.</summary>
    public interface IGameRandom
    {
        ulong State { get; }
        int NextInt(int minInclusive, int maxExclusive);
        float NextFloat();
        float Range(float minInclusive, float maxInclusive);
        bool Chance(float probability);
    }

    /// <summary>PRNG thuần C# dùng SplitMix64, không phụ thuộc UnityEngine.Random.</summary>
    public sealed class SeededGameRandom : IGameRandom
    {
        private ulong _state;

        public ulong State => _state;

        public SeededGameRandom(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public SeededGameRandom(int seed) : this(unchecked((ulong)(long)seed))
        {
        }

        public void Reset(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public ulong NextUInt64()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");

            ulong range = (ulong)((long)maxExclusive - minInclusive);
            ulong value = NextUInt64() % range;
            return (int)((long)minInclusive + (long)value);
        }

        public float NextFloat()
        {
            // 24-bit mantissa precision in [0, 1)
            return (NextUInt64() >> 40) * (1f / 16777216f);
        }

        public float Range(float minInclusive, float maxInclusive)
        {
            if (maxInclusive < minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxInclusive), "maxInclusive must be >= minInclusive.");

            return minInclusive + (maxInclusive - minInclusive) * NextFloat();
        }

        public bool Chance(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return NextFloat() < probability;
        }
    }
}

using System;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Nguồn thời gian thống nhất cho gameplay, timer, offline reward và test.</summary>
    public interface ITimeSource
    {
        float DeltaTime { get; }
        float UnscaledDeltaTime { get; }
        double ElapsedTime { get; }
        long UtcNowSeconds { get; }
    }

    /// <summary>Nguồn thời gian mặc định đọc từ UnityEngine.Time và DateTimeOffset.UtcNow.</summary>
    public sealed class UnityTimeSource : ITimeSource
    {
        public static readonly UnityTimeSource Instance = new UnityTimeSource();

        public float DeltaTime => Time.deltaTime;
        public float UnscaledDeltaTime => Time.unscaledDeltaTime;
        public double ElapsedTime => Time.timeAsDouble;
        public long UtcNowSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>Nguồn thời gian điều khiển thủ công cho unit test, mô phỏng và replay.</summary>
    public sealed class ManualTimeSource : ITimeSource
    {
        public float DeltaTime { get; private set; }
        public float UnscaledDeltaTime { get; private set; }
        public double ElapsedTime { get; private set; }
        public long UtcNowSeconds { get; private set; }

        public ManualTimeSource(long initialUtcSeconds = 0, double initialElapsedTime = 0)
        {
            UtcNowSeconds = initialUtcSeconds;
            ElapsedTime = initialElapsedTime;
        }

        public void Advance(float deltaSeconds, float timeScale = 1f)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (float.IsNaN(timeScale) || float.IsInfinity(timeScale) || timeScale < 0f)
                throw new ArgumentOutOfRangeException(nameof(timeScale));

            UnscaledDeltaTime = deltaSeconds;
            DeltaTime = deltaSeconds * timeScale;
            ElapsedTime += DeltaTime;
            UtcNowSeconds += (long)deltaSeconds;
        }

        public void SetUtcNow(long unixSeconds)
        {
            UtcNowSeconds = unixSeconds;
        }
    }
}

using System;
using UnityEngine;

namespace FrameWork
{
    public static class GameTime
    {
        private static GameClock clock = new GameClock();
        private static float speed = 1f;
        public static GameClock Clock
        {
            get => clock;
            set => clock = value ?? throw new ArgumentNullException(nameof(value));
        }
        public static DateTime Now => clock.Now;
        public static DateTime Today => clock.Today;
        public static int DayKey => clock.DayKey;
        public static bool IsPaused { get; private set; }
        public static float Speed
        {
            get => speed;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value) || value > 100f)
                    throw new ArgumentOutOfRangeException(nameof(value));
                speed = value;
                if (!IsPaused) Time.timeScale = speed;
            }
        }

        public static void Pause()
        {
            if (IsPaused) return;
            if (Time.timeScale > 0f) speed = Time.timeScale;
            IsPaused = true;
            Time.timeScale = 0f;
        }

        public static void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = speed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            clock = new GameClock();
            speed = Time.timeScale > 0f ? Time.timeScale : 1f;
            IsPaused = false;
        }
    }
}

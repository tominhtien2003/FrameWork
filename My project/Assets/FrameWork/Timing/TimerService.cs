using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork
{
    /// <summary>
    /// Timer callback dùng trên luồng chính khi đang Play, không phụ thuộc UniTask hoặc thư viện tween.
    /// Tự tạo một runner tồn tại qua scene; không cần gắn component thủ công.
    /// Truyền owner để tự hủy theo vòng đời object; mặc định còn hủy khi owner bị tắt.
    /// Ví dụ: var timer = TimerService.Start(2f, SpawnEnemy, owner: this); timer.Cancel();
    /// </summary>
    public static class TimerService
    {
        private sealed class Entry
        {
            internal ulong Version;
            internal int ActiveIndex = -1, FirstFrame, LastTickFrame = -1;
            internal float Duration, PausedRemaining;
            internal double Deadline;
            internal int InitialCount, RemainingCount;
            internal bool Unscaled, Paused, HasOwner, CancelOnDisable;
            internal Object Owner;
            internal Action Callback;
            internal object CooldownKey;
        }

        private static readonly List<Entry> entries = new List<Entry>(32);
        private static readonly List<int> active = new List<int>(32);
        private static readonly Stack<int> free = new Stack<int>(32);
        private static readonly Dictionary<object, TimerHandle> cooldowns = new Dictionary<object, TimerHandle>(16);
        private static TimerServiceRunner runner;
        private static int mainThreadId;
        private static ulong nextVersion;
        private static bool quitting;
        public static int ActiveCount => active.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            var previous = runner;
            runner = null;
            if (previous != null) Object.Destroy(previous.gameObject);
            entries.Clear(); active.Clear(); free.Clear(); cooldowns.Clear();
            // Không đặt lại nextVersion: handle từ lượt Play trước không được trùng lượt mới khi tắt Domain Reload.
            mainThreadId = Thread.CurrentThread.ManagedThreadId;
            quitting = false;
        }

        /// <summary>
        /// Gọi callback một lần sau số giây chỉ định. Thời gian 0 vẫn chờ ít nhất frame tiếp theo.
        /// unscaledTime = true để chạy khi game pause. Owner trống nghĩa là timer tồn tại qua scene.
        /// </summary>
        public static TimerHandle Start(float seconds, Action callback, bool unscaledTime = false,
            Object owner = null, bool cancelOnDisable = true) =>
            Create(seconds, callback, 1, unscaledTime, owner, cancelOnDisable, null);

        /// <summary>
        /// Gọi theo chu kỳ; lần đầu sau interval giây. repeatCount = -1 để lặp vô hạn, số dương để giới hạn.
        /// Mỗi timer chỉ gọi tối đa một lần mỗi frame; bỏ qua nhịp bị lỡ khi lag để tránh dồn callback.
        /// </summary>
        public static TimerHandle Repeat(float interval, Action callback, int repeatCount = -1,
            bool unscaledTime = false, Object owner = null, bool cancelOnDisable = true)
        {
            ValidateDuration(interval);
            if (interval <= 0f) throw new ArgumentOutOfRangeException(nameof(interval), "Chu kỳ phải lớn hơn 0.");
            if (repeatCount == 0 || repeatCount < -1) throw new ArgumentOutOfRangeException(nameof(repeatCount));
            return Create(interval, callback, repeatCount, unscaledTime, owner, cancelOnDisable, null);
        }

        private static TimerHandle Create(float seconds, Action callback, int count, bool unscaled,
            Object owner, bool cancelOnDisable, object cooldownKey)
        {
            ValidateDuration(seconds);
            if (callback == null && cooldownKey == null) throw new ArgumentNullException(nameof(callback));
            EnsurePlaying();
            bool hasOwner = !ReferenceEquals(owner, null);
            if (hasOwner && !OwnerAvailable(owner, cancelOnDisable)) return default;
            EnsureRunner();
            int slot;
            if (free.Count > 0) slot = free.Pop();
            else { slot = entries.Count; entries.Add(new Entry()); }
            Entry entry = entries[slot];
            entry.Version = NewVersion();
            entry.ActiveIndex = active.Count;
            entry.Duration = seconds;
            entry.Deadline = Now(unscaled) + seconds;
            entry.InitialCount = entry.RemainingCount = count;
            entry.Unscaled = unscaled;
            entry.Paused = false;
            entry.PausedRemaining = 0f;
            entry.HasOwner = hasOwner;
            entry.Owner = owner;
            entry.CancelOnDisable = cancelOnDisable;
            entry.Callback = callback;
            entry.CooldownKey = cooldownKey;
            entry.FirstFrame = Time.frameCount + 1;
            entry.LastTickFrame = -1;
            active.Add(slot);
            runner.enabled = true;
            return new TimerHandle(slot, entry.Version);
        }

        private static ulong NewVersion()
        {
            nextVersion = unchecked(nextVersion + 1);
            if (nextVersion == 0) ++nextVersion;
            return nextVersion;
        }

        private static void ValidateDuration(float value)
        {
            if (value < 0f || float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), "Thời gian phải hữu hạn và không âm.");
        }

        private static void EnsurePlaying()
        {
            if (mainThreadId == 0 || Thread.CurrentThread.ManagedThreadId != mainThreadId)
                throw new InvalidOperationException("TimerService phải được gọi trên luồng chính khi đang Play.");
            if (quitting || !Application.isPlaying)
                throw new InvalidOperationException("Không thể tạo timer khi ứng dụng đang dừng hoặc ngoài Play Mode.");
        }

        private static void EnsureRunner()
        {
            if (runner != null) return;
            var host = new GameObject("[FrameWork.TimerService]");
            host.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(host);
            runner = host.AddComponent<TimerServiceRunner>();
        }

        private static double Now(bool unscaled) => unscaled ? Time.unscaledTimeAsDouble : Time.timeAsDouble;

        private static bool OwnerAvailable(Object owner, bool cancelOnDisable)
        {
            if (owner == null) return false;
            if (!cancelOnDisable) return true;
            if (owner is Behaviour behaviour) return behaviour.isActiveAndEnabled;
            if (owner is Component component) return component.gameObject.activeInHierarchy;
            if (owner is GameObject gameObject) return gameObject.activeInHierarchy;
            return true;
        }

        private static Entry Find(TimerHandle handle)
        {
            if (handle.Version == 0 || handle.Slot < 0 || handle.Slot >= entries.Count) return null;
            Entry entry = entries[handle.Slot];
            return entry.ActiveIndex >= 0 && entry.Version == handle.Version ? entry : null;
        }

        internal static bool IsActive(TimerHandle handle) => Find(handle) != null;
        internal static bool IsPaused(TimerHandle handle) => Find(handle)?.Paused == true;
        internal static float Remaining(TimerHandle handle)
        {
            Entry entry = Find(handle);
            return entry == null ? 0f : entry.Paused ? entry.PausedRemaining : (float)Math.Max(0d, entry.Deadline - Now(entry.Unscaled));
        }
        internal static float Progress(TimerHandle handle)
        {
            Entry entry = Find(handle);
            if (entry == null || entry.Duration <= 0f) return 1f;
            return Mathf.Clamp01(1f - Remaining(handle) / entry.Duration);
        }

        internal static bool Cancel(TimerHandle handle)
        {
            Entry entry = Find(handle);
            if (entry == null) return false;
            Release(handle.Slot);
            return true;
        }

        internal static bool Pause(TimerHandle handle)
        {
            Entry entry = Find(handle);
            if (entry == null || entry.Paused) return false;
            entry.PausedRemaining = Remaining(handle);
            entry.Paused = true;
            return true;
        }
        internal static bool Resume(TimerHandle handle)
        {
            Entry entry = Find(handle);
            if (entry == null || !entry.Paused) return false;
            entry.Deadline = Now(entry.Unscaled) + entry.PausedRemaining;
            entry.FirstFrame = Time.frameCount + 1;
            entry.Paused = false;
            return true;
        }
        internal static bool Reset(TimerHandle handle)
        {
            Entry entry = Find(handle);
            if (entry == null) return false;
            entry.Deadline = Now(entry.Unscaled) + entry.Duration;
            entry.PausedRemaining = entry.Duration;
            entry.RemainingCount = entry.InitialCount;
            entry.FirstFrame = Time.frameCount + 1;
            return true;
        }

        /// <summary>Hủy toàn bộ timer và cooldown, không gọi callback.</summary>
        public static void CancelAll()
        {
            while (active.Count > 0) Release(active[active.Count - 1]);
        }

        private static void Release(int slot)
        {
            Entry entry = entries[slot];
            if (entry.CooldownKey != null) cooldowns.Remove(entry.CooldownKey);
            int last = active.Count - 1;
            int movedSlot = active[last];
            active[entry.ActiveIndex] = movedSlot;
            entries[movedSlot].ActiveIndex = entry.ActiveIndex;
            active.RemoveAt(last);
            entry.ActiveIndex = -1;
            entry.Callback = null;
            entry.Owner = null;
            entry.CooldownKey = null;
            free.Push(slot);
            if (active.Count == 0 && runner != null) runner.enabled = false;
        }

        internal static void Tick()
        {
            int frame = Time.frameCount;
            // Callback có thể hủy, reset hoặc thêm timer. Mỗi ô chỉ được xử lý một lần trong cùng frame.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;
                int slot = active[i];
                Entry entry = entries[slot];
                if (entry.HasOwner && !OwnerAvailable(entry.Owner, entry.CancelOnDisable)) { Release(slot); continue; }
                if (entry.Paused || entry.FirstFrame > frame || entry.LastTickFrame == frame) continue;
                entry.LastTickFrame = frame;
                double now = Now(entry.Unscaled);
                if (now < entry.Deadline) continue;
                var handle = new TimerHandle(slot, entry.Version);
                Action callback = entry.Callback;
                Object context = entry.Owner;
                bool finished = entry.RemainingCount == 1;
                if (finished) Release(slot);
                else
                {
                    if (entry.RemainingCount > 0) --entry.RemainingCount;
                    entry.Deadline += entry.Duration;
                    if (entry.Deadline <= now) entry.Deadline = now + entry.Duration;
                }
                // Xóa timer/cooldown trước khi gọi để callback có thể bắt đầu lại cùng khóa một cách an toàn.
                try { callback?.Invoke(); }
                catch (Exception exception)
                {
                    Cancel(handle);
                    Debug.LogException(exception, context);
                }
            }
        }

        internal static bool TryStartCooldown(object key, float seconds, Action onReady, bool unscaled,
            Object owner, bool cancelOnDisable)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            ValidateDuration(seconds);
            EnsurePlaying();
            if (CooldownHandle(key).IsActive) return false;
            TimerHandle handle = Create(seconds, onReady, 1, unscaled, owner, cancelOnDisable, key);
            if (!handle.IsActive) return false;
            cooldowns.Add(key, handle);
            return true;
        }

        internal static TimerHandle CooldownHandle(object key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            return cooldowns.TryGetValue(key, out TimerHandle handle) ? handle : default;
        }

        internal static void Shutdown(TimerServiceRunner source, bool applicationQuit)
        {
            if (source != runner) return;
            quitting |= applicationQuit;
            CancelAll();
            runner = null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork
{
    /// <summary>
    /// Rung camera bằng API static trên luồng chính khi đang Play; không cần component hoặc thư viện tween riêng.
    /// Ví dụ: CameraShake.Play(0.25f, 0.15f); CameraShake.StopAll();
    /// Với camera do nhiều hệ thống điều khiển, nên rung một Transform con làm pivot riêng để tránh tranh chấp.
    /// Gỡ độ lệch đầu Update, cộng rung cuối LateUpdate; không thay đổi UnityEngine.Random của gameplay.
    /// </summary>
    public static class CameraShake
    {
        private sealed class Target
        {
            internal Transform Transform;
            internal int Index, Count;
            internal Vector3 PositionSum, RotationSum, PositionBefore, AppliedPosition;
            internal Quaternion RotationBefore, AppliedRotation;
            internal bool Applied;
        }

        private sealed class Request
        {
            internal ulong Version;
            internal int ActiveIndex = -1;
            internal Target Target;
            internal double StartedAt;
            internal float Duration, Frequency, Seed;
            internal Vector3 Position, Rotation, LastPosition, LastRotation;
            internal bool Unscaled;
        }

        private static readonly List<Request> requests = new List<Request>(16);
        private static readonly List<int> active = new List<int>(16);
        private static readonly Stack<int> free = new Stack<int>(16);
        private static readonly List<Target> targets = new List<Target>(4);
        private static readonly Dictionary<Transform, Target> targetMap = new Dictionary<Transform, Target>(4);
        private static readonly Stack<Target> freeTargets = new Stack<Target>(4);
        private static CameraShakeRunner runner;
        private static CameraShakeLateRunner lateRunner;
        private static ulong nextVersion;
        private static uint noiseState = 2463534242;
        private static int mainThreadId;
        private static bool quitting;
        private static float strengthMultiplier = 1f;

        /// <summary>Hệ số cường độ toàn cục. Đặt 0 để tắt rung; lưu cài đặt người chơi bên ngoài tiện ích này.</summary>
        public static float StrengthMultiplier
        {
            get => strengthMultiplier;
            set
            {
                ValidateNonnegative(value, nameof(value));
                strengthMultiplier = value;
                if (value == 0f) StopAll();
            }
        }
        public static int ActiveCount => active.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            StopAll();
            var previous = runner;
            runner = null; lateRunner = null;
            if (previous != null) Object.Destroy(previous.gameObject);
            requests.Clear(); active.Clear(); free.Clear(); targets.Clear(); targetMap.Clear(); freeTargets.Clear();
            mainThreadId = Thread.CurrentThread.ManagedThreadId;
            quitting = false;
            strengthMultiplier = 1f;
            noiseState = 2463534242;
        }

        /// <summary>
        /// Rung camera theo X/Y local; strength tính theo đơn vị local, duration theo giây, frequency theo nhịp/giây.
        /// Camera trống dùng Camera.main tại lúc gọi. Không tìm thấy camera thì trả handle không hoạt động.
        /// unscaledTime = true để tiếp tục rung khi game pause.
        /// </summary>
        public static CameraShakeHandle Play(float duration = 0.25f, float strength = 0.15f,
            float frequency = 25f, bool unscaledTime = false, Camera camera = null)
        {
            ValidateNonnegative(strength, nameof(strength));
            Validate(duration, new Vector3(strength, strength, 0f), Vector3.zero, frequency);
            EnsurePlaying();
            if (camera == null) camera = Camera.main;
            return camera == null ? default : Play(camera.transform, duration, new Vector3(strength, strength, 0f),
                Vector3.zero, frequency, unscaledTime);
        }

        /// <summary>
        /// Rung Transform cụ thể, hỗ trợ biên độ vị trí từng trục và biên độ xoay theo độ.
        /// Có thể truyền pivot con chứa Camera hoặc một object hình ảnh khác. Nhiều lượt rung được cộng lại.
        /// </summary>
        public static CameraShakeHandle Play(Transform target, float duration, Vector3 positionAmplitude,
            Vector3 rotationAmplitude = default, float frequency = 25f, bool unscaledTime = false)
        {
            Validate(duration, positionAmplitude, rotationAmplitude, frequency);
            EnsurePlaying();
            if (target == null || !target.gameObject.activeInHierarchy || duration == 0f || strengthMultiplier == 0f ||
                (positionAmplitude == Vector3.zero && rotationAmplitude == Vector3.zero)) return default;
            EnsureRunner();
            if (!targetMap.TryGetValue(target, out Target targetState))
            {
                targetState = freeTargets.Count > 0 ? freeTargets.Pop() : new Target();
                targetState.Transform = target;
                targetState.Index = targets.Count;
                targetState.Count = 0;
                targetState.PositionSum = targetState.RotationSum = Vector3.zero;
                targetState.Applied = false;
                targets.Add(targetState);
                targetMap.Add(target, targetState);
            }
            int slot;
            if (free.Count > 0) slot = free.Pop();
            else { slot = requests.Count; requests.Add(new Request()); }
            Request request = requests[slot];
            nextVersion = unchecked(nextVersion + 1);
            if (nextVersion == 0) ++nextVersion;
            request.Version = nextVersion;
            request.ActiveIndex = active.Count;
            request.Target = targetState;
            request.LastPosition = request.LastRotation = Vector3.zero;
            request.Duration = duration;
            request.StartedAt = Now(unscaledTime);
            request.Frequency = frequency;
            request.Unscaled = unscaledTime;
            request.Position = positionAmplitude;
            request.Rotation = rotationAmplitude;
            // Bộ sinh nhỏ riêng để không làm thay đổi chuỗi Random dùng cho gameplay hoặc phần thưởng.
            noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5;
            request.Seed = (noiseState & 0xFFFF) * 0.1f + 1f;
            ++targetState.Count;
            active.Add(slot);
            SetRunnerEnabled(true);
            return new CameraShakeHandle(slot, request.Version);
        }

        public static CameraShakeHandle Light(Camera camera = null) => Play(0.15f, 0.05f, camera: camera);
        public static CameraShakeHandle Medium(Camera camera = null) => Play(0.25f, 0.12f, camera: camera);
        public static CameraShakeHandle Heavy(Camera camera = null) => Play(0.4f, 0.25f, camera: camera);

        /// <summary>Dừng toàn bộ lượt rung của camera chỉ định, mặc định Camera.main. Không tạo runner mới.</summary>
        public static void Stop(Camera camera = null)
        {
            if (camera == null) camera = Camera.main;
            if (camera != null) StopTarget(camera.transform);
        }

        public static void StopTarget(Transform target)
        {
            if (target == null || !targetMap.TryGetValue(target, out Target state)) return;
            Restore(state);
            for (int i = active.Count - 1; i >= 0; i--)
                if (requests[active[i]].Target == state) Release(active[i]);
        }

        /// <summary>Dừng tất cả camera và khôi phục vị trí/góc xoay trước lượt rung đang áp dụng.</summary>
        public static void StopAll()
        {
            RestoreOffsets();
            while (active.Count > 0) Release(active[active.Count - 1]);
        }

        private static Request Find(CameraShakeHandle handle)
        {
            if (handle.Version == 0 || handle.Slot < 0 || handle.Slot >= requests.Count) return null;
            Request request = requests[handle.Slot];
            return request.ActiveIndex >= 0 && request.Version == handle.Version ? request : null;
        }
        internal static bool IsActive(CameraShakeHandle handle) => Find(handle) != null;
        internal static float Remaining(CameraShakeHandle handle)
        {
            Request request = Find(handle);
            return request == null ? 0f : (float)Math.Max(0d, request.Duration - (Now(request.Unscaled) - request.StartedAt));
        }
        internal static bool Stop(CameraShakeHandle handle)
        {
            Request request = Find(handle);
            if (request == null) return false;
            var target = request.Target;
            if (target.Applied && target.Transform != null && target.Count > 1)
            {
                target.PositionSum -= request.LastPosition;
                target.RotationSum -= request.LastRotation;
                var t = target.Transform;
                if (t.localPosition.Equals(target.AppliedPosition))
                {
                    t.localPosition = target.PositionBefore + target.PositionSum;
                    target.AppliedPosition = t.localPosition;
                }
                if (t.localRotation.Equals(target.AppliedRotation))
                {
                    t.localRotation = target.RotationBefore * Quaternion.Euler(target.RotationSum);
                    target.AppliedRotation = t.localRotation;
                }
            }
            Release(handle.Slot);
            return true;
        }

        private static void Release(int slot)
        {
            Request request = requests[slot];
            Target target = request.Target;
            int last = active.Count - 1;
            int moved = active[last];
            active[request.ActiveIndex] = moved;
            requests[moved].ActiveIndex = request.ActiveIndex;
            active.RemoveAt(last);
            request.ActiveIndex = -1;
            request.Target = null;
            free.Push(slot);
            if (--target.Count == 0)
            {
                Restore(target);
                targetMap.Remove(target.Transform);
                int lastTarget = targets.Count - 1;
                Target movedTarget = targets[lastTarget];
                targets[target.Index] = movedTarget;
                movedTarget.Index = target.Index;
                targets.RemoveAt(lastTarget);
                target.Transform = null;
                freeTargets.Push(target);
            }
            if (active.Count == 0) SetRunnerEnabled(false);
        }

        internal static void RestoreOffsets()
        {
            for (int i = 0; i < targets.Count; i++) Restore(targets[i]);
        }

        private static void Restore(Target target)
        {
            if (!target.Applied) return;
            if (target.Transform != null)
            {
                // Gán lại tư thế gốc chính xác để tránh sai số tích lũy do cộng rồi trừ qua nhiều frame.
                // Nếu hệ khác đã ghi đè tư thế sau lượt rung, giữ nguyên giá trị mới của hệ đó.
                if (target.Transform.localPosition.Equals(target.AppliedPosition)) target.Transform.localPosition = target.PositionBefore;
                if (target.Transform.localRotation.Equals(target.AppliedRotation)) target.Transform.localRotation = target.RotationBefore;
            }
            target.Applied = false;
        }

        internal static void Tick()
        {
            RestoreOffsets();
            for (int i = 0; i < targets.Count; i++)
                targets[i].PositionSum = targets[i].RotationSum = Vector3.zero;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                int slot = active[i];
                Request request = requests[slot];
                Target target = request.Target;
                double elapsed = Now(request.Unscaled) - request.StartedAt;
                if (target.Transform == null || !target.Transform.gameObject.activeInHierarchy || elapsed >= request.Duration)
                {
                    Release(slot);
                    continue;
                }
                float progress = Mathf.Clamp01((float)(elapsed / request.Duration));
                float weight = (1f - progress) * (1f - progress) * strengthMultiplier;
                float phase = (float)elapsed * request.Frequency;
                Vector3 noise = Noise(request.Seed, phase);
                target.PositionSum += request.LastPosition = Vector3.Scale(request.Position, noise) * weight;
                target.RotationSum += request.LastRotation = Vector3.Scale(request.Rotation, Noise(request.Seed + 67.3f, phase)) * weight;
            }
            for (int i = 0; i < targets.Count; i++)
            {
                Target target = targets[i];
                if (target.Transform == null) continue;
                target.PositionBefore = target.Transform.localPosition;
                target.RotationBefore = target.Transform.localRotation;
                target.Transform.localPosition = target.PositionBefore + target.PositionSum;
                target.Transform.localRotation = target.RotationBefore * Quaternion.Euler(target.RotationSum);
                // Unity có thể chuẩn hóa Quaternion khi gán; lưu giá trị đọc lại để so sánh chính xác khi gỡ rung.
                target.AppliedPosition = target.Transform.localPosition;
                target.AppliedRotation = target.Transform.localRotation;
                target.Applied = true;
            }
        }

        private static Vector3 Noise(float seed, float phase) => new Vector3(
            Mathf.PerlinNoise(seed, phase) * 2f - 1f,
            Mathf.PerlinNoise(seed + 19.1f, phase) * 2f - 1f,
            Mathf.PerlinNoise(seed + 43.7f, phase) * 2f - 1f);

        private static double Now(bool unscaled) => unscaled ? Time.unscaledTimeAsDouble : Time.timeAsDouble;
        private static void ValidateNonnegative(float value, string name)
        {
            if (value < 0f || float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, "Giá trị phải hữu hạn và không âm.");
        }
        private static void Validate(float duration, Vector3 position, Vector3 rotation, float frequency)
        {
            ValidateNonnegative(duration, nameof(duration));
            ValidateNonnegative(frequency, nameof(frequency));
            if (frequency == 0f) throw new ArgumentOutOfRangeException(nameof(frequency), "Tần số phải lớn hơn 0.");
            ValidateNonnegative(position.x, nameof(position)); ValidateNonnegative(position.y, nameof(position)); ValidateNonnegative(position.z, nameof(position));
            ValidateNonnegative(rotation.x, nameof(rotation)); ValidateNonnegative(rotation.y, nameof(rotation)); ValidateNonnegative(rotation.z, nameof(rotation));
        }

        private static void EnsurePlaying()
        {
            if (mainThreadId == 0 || Thread.CurrentThread.ManagedThreadId != mainThreadId)
                throw new InvalidOperationException("CameraShake phải được gọi trên luồng chính khi đang Play.");
            if (quitting || !Application.isPlaying)
                throw new InvalidOperationException("Không thể bắt đầu rung khi ứng dụng đang dừng hoặc ngoài Play Mode.");
        }
        private static void EnsureRunner()
        {
            if (runner != null) return;
            var host = new GameObject("[FrameWork.CameraShake]");
            host.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(host);
            runner = host.AddComponent<CameraShakeRunner>();
            lateRunner = host.AddComponent<CameraShakeLateRunner>();
        }
        private static void SetRunnerEnabled(bool value)
        {
            if (runner != null) runner.enabled = value;
            if (lateRunner != null) lateRunner.enabled = value;
        }
        internal static void Shutdown(CameraShakeRunner source, bool applicationQuit)
        {
            if (source != runner) return;
            quitting |= applicationQuit;
            StopAll();
            runner = null; lateRunner = null;
        }
    }
}

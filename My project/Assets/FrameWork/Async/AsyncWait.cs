using System;
using System.Collections.Generic;
using System.Threading;
#if UNITASK
using Cysharp.Threading.Tasks;
#else
using System.Threading.Tasks;
#endif
using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Chờ theo vòng lặp Unity bằng UniTask khi bật UNITASK, ngược lại dùng Task.
    /// Gọi API trên main thread khi đang Play. Nhánh UniTask không tạo runner.
    /// Runner tồn tại qua scene; truyền destroyCancellationToken nếu muốn hủy khi object bị hủy.
    /// Token được kiểm tra mỗi Update. Dừng Play hoặc thoát ứng dụng sẽ hủy toàn bộ yêu cầu chờ.
    /// </summary>
    public static class AsyncWait
    {
#if UNITASK
        /// <summary>Chờ số giây bằng UniTask; unscaledTime vẫn chạy khi game pause.</summary>
        public static async UniTask Seconds(float seconds, CancellationToken cancellationToken = default,
            bool unscaledTime = false)
        {
            ValidateDuration(seconds, nameof(seconds));
            EnsurePlaying();
            using (var lifetime = LinkLifetime(cancellationToken, out var token))
            {
                token.ThrowIfCancellationRequested();
                if (seconds == 0f) return;
                await UniTask.Delay(TimeSpan.FromSeconds(seconds), ignoreTimeScale: unscaledTime,
                    cancellationToken: token);
            }
        }

        /// <summary>Chờ ít nhất một frame tiếp theo, không phụ thuộc Time.timeScale.</summary>
        public static UniTask NextFrame(CancellationToken cancellationToken = default) => Frames(1, cancellationToken);

        /// <summary>Chờ số frame chỉ định bằng UniTask; giá trị 0 hoàn tất ngay.</summary>
        public static async UniTask Frames(int count, CancellationToken cancellationToken = default)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            EnsurePlaying();
            using (var lifetime = LinkLifetime(cancellationToken, out var token))
            {
                token.ThrowIfCancellationRequested();
                if (count == 0) return;
                await UniTask.DelayFrame(count, cancellationToken: token);
            }
        }

        /// <summary>Kiểm tra điều kiện mỗi frame. Timeout dùng giây thực; null nghĩa là không giới hạn.</summary>
        public static async UniTask Until(Func<bool> condition, CancellationToken cancellationToken = default,
            float? timeout = null)
        {
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (timeout.HasValue) ValidateDuration(timeout.Value, nameof(timeout));
            EnsurePlaying();
            double deadline = timeout.HasValue ? Time.unscaledTimeAsDouble + timeout.Value : double.PositiveInfinity;
            using (var lifetime = LinkLifetime(cancellationToken, out var token))
            {
                token.ThrowIfCancellationRequested();
                while (true)
                {
                    await UniTask.NextFrame(token);
                    bool done = condition();
                    token.ThrowIfCancellationRequested();
                    if (done) return;
                    if (Time.unscaledTimeAsDouble >= deadline)
                        throw new TimeoutException("Đã hết thời gian chờ điều kiện.");
                }
            }
        }

        // Không tạo CTS liên kết nếu chỉ cần token thoát ứng dụng.
        private static CancellationTokenSource LinkLifetime(CancellationToken cancellationToken, out CancellationToken token)
        {
            var exitToken = Application.exitCancellationToken;
            if (!cancellationToken.CanBeCanceled || cancellationToken == exitToken)
            {
                token = exitToken;
                return null;
            }
            var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, exitToken);
            token = lifetime.Token;
            return lifetime;
        }

        private static void EnsurePlaying()
        {
            if (!PlayerLoopHelper.IsMainThread)
                throw new InvalidOperationException("AsyncWait phải được gọi trên main thread trong Play Mode.");
            if (!Application.isPlaying || Application.exitCancellationToken.IsCancellationRequested)
                throw new InvalidOperationException("Không thể tạo tác vụ chờ khi ứng dụng đang dừng.");
        }

        private static void ValidateDuration(float value, string name)
        {
            if (value < 0f || float.IsNaN(value) || value >= TimeSpan.MaxValue.TotalSeconds)
                throw new ArgumentOutOfRangeException(name, "Thời gian phải hữu hạn và không âm.");
        }
#else
        private sealed class Request
        {
            internal readonly TaskCompletionSource<bool> Completion =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            internal CancellationToken Token;
            internal Func<bool> Condition;
            internal int FirstFrame;
            internal double EndTime;
            internal double TimeoutAt = double.PositiveInfinity;
            internal bool Unscaled;
        }

        private static readonly List<Request> requests = new List<Request>();
        private static AsyncWaitRunner runner;
        private static int mainThreadId;
        private static bool shuttingDown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            CancelRequests();
            runner = null;
            mainThreadId = Thread.CurrentThread.ManagedThreadId;
            shuttingDown = false;
        }

        /// <summary>Chờ số giây. Mặc định dùng thời gian game; unscaledTime vẫn chạy khi game pause.</summary>
        public static Task Seconds(float seconds, CancellationToken cancellationToken = default,
            bool unscaledTime = false)
        {
            ValidateDuration(seconds, nameof(seconds));
            EnsureRunner();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            if (seconds == 0f) return Task.CompletedTask;
            return Add(new Request
            {
                Token = cancellationToken,
                FirstFrame = Time.frameCount + 1,
                EndTime = Now(unscaledTime) + seconds,
                Unscaled = unscaledTime
            });
        }

        /// <summary>Chờ ít nhất một frame tiếp theo, không phụ thuộc Time.timeScale.</summary>
        public static Task NextFrame(CancellationToken cancellationToken = default) =>
            Frames(1, cancellationToken);

        /// <summary>Chờ số frame chỉ định; giá trị 0 hoàn tất ngay.</summary>
        public static Task Frames(int count, CancellationToken cancellationToken = default)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            EnsureRunner();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            if (count == 0) return Task.CompletedTask;
            return Add(new Request
            {
                Token = cancellationToken,
                FirstFrame = checked(Time.frameCount + count),
                EndTime = double.NegativeInfinity
            });
        }

        /// <summary>Kiểm tra điều kiện mỗi frame. Timeout dùng giây thực; null nghĩa là không giới hạn.</summary>
        public static Task Until(Func<bool> condition, CancellationToken cancellationToken = default,
            float? timeout = null)
        {
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (timeout.HasValue) ValidateDuration(timeout.Value, nameof(timeout));
            EnsureRunner();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            // Điều kiện được đánh giá trong Update, lỗi được trả qua Task thay vì thoát khỏi vòng lặp.
            return Add(new Request
            {
                Token = cancellationToken,
                Condition = condition,
                FirstFrame = Time.frameCount + 1,
                TimeoutAt = timeout.HasValue ? Now(true) + timeout.Value : double.PositiveInfinity
            });
        }

        private static Task Add(Request request)
        {
            requests.Add(request);
            return request.Completion.Task;
        }

        private static double Now(bool unscaled) => unscaled ? Time.unscaledTimeAsDouble : Time.timeAsDouble;

        private static void ValidateDuration(float value, string name)
        {
            if (value < 0f || float.IsNaN(value) || value >= TimeSpan.MaxValue.TotalSeconds)
                throw new ArgumentOutOfRangeException(name, "Thời gian phải hữu hạn và không âm.");
        }

        private static void EnsureRunner()
        {
            if (mainThreadId == 0 || Thread.CurrentThread.ManagedThreadId != mainThreadId)
                throw new InvalidOperationException("AsyncWait phải được gọi trên main thread trong Play Mode.");
            if (shuttingDown || !Application.isPlaying)
                throw new InvalidOperationException("Không thể tạo tác vụ chờ khi ứng dụng đang dừng.");
            if (runner != null) return;
            var host = new GameObject("[FrameWork.AsyncWait]");
            host.hideFlags = HideFlags.HideInHierarchy;
            UnityEngine.Object.DontDestroyOnLoad(host);
            runner = host.AddComponent<AsyncWaitRunner>();
        }

        private static void RemoveRequest(int index)
        {
            // No ordering contract. The swapped request was already checked or added during this tick.
            int last = requests.Count - 1;
            if (index != last) requests[index] = requests[last];
            requests.RemoveAt(last);
        }

        internal static void Tick()
        {
            // Chỉ xử lý các yêu cầu đã có lúc bắt đầu frame, kể cả khi điều kiện thêm yêu cầu mới.
            for (int i = requests.Count - 1; i >= 0; i--)
            {
                var request = requests[i];
                if (request.Token.IsCancellationRequested)
                {
                    RemoveRequest(i);
                    request.Completion.TrySetCanceled(request.Token);
                    continue;
                }
                if (Time.frameCount < request.FirstFrame) continue;
                try
                {
                    bool done = request.Condition != null
                        ? request.Condition()
                        : Now(request.Unscaled) >= request.EndTime;
                    // Điều kiện có thể hủy token ngay trong lần kiểm tra này.
                    if (request.Token.IsCancellationRequested)
                    {
                        RemoveRequest(i);
                        request.Completion.TrySetCanceled(request.Token);
                    }
                    else if (done)
                    {
                        RemoveRequest(i);
                        request.Completion.TrySetResult(true);
                    }
                    else if (Now(true) >= request.TimeoutAt)
                    {
                        RemoveRequest(i);
                        request.Completion.TrySetException(new TimeoutException("Đã hết thời gian chờ điều kiện."));
                    }
                }
                catch (Exception exception)
                {
                    RemoveRequest(i);
                    request.Completion.TrySetException(exception);
                }
            }
        }

        internal static void Shutdown(AsyncWaitRunner owner)
        {
            if (runner != owner) return;
            shuttingDown = true;
            runner = null;
            CancelRequests();
        }

        private static void CancelRequests()
        {
            foreach (var request in requests) request.Completion.TrySetCanceled();
            requests.Clear();
        }
#endif
    }
}

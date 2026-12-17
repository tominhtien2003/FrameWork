using System;
using System.Buffers;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
#if UNITASK
using Cysharp.Threading.Tasks;
using Task = Cysharp.Threading.Tasks.UniTask;
using CompletionSource = Cysharp.Threading.Tasks.UniTaskCompletionSource;
#else
using System.Threading.Tasks;
using CompletionSource = System.Threading.Tasks.TaskCompletionSource<bool>;
#endif

namespace FrameWork
{
    /// <summary>
    /// Hàng đợi FIFO tự chạy, mỗi lần chỉ thực hiện một command.
    /// Tạo và điều khiển trên cùng main thread để giữ Unity SynchronizationContext.
    /// Gọi Dispose khi chủ sở hữu bị hủy; hàng đợi không tự hủy khi chuyển scene.
    /// Bật UNITASK để dùng UniTask cho API và command; không bật thì dùng System.Threading.Tasks.Task.
    /// </summary>
    public sealed class CommandQueue : IDisposable
    {
        private bool invoking;

        private sealed class Command
        {
            internal Func<CancellationToken, Task> Action;
            internal Action SyncAction;
            internal CancellationToken Token;
            internal readonly CompletionSource Completion = NewCompletion();
        }

        private readonly Queue<Command> pending = new Queue<Command>();
        private readonly int ownerThreadId = Thread.CurrentThread.ManagedThreadId;
        private CancellationTokenSource activeCancellation;
        private CompletionSource idle;
        private bool running;
        private bool disposed;
        private int maxCommandsPerFrame = 32;
        private int budgetFrame = -1;
        private int startedThisFrame;

        public CommandQueue()
        {
#if UNITASK
            if (!PlayerLoopHelper.IsMainThread)
                throw new InvalidOperationException("Tạo CommandQueue trên main thread của Unity.");
#endif
            if (SynchronizationContext.Current == null)
                throw new InvalidOperationException("Tạo CommandQueue trên main thread của Unity để giữ context khi await.");
        }

        /// <summary>Số command đang chờ, không tính command đang chạy.</summary>
        public int PendingCount => pending.Count;
        public bool IsRunning => running;

        /// <summary>Giới hạn số command bắt đầu trong một frame để tránh chiếm toàn bộ frame.</summary>
        public int MaxCommandsPerFrame
        {
            get => maxCommandsPerFrame;
            set
            {
                CheckThread();
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
                maxCommandsPerFrame = value;
            }
        }

        /// <summary>
        /// Thêm command và trả Task của riêng command đó. Lỗi không chặn các command sau.
        /// Bên gọi phải await hoặc xử lý Task trả về để nhận lỗi.
        /// </summary>
        public Task Enqueue(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
            => EnqueueCore(action, null, cancellationToken);

        private Task EnqueueCore(Func<CancellationToken, Task> action, Action syncAction, CancellationToken cancellationToken)
        {
            CheckThread();
            if (disposed) throw new ObjectDisposedException(nameof(CommandQueue));
            if (action == null && syncAction == null) throw new ArgumentNullException(nameof(action));
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            var command = new Command { Action = action, SyncAction = syncAction, Token = cancellationToken };
            pending.Enqueue(command);
            if (!running)
            {
                running = true;
                idle = NewCompletion();
                // PumpAsync xử lý lỗi của từng command và không phát lỗi ra Task nội bộ.
#if UNITASK
                PumpAsync().Forget();
#else
                _ = PumpAsync();
#endif
            }
            return command.Completion.Task;
        }

        /// <summary>Thêm hành động đồng bộ; hành động hoàn tất khi hàm trả về.</summary>
        public Task Enqueue(Action action, CancellationToken cancellationToken = default)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            return EnqueueCore(null, action, cancellationToken);
        }

        /// <summary>Chỉ chờ ngoài command. Không await chính queue hoặc lệnh phía sau từ trong command, kể cả sau await khác. lỗi từng command được nhận qua Task do Enqueue trả về.</summary>
        public Task WhenIdleAsync()
        {
            CheckThread();
            if (invoking) throw new InvalidOperationException("A command cannot await its own queue. Await WhenIdleAsync outside the command.");
            return running ? idle.Task : Task.CompletedTask;
        }

        /// <summary>Hủy các command chưa chạy, không ảnh hưởng command hiện tại.</summary>
        public void ClearPending()
        {
            CheckThread();
            CompleteCanceled(TakePending());
        }

        /// <summary>
        /// Xóa command chờ và yêu cầu hủy command hiện tại.
        /// Nếu command bỏ qua token, hàng đợi vẫn chờ command đó kết thúc để tránh chạy chồng.
        /// </summary>
        public void CancelAll()
        {
            CheckThread();
            // Tách việc cũ trước khi phát tín hiệu hủy vì callback có thể thêm việc mới.
            var canceled = TakePending();
            var cancellation = activeCancellation;
            activeCancellation = null;
            try
            {
                cancellation?.Cancel();
            }
            finally
            {
                CompleteCanceled(canceled);
            }
        }

        /// <summary>Đóng hàng đợi, hủy việc còn lại và không nhận command mới.</summary>
        public void Dispose()
        {
            CheckThread();
            if (disposed) return;
            disposed = true;
            CancelAll();
        }

        private async Task PumpAsync()
        {
            try
            {
                // Tránh thực thi action ngay trong Enqueue; giữ context của luồng gọi.
                await Task.Yield();
                while (pending.Count > 0)
                {
                    if (budgetFrame != Time.frameCount)
                    {
                        budgetFrame = Time.frameCount;
                        startedThisFrame = 0;
                    }
                    if (startedThisFrame >= maxCommandsPerFrame)
                    {
                        await WaitNextFrameAsync();
                        continue;
                    }
                    startedThisFrame++;
                    await ExecuteAsync(pending.Dequeue());
                }
            }
            finally
            {
                var completedIdle = idle;
                idle = null;
                running = false;
                // Callback hoàn tất có thể tạo một lượt chạy mới và thay trường idle.
                SetCompleted(completedIdle);
            }
        }

        private async Task ExecuteAsync(Command command)
        {
            Exception failure = null;
            try
            {
                using (var cancellation = CancellationTokenSource.CreateLinkedTokenSource(command.Token))
                {
                    activeCancellation = cancellation;
                    try
                    {
                        cancellation.Token.ThrowIfCancellationRequested();
                        if (command.SyncAction != null) command.SyncAction();
                        else
                        {
                            Task task;
                            invoking = true;
                            try { task = command.Action(cancellation.Token); }
                            finally { invoking = false; }
#if !UNITASK
                            if (task == null) throw new InvalidOperationException("Command phải trả về Task hợp lệ.");
#endif
                            await task;
                        }
                        cancellation.Token.ThrowIfCancellationRequested();
                    }
                    finally
                    {
#if UNITASK
                        // Command có thể chuyển sang worker thread; luôn quay về main thread trước khi điều khiển queue.
                        await UniTask.SwitchToMainThread();
#endif
                        if (ReferenceEquals(activeCancellation, cancellation)) activeCancellation = null;
                    }
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            // Dọn trạng thái và giải phóng CTS trước khi callback của bên gọi được chạy.
            if (failure is OperationCanceledException canceled)
                command.Completion.TrySetCanceled(canceled.CancellationToken);
            else if (failure != null)
                command.Completion.TrySetException(failure);
            else
                SetCompleted(command.Completion);
        }

        private ArraySegment<Command> TakePending()
        {
            if (pending.Count == 0) return default;
            var buffer = ArrayPool<Command>.Shared.Rent(pending.Count);
            pending.CopyTo(buffer, 0);
            var snapshot = new ArraySegment<Command>(buffer, 0, pending.Count);
            pending.Clear();
            return snapshot;
        }

        private static void CompleteCanceled(ArraySegment<Command> commands)
        {
            if (commands.Count == 0) return;
            try
            {
                foreach (var command in commands) command.Completion.TrySetCanceled();
            }
            finally { ArrayPool<Command>.Shared.Return(commands.Array, clearArray: true); }
        }

        private static async Task WaitNextFrameAsync()
        {
#if UNITASK
            await UniTask.NextFrame();
#else
            int frame = Time.frameCount;
            do { await Task.Yield(); } while (Time.frameCount == frame);
#endif
        }

        private void CheckThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != ownerThreadId)
                throw new InvalidOperationException("CommandQueue phải được điều khiển trên luồng đã tạo nó.");
        }

        private static CompletionSource NewCompletion() =>
#if UNITASK
            new UniTaskCompletionSource();
#else
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
#endif

        private static void SetCompleted(CompletionSource completion)
        {
#if UNITASK
            completion.TrySetResult();
#else
            completion.TrySetResult(true);
#endif
        }
    }
}

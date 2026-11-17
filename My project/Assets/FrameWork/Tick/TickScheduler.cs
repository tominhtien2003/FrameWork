using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [DefaultExecutionOrder(-1000)]
    public class TickScheduler : MonoBehaviour, ITickSystem
    {
        #region Fields & Properties
        public static TickScheduler Instance { get; private set; }
        private static bool _isQuitting;
    

        [Header("Intervals")]
        [SerializeField, Min(0.01f)] private float fastInterval = 0.1f;
        [SerializeField, Min(0.01f)] private float normalInterval = 0.25f;
        [SerializeField, Min(0.01f)] private float slowInterval = 1f;

        [Header("Timing")]
        [SerializeField] private bool useUnscaledTime;
        [SerializeField, Min(1)] private int maxCatchUpTicksPerFrame = 4;

        private readonly Dictionary<TickGroup, TickChannel> _channels = new Dictionary<TickGroup, TickChannel>();

        private readonly List<PendingOperation> _pendingOperations = new List<PendingOperation>();

        private bool _isTicking;
        private bool _isInitialized;
        private uint _lifecycleVersion;
        
        #endregion
        
        #region Lifecycle
        
        private void Awake()
        {
            Init();
        }
        public void Init()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureInitialized();
        }
        private void InitializeChannels()
        {
            _lifecycleVersion++;
            _channels.Clear();
            _channels.Add(TickGroup.Fast, new TickChannel(TickGroup.Fast, fastInterval));
            _channels.Add(TickGroup.Normal, new TickChannel(TickGroup.Normal, normalInterval));
            _channels.Add(TickGroup.Slow, new TickChannel(TickGroup.Slow, slowInterval));
            _isInitialized = true;
        }

        private void EnsureInitialized()
        {
            if (!_isInitialized)
            {
                InitializeChannels();
            }
        }
        private void Update()
        {
            if (!_isInitialized) return;

            float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (deltaTime <= 0f) return;

            uint version = _lifecycleVersion;
            UpdateChannel(_channels[TickGroup.Fast], deltaTime);
            if (!_isInitialized || version != _lifecycleVersion) return;
            UpdateChannel(_channels[TickGroup.Normal], deltaTime);
            if (!_isInitialized || version != _lifecycleVersion) return;
            UpdateChannel(_channels[TickGroup.Slow], deltaTime);
        }

        private void OnApplicationQuit()
        {
            _isQuitting = true;
        }

        private void OnDestroy()
        {
            Shutdown();
        }
        public void Shutdown()
        {
            _lifecycleVersion++;
            foreach (TickChannel channel in _channels.Values)
            {
                channel.Tickables.Clear();
                channel.Timer = 0f;
            }

            _pendingOperations.Clear();
            _channels.Clear();
            _isTicking = false;
            _isInitialized = false;

            if (Instance == this)
            {
                Instance = null;
            }
        }
        private void OnValidate()
        {
            fastInterval = Mathf.Max(0.01f, fastInterval);
            normalInterval = Mathf.Max(0.01f, normalInterval);
            slowInterval = Mathf.Max(0.01f, slowInterval);
            maxCatchUpTicksPerFrame = Mathf.Max(1, maxCatchUpTicksPerFrame);

            if (!_isInitialized) return;

            _channels[TickGroup.Fast].Interval = fastInterval;
            _channels[TickGroup.Normal].Interval = normalInterval;
            _channels[TickGroup.Slow].Interval = slowInterval;
        }
        #endregion
        
        #region API

        public IDisposable Register(TickGroup group, ITickable tickable)
        {
            EnsureInitialized();

            if (ReferenceEquals(tickable, null) || IsDestroyedUnityObject(tickable))
            {
                throw new ArgumentNullException(nameof(tickable));
            }

            if (!_channels.ContainsKey(group))
            {
                throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown tick group.");
            }

            if (WillBeRegistered(group, tickable))
            {
                throw new InvalidOperationException("This object is already registered in the tick group.");
            }

            if (_isTicking)
            {
                _pendingOperations.Add(new PendingOperation(true, group, tickable));
            }
            else
            {
                AddInternal(group, tickable);
            }

            uint version = _lifecycleVersion;
            return new DisposableAction(() =>
            {
                if (version == _lifecycleVersion) RequestUnregister(group, tickable);
            });
        }

        #endregion

        #region Ticking & Channel Logic

        private void UpdateChannel(TickChannel channel, float frameDeltaTime)
        {
            uint version = _lifecycleVersion;
            channel.Timer += frameDeltaTime;

            //Tính xem với tổng thời gian hiện tại, Channel này cần phải chạy bao nhiêu nhịp (tick)
            int dueTickCount = Mathf.FloorToInt(channel.Timer / channel.Interval);
            //nếu chưa đến thời điểm tick, thì sẽ không chạy tick nào cả.
            if (dueTickCount <= 0) return;

            //Bởi vì game có thể bị lag, nên có thể sẽ có nhiều tick cần phải chạy trong một frame,
            //nhưng để tránh việc chạy quá nhiều tick trong một frame, ta giới hạn số tick tối đa có thể chạy trong một frame.
            //Tối đa là maxCatchUpTicksPerFrame tick
            //Nếu còn dư tick thì sẽ được cộng dồn vào lần tick tiếp theo.
            int ticksToRun = Mathf.Min(dueTickCount, maxCatchUpTicksPerFrame);
            
            for (int tickIndex = 0; tickIndex < ticksToRun; tickIndex++)
            {
                //Nếu tick này là tick cuối cùng trong số tick cần chạy, và còn dư tick thì sẽ gom hết phần nợ còn lại vào nhịp cuối này luôn, để tránh việc dư tick sẽ bị bỏ qua.
                bool aggregateRemainingSteps = tickIndex == ticksToRun - 1 && dueTickCount > ticksToRun;
                
                //Tính số tick đã chạy, nếu còn dư tick thì sẽ cộng dồn vào lần tick tiếp theo.
                int elapsedSteps = aggregateRemainingSteps ? dueTickCount - ticksToRun + 1 : 1;
                
                //Tính thời gian đã trôi qua cho số tick đã chạy
                float elapsedTime = channel.Interval * elapsedSteps;
                
                //Cập nhật lại timer của channel, trừ đi thời gian đã trôi qua cho số tick đã chạy
                channel.Timer = Mathf.Max(0f, channel.Timer - elapsedTime);

                //Chạy tick cho channel này với thời gian đã trôi qua
                TickChannelOnce(channel, elapsedTime);
                if (!_isInitialized || version != _lifecycleVersion) return;
                
                //Sau khi tick xong, áp dụng các thao tác đang chờ (nếu có) để đảm bảo rằng các tickable mới được thêm vào hoặc xóa đi sẽ được xử lý đúng cách.
                ApplyPendingOperations();
            }
        }
        private void TickChannelOnce(TickChannel channel, float elapsedTime)
        {
            _isTicking = true;

            try
            {
                for (int i = 0; i < channel.Tickables.Count; i++)
                {
                    ITickable tickable = channel.Tickables[i];

                    if (IsDestroyedUnityObject(tickable))
                    {
                        _pendingOperations.Add(new PendingOperation(false, channel.Group, tickable));
                        continue;
                    }
                    if (tickable is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                    {
                        continue;
                    }

                    try { tickable.Tick(elapsedTime); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
            }
            finally
            {
                _isTicking = false;
            }
        }
        #endregion

        #region Internal Operations
        private void RequestUnregister(TickGroup group, ITickable tickable)
        {
            if (!_isInitialized || ReferenceEquals(tickable, null)) return;

            if (_isTicking)
            {
                _pendingOperations.Add(new PendingOperation(false, group, tickable));
                return;
            }

            RemoveInternal(group, tickable);
        }

        private void AddInternal(TickGroup group, ITickable tickable)
        {
            if (IsDestroyedUnityObject(tickable)) return;

            TickChannel channel = _channels[group];
            if (!ContainsReference(channel.Tickables, tickable))
            {
                channel.Tickables.Add(tickable);
            }
        }

        private void RemoveInternal(TickGroup group, ITickable tickable)
        {
            if (!_channels.TryGetValue(group, out TickChannel channel)) return;

            for (int i = channel.Tickables.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(channel.Tickables[i], tickable))
                {
                    channel.Tickables.RemoveAt(i);
                }
            }
        }
        private void ApplyPendingOperations()
        {
            if (_pendingOperations.Count == 0) return;

            for (int i = 0; i < _pendingOperations.Count; i++)
            {
                PendingOperation operation = _pendingOperations[i];

                if (operation.IsAdd)
                {
                    AddInternal(operation.Group, operation.Tickable);
                }
                else
                {
                    RemoveInternal(operation.Group, operation.Tickable);
                }
            }

            _pendingOperations.Clear();
        }

        #endregion
        
        #region Helper Methods
        
        private bool WillBeRegistered(TickGroup group, ITickable tickable)
        {
            bool willBeRegistered = ContainsReference(_channels[group].Tickables, tickable);

            for (int i = 0; i < _pendingOperations.Count; i++)
            {
                PendingOperation operation = _pendingOperations[i];
                if (operation.Group != group || !ReferenceEquals(operation.Tickable, tickable))
                {
                    continue;
                }

                willBeRegistered = operation.IsAdd;
            }

            return willBeRegistered;
        }
        private static bool ContainsReference(List<ITickable> tickables, ITickable target)
        {
            for (int i = 0; i < tickables.Count; i++)
            {
                if (ReferenceEquals(tickables[i], target)) return true;
            }

            return false;
        }
        private static bool IsDestroyedUnityObject(ITickable tickable)
        {
            return tickable is UnityEngine.Object unityObject && unityObject == null;
        }
        #endregion
        
        private sealed class TickChannel
        {
            public readonly TickGroup Group;
            public float Interval;
            public float Timer;
            public readonly List<ITickable> Tickables = new List<ITickable>();

            public TickChannel(TickGroup group, float interval)
            {
                Group = group;
                Interval = interval;
            }
        }
        private readonly struct PendingOperation
        {
            public readonly bool IsAdd;
            public readonly TickGroup Group;
            public readonly ITickable Tickable;

            public PendingOperation(bool isAdd, TickGroup group, ITickable tickable)
            {
                IsAdd = isAdd;
                Group = group;
                Tickable = tickable;
            }
        }
    }

    public sealed class DisposableAction : IDisposable
    {
        private Action _action;

        public DisposableAction(Action action)
        {
            _action = action ?? throw new ArgumentNullException(nameof(action));
        }

        public void Dispose()
        {
            Action action = _action;
            _action = null;
            action?.Invoke();
        }
    }
}

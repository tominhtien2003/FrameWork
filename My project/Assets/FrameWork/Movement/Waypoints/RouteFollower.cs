using System;
using UnityEngine;

namespace FrameWork
{
    public enum WaypointRouteMode { Once, Loop, PingPong }
    public enum RouteFollowerStatus { Idle, Moving, Waiting, Paused, Completed, Blocked }
    public enum RouteFailure { None, RouteChanged, WaypointMissing, CommandRejected, MovementInterrupted, PartialPath, Unreachable }

    /// <summary>Follows a shared route using this GameObject's selected Movement System.</summary>
    [AddComponentMenu("FrameWork/Movement/Route Follower")]
    [RequireComponent(typeof(MovementController))]
    [DisallowMultipleComponent]
    public sealed class RouteFollower : MonoBehaviour
    {
        [Tooltip("Tuyến waypoint trong scene. Nhiều follower có thể dùng chung một tuyến.")]
        [SerializeField] private WaypointRoute route;

        [Tooltip("Once: đi một lượt. Loop: lặp vòng. PingPong: đổi chiều khi đến cuối.")]
        [SerializeField] private WaypointRouteMode mode = WaypointRouteMode.Loop;

        [Tooltip("Chỉ số waypoint đầu tiên khi gọi Play. Điểm đầu danh sách có chỉ số 0.")]
        [SerializeField, Min(0)] private int startIndex;

        [Tooltip("Khi gọi Play, bắt đầu từ waypoint gần object nhất thay cho Start Index.")]
        [SerializeField] private bool startFromNearest;

        [Tooltip("Đi theo thứ tự giảm dần từ waypoint khởi hành.")]
        [SerializeField] private bool startBackwards;

        [Tooltip("Tự chạy khi bật object. Bật lại từ pool sẽ bắt đầu ở waypoint khởi hành.")]
        [SerializeField] private bool playOnEnable;

        [Tooltip("Khoảng chờ giữa các lần đọc trạng thái di chuyển, tính theo giây. 0 kiểm tra mỗi lần tick.")]
        [SerializeField, Min(0f)] private float arrivalCheckInterval = 0.05f;

        [Tooltip("Dùng thời gian thực để kiểm tra đến đích và chờ waypoint khi tự tick. Thời gian của backend được chỉnh riêng.")]
        [SerializeField] private bool useUnscaledTime;

        [Tooltip("Tắt tick tự động để gọi Tick(deltaTime) từ scheduler hoặc code của game.")]
        [SerializeField] private bool manualTick;

        private MovementController movement;
        private RouteFollowerStatus resumeStatus;
        private ulong commandVersion;
        private bool OwnsMovement => movement != null && movement.CommandVersion == commandVersion;
        private uint routeRevision;
        private float untilArrivalCheck;
        private bool started;

        public WaypointRoute Route => route;
        public WaypointRouteMode Mode { get => mode; set => mode = value; }
        public bool ManualTick { get => manualTick; set => manualTick = value; }
        public RouteFollowerStatus Status { get; private set; }
        public RouteFailure Failure { get; private set; }
        public int CurrentIndex { get; private set; } = -1;
        public int Direction { get; private set; } = 1;
        public float RemainingWait { get; private set; }
        public bool IsPlaying => Status is RouteFollowerStatus.Moving or RouteFollowerStatus.Waiting;

        public event Action<RouteFollower, int> WaypointReached;
        public event Action<RouteFollower> Completed;
        public event Action<RouteFollower, RouteFailure> Blocked;

        private void Awake() => movement = GetComponent<MovementController>();

        private void Start()
        {
            started = true;
            if (playOnEnable && Status == RouteFollowerStatus.Idle) Play();
        }

        private void OnEnable()
        {
            if (started && playOnEnable) Play();
        }

        private void OnDisable() => Stop();

        private void Update()
        {
            if (manualTick || !IsPlaying) return;
            float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (deltaTime > 0f) Tick(deltaTime);
        }

        /// <summary>Assigns a new route and stops the current run.</summary>
        public void SetRoute(WaypointRoute value)
        {
            if (route == value) return;
            Stop();
            route = value;
        }

        public bool Play() => startFromNearest ? PlayFromNearest(startBackwards) : PlayFrom(startIndex, startBackwards);

        public bool PlayFromNearest(bool backwards = false)
        {
            if (route == null || movement == null || !isActiveAndEnabled) return false;
            return PlayFrom(route.GetNearestWaypointIndex(movement.Position), backwards);
        }

        /// <summary>Starts toward an explicit waypoint. An invalid index leaves the current run unchanged.</summary>
        public bool PlayFrom(int index, bool backwards = false)
        {
            if (!isActiveAndEnabled || movement == null || route == null ||
                !route.TryGetWaypoint(index, out WaypointRoute.Waypoint waypoint)) return false;

            StopOwnedMovement();
            Direction = backwards ? -1 : 1;
            routeRevision = route.Revision;
            return Send(index, waypoint);
        }

        /// <summary>Moves to an explicit waypoint using the current direction.</summary>
        public bool GoToWaypoint(int index) => PlayFrom(index, Direction < 0);

        public bool TryGetCurrentWaypoint(out WaypointRoute.Waypoint waypoint)
        {
            if (route != null && route.Revision == routeRevision && route.TryGetWaypoint(CurrentIndex, out waypoint))
                return true;
            waypoint = default;
            return false;
        }

        public bool Pause()
        {
            if (!IsPlaying) return false;
            resumeStatus = Status;
            Status = RouteFollowerStatus.Paused;
            if (OwnsMovement)
            {
                movement.Stop();
                commandVersion = movement.CommandVersion;
            }
            return true;
        }

        public bool Resume()
        {
            if (Status != RouteFollowerStatus.Paused || !isActiveAndEnabled || !CheckRoute()) return false;
            if (resumeStatus == RouteFollowerStatus.Waiting)
            {
                Status = RouteFollowerStatus.Waiting;
                return true;
            }
            return SendCurrent();
        }

        public void Stop()
        {
            StopOwnedMovement();
            Status = RouteFollowerStatus.Idle;
            Failure = RouteFailure.None;
            CurrentIndex = -1;
            Direction = 1;
            RemainingWait = 0f;
        }

        public bool RetryCurrent()
        {
            return Status == RouteFollowerStatus.Blocked && isActiveAndEnabled && CheckRoute() && SendCurrent();
        }

        /// <summary>Skips the current point. Returns false if no next movement starts.</summary>
        public bool SkipCurrent()
        {
            if (!isActiveAndEnabled || CurrentIndex < 0 ||
                Status is RouteFollowerStatus.Idle or RouteFollowerStatus.Completed || !CheckRoute()) return false;
            return Advance();
        }

        /// <summary>Advances route logic. Set ManualTick before calling this from a scheduler.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsPlaying || !CheckRoute() || (movement != null && movement.IsPaused)) return;
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime)) return;

            if (!OwnsMovement) { Block(RouteFailure.MovementInterrupted); return; }
            if (Status == RouteFollowerStatus.Waiting)
            {
                RemainingWait = Mathf.Max(0f, RemainingWait - deltaTime);
                if (RemainingWait == 0f) Advance();
                return;
            }

            untilArrivalCheck -= deltaTime;
            if (untilArrivalCheck > 0f) return;
            untilArrivalCheck = Mathf.Max(0f, arrivalCheckInterval);

            switch (movement.Status)
            {
                case MovementStatus.Pending:
                case MovementStatus.Moving:
                    return;
                case MovementStatus.Arrived:
                    Status = RouteFollowerStatus.Waiting;
                    WaypointReached?.Invoke(this, CurrentIndex);
                    return;
                case MovementStatus.PartialPath:
                    Block(RouteFailure.PartialPath);
                    return;
                case MovementStatus.Unreachable:
                    Block(RouteFailure.Unreachable);
                    return;
                default:
                    Block(RouteFailure.MovementInterrupted);
                    return;
            }
        }

        private bool CheckRoute()
        {
            if (route != null && route.Revision == routeRevision) return true;
            if (Status != RouteFollowerStatus.Blocked || Failure != RouteFailure.RouteChanged)
                Block(RouteFailure.RouteChanged);
            return false;
        }

        private bool SendCurrent()
        {
            if (route.TryGetWaypoint(CurrentIndex, out WaypointRoute.Waypoint waypoint))
                return Send(CurrentIndex, waypoint);
            Block(RouteFailure.WaypointMissing);
            return false;
        }

        private bool Send(int index, WaypointRoute.Waypoint waypoint)
        {
            CurrentIndex = index;
            RemainingWait = waypoint.WaitSeconds;
            untilArrivalCheck = 0f;
            Failure = RouteFailure.None;
            Status = RouteFollowerStatus.Moving;

            if (movement != null && movement.MoveTo(waypoint.Anchor.position))
            {
                commandVersion = movement.CommandVersion;
                return true;
            }
            Block(RouteFailure.CommandRejected);
            return false;
        }

        private bool Advance()
        {
            // Skipping an in-flight command must not be treated as a nearby duplicate by NavMesh.
            if (Status == RouteFollowerStatus.Moving && OwnsMovement) movement.Stop();
            int direction = Direction;
            int end = direction > 0 ? route.Count : -1;

            if (TryFind(CurrentIndex + direction, end, direction, out int index, out WaypointRoute.Waypoint waypoint))
                return Send(index, waypoint);

            if (mode == WaypointRouteMode.Loop &&
                TryFind(direction > 0 ? 0 : route.Count - 1, CurrentIndex, direction, out index, out waypoint))
                return Send(index, waypoint);

            if (mode == WaypointRouteMode.PingPong)
            {
                direction = -direction;
                end = direction > 0 ? route.Count : -1;
                if (TryFind(CurrentIndex + direction, end, direction, out index, out waypoint))
                {
                    Direction = direction;
                    return Send(index, waypoint);
                }
            }

            if (Status == RouteFollowerStatus.Waiting) StopOwnedMovement();
            RemainingWait = 0f;
            Failure = RouteFailure.None;
            Status = RouteFollowerStatus.Completed;
            Completed?.Invoke(this);
            return false;
        }

        private bool TryFind(int start, int end, int step, out int index, out WaypointRoute.Waypoint waypoint)
        {
            for (index = start; index != end; index += step)
                if (route.TryGetWaypoint(index, out waypoint)) return true;
            waypoint = default;
            return false;
        }

        private void Block(RouteFailure reason)
        {
            StopOwnedMovement();
            Failure = reason;
            Status = RouteFollowerStatus.Blocked;
            Blocked?.Invoke(this, reason);
        }

        private void StopOwnedMovement()
        {
            if (IsPlaying && OwnsMovement) movement.Stop();
        }
    }
}

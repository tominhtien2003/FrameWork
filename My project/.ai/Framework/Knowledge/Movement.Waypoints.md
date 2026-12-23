<!-- FrameWork Knowledge v1 aaac936a3707aa812d659eae802d0f8181769c088126ac0dfee1b031d9f0e85c -->
# Movement.Waypoints

RouteFollower.SetRoute rồi Play hoặc PlayFromNearest. Xử lý lỗi bằng RetryCurrent hoặc SkipCurrent tùy hành vi.

- Movement/Waypoints/README.md
- Movement/Waypoints/RouteFollower.cs #384108a702a4 WaypointRouteMode RouteFollowerStatus RouteFailure RouteFollower SetRoute Play PlayFromNearest PlayFrom GoToWaypoint TryGetCurrentWaypoint Pause Resume Stop RetryCurrent SkipCurrent Tick
- Movement/Waypoints/WaypointRoute.cs #4a6486326ab5 WaypointRoute Waypoint TryGetWaypoint GetNearestWaypointIndex AddWaypoint SetWaypoint RemoveWaypointAt Clear

## API contracts
- @RouteFollower|qua các mốc,dãy cọc,chuỗi điểm,các điểm mốc,qua từng trạm,đi tuần,đi tuần tra,điểm giao hàng,dọc tuyến,đảo chiều,điểm tuần tra,đi theo tuyến,đi theo đường,trạm dừng,điểm kiểm tra,đi theo đường đua,đường dẫn,điểm trên đường,lộ trình,điểm mốc,waypoints,đi qua các điểm|Xử lý RouteFailure và dừng khi chủ thể bị vô hiệu.

## Test nhắc tên kiểu
- Tests/Runtime/ReviewGameplayTests.cs

<!-- FrameWork Knowledge v1 56751f31a4b11fe4479ea3987b32b8ab105144f32a0d7075602393a66438deaa -->
# Movement.Waypoints

RouteFollower.SetRoute rồi Play hoặc PlayFromNearest. Xử lý lỗi bằng RetryCurrent hoặc SkipCurrent tùy hành vi.

- Movement/Waypoints/README.md
- Movement/Waypoints/RouteFollower.cs #384108a702a4 WaypointRouteMode RouteFollowerStatus RouteFailure RouteFollower SetRoute Play PlayFromNearest PlayFrom GoToWaypoint TryGetCurrentWaypoint Pause Resume Stop RetryCurrent SkipCurrent Tick
- Movement/Waypoints/WaypointRoute.cs #4a6486326ab5 WaypointRoute Waypoint TryGetWaypoint GetNearestWaypointIndex AddWaypoint SetWaypoint RemoveWaypointAt Clear

## API contracts
- @RouteFollower|đi tuần,đi tuần tra,điểm giao hàng,dọc tuyến,đảo chiều,điểm tuần tra,đi theo tuyến,đi theo đường,trạm dừng,điểm kiểm tra,đường đua,đường dẫn,điểm trên đường,lộ trình,điểm mốc,waypoints,đi qua các điểm|Xử lý RouteFailure và dừng khi chủ thể bị vô hiệu.

## Test nhắc tên kiểu
- Tests/Runtime/ReviewGameplayTests.cs

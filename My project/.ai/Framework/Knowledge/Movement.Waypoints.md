<!-- FrameWork Knowledge v1 eb6fe8477f81c18e29e0b1b0f4e3287f918faf10252700b75ed9e3948af47bf9 -->
# Movement.Waypoints

RouteFollower.SetRoute rồi Play hoặc PlayFromNearest. Xử lý lỗi bằng RetryCurrent hoặc SkipCurrent tùy hành vi.

- Movement/Waypoints/README.md
- Movement/Waypoints/RouteFollower.cs #384108a702a4 WaypointRouteMode RouteFollowerStatus RouteFailure RouteFollower SetRoute Play PlayFromNearest PlayFrom GoToWaypoint TryGetCurrentWaypoint Pause Resume Stop RetryCurrent SkipCurrent Tick
- Movement/Waypoints/WaypointRoute.cs #4a6486326ab5 WaypointRoute Waypoint TryGetWaypoint GetNearestWaypointIndex AddWaypoint SetWaypoint RemoveWaypointAt Clear

## Test nhắc tên kiểu
- Tests/Runtime/ReviewGameplayTests.cs

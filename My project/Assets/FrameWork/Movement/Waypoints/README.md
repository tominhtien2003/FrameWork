# Waypoint Route

Dùng chung cho **NavMesh Movement** và **Tween Movement**. Script game chỉ cần `using FrameWork;`.

## Setup

1. Tạo GameObject chứa **Waypoint Route**. Thêm điểm bằng cách kéo các Transform vào danh sách **Waypoints**.
2. Nếu các điểm là object con trực tiếp, chọn **Lấy waypoint từ object con (đặt lại thời gian chờ)** trong menu của component. Unity lấy thứ tự Hierarchy. Có thể Undo. Chọn route để xem đường nối và chỉ số trong Scene View.
3. Trên object cần đi, gắn **Movement Controller** và chọn một backend. Thêm **Route Follower**, rồi kéo route vào ô **Route**.
4. Chọn **Once**, **Loop** hoặc **Ping Pong**. Đặt **Start Index**, bật **Start From Nearest** nếu muốn lấy điểm gần nhất, hoặc đặt **Start Backwards** để đi chiều ngược. Bật **Play On Enable** nếu muốn tự chạy khi object được bật.

Mỗi waypoint có thời gian chờ riêng. Nhiều object có thể dùng chung route và khởi hành từ những chỉ số khác nhau. Tiến độ đi và thời gian chờ thuộc từng follower. Một tuyến chỉ còn một điểm hợp lệ sẽ kết thúc sau điểm đó. Các điểm thiếu neo trên chặng tiếp theo được bỏ qua.

## Gọi từ code

```csharp
using FrameWork;

public static class PatrolCommands
{
    public static bool StartPatrol(RouteFollower follower, WaypointRoute route, int startIndex)
    {
        follower.SetRoute(route);
        follower.Mode = WaypointRouteMode.PingPong;
        return follower.PlayFrom(startIndex);
    }
}
```

| API | Dùng khi |
| --- | --- |
| `Play()`, `PlayFrom(index, backwards)`, `PlayFromNearest(backwards)` | Khởi hành theo Inspector, từ điểm chỉ định hoặc từ điểm gần nhất. |
| `GoToWaypoint(index)`, `SkipCurrent()`, `RetryCurrent()` | Nhảy tới điểm, bỏ qua điểm hiện tại hoặc thử lại sau khi bị chặn. |
| `Pause()`, `Resume()`, `Stop()` | Tạm dừng, tiếp tục hoặc kết thúc. Pause khi đang đợi giữ thời gian chờ còn lại. Pause khi đang đi sẽ gửi lại đích hiện tại lúc Resume. |
| `Status`, `Failure`, `CurrentIndex`, `Direction`, `RemainingWait` | Đọc tiến độ và nguyên nhân bị chặn. |
| `WaypointReached`, `Completed`, `Blocked` | Nối logic gameplay và hiệu ứng từ code. |
| `ManualTick = true`, `Tick(deltaTime)` | Tự chia lượt cập nhật bằng scheduler của game. |
| `AddWaypoint`, `SetWaypoint`, `RemoveWaypointAt`, `Clear` | Chỉnh dữ liệu route. Gọi `PlayFrom` hoặc `PlayFromNearest` để chạy lại sau khi sửa tuyến đang chạy. |

## Hành vi và hiệu năng

- Route lấy vị trí world của neo khi gửi lệnh. Nếu cần cập nhật lại vị trí của một neo đang di chuyển, gọi `GoToWaypoint` hoặc tiếp tục từ Pause. Các lần đọc danh sách và chuyển điểm dùng chỉ số và kiểu giá trị.
- `RouteFollower` chỉ điều khiển logic tuyến. Movement vẫn chạy ở backend giữa các lần kiểm tra. **Arrival Check Interval** mặc định là 0,05 giây. Đặt 0 nếu muốn đọc trạng thái ở mỗi lượt tick. Không có coroutine hoặc tween riêng cho thời gian chờ.
- Lỗi gửi lệnh, đường một phần và đường không tới được đưa follower về **Blocked** và dừng movement. Dùng `RetryCurrent`, `SkipCurrent` hoặc chọn lại điểm. Với một tuyến vừa sửa, chọn lại điểm để tránh dùng nhầm chỉ số.
- Khi cần giao movement cho logic khác, gọi **Pause** hoặc **Stop** trước khi gửi lệnh trực tiếp tới `MovementController`. Nếu bot ở trong pool, follower dừng khi object bị tắt. **Play On Enable** cho phép chạy lại từ cấu hình ban đầu.


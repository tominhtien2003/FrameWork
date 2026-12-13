# Movement

Chọn cách di chuyển cho từng GameObject. Code gameplay dùng `using FrameWork;` và tham chiếu assembly `FrameWork` nếu có asmdef riêng. Module chạy độc lập với hệ thống bot.

## Gắn vào object

1. Thêm **NavMesh Movement** hoặc **Tween Movement** lên GameObject.
2. Thêm **Movement Controller** trên cùng GameObject. Kéo component đã chọn vào ô **Movement System**. Khi thêm Controller sau backend, Unity tự điền backend đầu tiên.
3. Với NavMesh, đặt object trên NavMesh đã bake và chỉnh tốc độ, gia tốc, bán kính và khoảng dừng trên **NavMeshAgent**. Với Tween, chỉnh **Speed**, **Ease** và **Use Unscaled Time** trên **Tween Movement**.

Chỉ backend được chọn nhận lệnh. Có thể để cả hai backend trên cùng object rồi gọi `SetSystem` lúc chạy. Controller dừng backend cũ và giải phóng quyền điều khiển trước khi chọn backend mới. Khi chọn Tween, Controller tạm tắt agent nếu NavMesh Movement từng giữ một agent đang bật. Chọn lại NavMesh sẽ bật lại agent. Đổi system không tự chuyển đích cũ sang backend mới.

## API

```csharp
using FrameWork;
using UnityEngine;

public sealed class MoveExample : MonoBehaviour
{
    [SerializeField] private MovementController movement;

    public void GoTo(Transform goal)
    {
        if (goal != null) movement.MoveTo(goal.position);
    }

    public void Halt() => movement.Stop();
}
```

- `MoveTo(Vector3)` gửi đích theo tọa độ world. Giá trị `true` xác nhận đã nhận lệnh, kể cả khi backend đang xử lý đích tương đương.
- `Stop()` hủy lệnh hiện tại. `Warp(Vector3)` đặt vị trí tức thì, trả về kết quả và hủy lệnh cũ khi thành công.
- `Status` cho biết `Unavailable`, `Idle`, `Pending`, `Moving`, `Arrived`, `PartialPath` hoặc `Unreachable`. Đọc trạng thái khi logic cần. NavMesh có thể trả `Pending` trước khi Unity tính xong đường. `PartialPath` cho biết agent có thể đi đến một điểm trung gian nhưng không tới đích cuối. [Unity 2022.3 — SetDestination](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/AI.NavMeshAgent.SetDestination.html)
- Với `TweenMovement`, gọi `MoveToOver(position, seconds)` khi cần thời lượng cụ thể. Tween đi thẳng qua Transform, phù hợp cho chuyển động dàn dựng hoặc neo UI theo tọa độ world. NavMesh dùng cho đường đi quanh vật cản.
- Backend có thể được gọi trực tiếp nếu GameObject dùng một kiểu di chuyển cố định. Để thêm backend mới, kế thừa `MovementSystem` và triển khai `Status`, `TryMoveTo`, `TryWarp`, `Stop`. Nếu backend dùng một driver riêng, dùng `OnControlChanged` để bật/tắt driver khi đổi system.

## Hiệu năng

Movement không chạy `Update()` riêng. NavMesh tính đường trong engine và bỏ qua yêu cầu gần trùng khi đường hiện tại còn dùng được. Tween dùng PrimeTween với callback tái sử dụng. Capacity của PrimeTween nên được chuẩn bị theo tổng số tween đồng thời của game. Tránh để Animator root motion, Rigidbody động hoặc script khác cùng ghi Transform khi backend đang điều khiển object.

Để đi theo danh sách điểm có thời gian chờ, dùng [Waypoint Route và Route Follower](Waypoints/README.md).



## Tạm dừng và tốc độ

MovementController.Pause() giữ đích hiện tại, Resume() tiếp tục. IsPaused tách khỏi Status. RouteFollower dừng đếm thời gian khi controller pause. SpeedMultiplier nhận số hữu hạn lớn hơn 0, mặc định 1. Đổi multiplier khi pause vẫn giữ pause. NavMesh khôi phục tốc độ gốc khi Stop. Tween dùng timeScale, kể cả MoveToOver. SetSystem dừng lệnh cũ và giữ thiết lập tốc độ, pause. Backend tùy chỉnh cần override ApplyPlayback để áp dụng Paused và SpeedScale.

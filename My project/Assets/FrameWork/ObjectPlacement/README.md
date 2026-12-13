# Object Placement

Đặt vật thể chữ nhật trên lưới. Dùng mặt phẳng XZ cho xây dựng và trang trí 3D hoặc XY cho puzzle 2D. Mỗi vật thể có footprint theo ô, với góc xoay từng bước 90°.

## Thử ngay

Mở `Examples/Object Placement Playground.unity` và bấm **Play**. Chọn kích thước, rê chuột vào lưới và click đặt. Bấm **R** để xoay, **Esc** để hủy và **Backspace** để gỡ vật thể vừa đặt. Các nút trên màn hình cũng cho đổi kích thước, xoay, hủy, gỡ và reset.

Thử đặt footprint `2 x 1` ở sát mép rồi xoay. Rê lên ô đỏ sẫm hoặc một vật thể đã đặt để thấy lý do placement bị chặn. Gỡ vật thể rồi đặt lại vào chỗ cũ.

Scene mẫu dùng chuột và Input Manager của project. Runtime không đọc input nên dùng được với chuột, cảm ứng, tay cầm hoặc input tự viết.

## Lắp vào scene của bạn

1. Thêm `PlacementGrid`. Đặt transform tại góc bắt đầu của lưới và cấu hình **Width**, **Height**, **Cell Size**. Bật **Use XY Plane** cho 2D. Dùng **Blocked Cells** cho ô cấm đặt.
2. Gắn `PlacementObject` lên root prefab. Đặt pivot prefab ở tâm footprint trên mặt lưới. Tạo asset **Create > FrameWork > Object Placement > Item** rồi gán prefab và footprint.
3. Thêm `PlacementController` và gán grid. Preview là tùy chọn. Có thể thêm `PlacementPreview` vào một cube độc lập, bỏ collider và dùng material tint qua `_Color` hoặc `_BaseColor`. Giữ parent của preview và object đã đặt ở scale 1.
4. Sau khi chọn item, gọi `Begin(item)`. Cập nhật aim từ camera hoặc gọi `AimCell(cell)` nếu điều khiển bằng ô. Gọi `Rotate()`, `TryPlace(out var placed)` và `Cancel()` từ input. Nếu trỏ vào UI, gọi `ClearAim()`. Gọi `placed.Remove()` để gỡ.

```csharp
controller.Begin(item);
controller.Aim(camera.ScreenPointToRay(pointerPosition));
if (confirmed && controller.TryPlace(out var placed))
{
    // Xử lý logic game sau khi vật thể đã được đặt.
}
```

Ô trỏ là góc footprint. Tâm vật thể tự cập nhật khi footprint đổi chiều. Controller cho phép đặt lặp lại cho tới khi hủy hoặc chọn item khác. Ô bị chặn là dữ liệu của lưới. Dùng `grid.Board.TrySetBlocked(cell, true)` để đưa vật cản trong scene vào lưới lúc chạy.

## Dùng pool hoặc object sẵn có

Gọi `Begin(footprint)` rồi dùng `TryReserveCurrent(out reservation, out pose)`. Khi thành công, lấy object từ pool và áp dụng `pose`. Giữ reservation cùng với object và gọi `reservation.Release()` khi trả về pool hoặc khi lấy object thất bại. Một reservation cũ không thể giải phóng ô của vật thể đặt sau.

`TryPlace()` dùng Instantiate cho prefab và `PlacementObject.Remove()` dùng Destroy. Nếu placement dày, dùng luồng reservation và pool để tái sử dụng object.

## Chi phí runtime

- Board cấp phát một mảng ô khi tạo. `Check()`, giữ ô và giải phóng chỉ duyệt footprint, không cấp phát collection tạm.
- Preview dùng lại một renderer và một MaterialPropertyBlock. Chỉ ghi transform hoặc màu khi thay đổi. Tạo board và bật preview trong lúc setup để đo steady state.
- Khi đo cả luồng trong Unity Profiler, tập trung vào `PlacementController.Aim` và `PlacementPreview.Show`. Scene demo dùng IMGUI và tạo prefab theo click, nên chi phí demo và Instantiate cần đo riêng.


## Bố cục có lịch sử

Tạo PlacementLayout(grid, parent, prefabs) với dictionary ánh xạ khóa ổn định sang PlacementObject. Gọi TryPlace("bench", origin, new Vector2Int(2, 1), 0), TryMove(index, origin, turns), TryRemove(index), Undo(), Redo(). Dùng GetObject(index) để đọc, mọi thao tác thay đổi phải đi qua layout. Parent phải active. Layout quản lý riêng các object do nó tạo, không tự thu thập object của controller.

SaveJson() trả chuỗi phiên bản 1, game tự chọn nơi lưu. LoadJson(json) kiểm tra prefab, kích thước, biên, ô cấm, chồng lấn và reservation ngoài trước khi thay thế. Hỗ trợ 64 bước Undo. Snapshot lưu bố cục, không lưu state riêng của component. Các lệnh chỉnh bố cục sao chép board và tạo mảng, chỉ dùng khi xác nhận thao tác. Dùng AimCell khi kéo preview.

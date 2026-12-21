# ArrowIndicator

## Thử trong Playground

Mở `Examples/ArrowIndicator Playground.unity`, bấm Play. Scene dùng trực tiếp prefab HUD.
- **8 directions** thử 8 mục tiêu qua rìa màn hình. Pause dừng chuyển động.
- **Behind** chuyển mục tiêu ra trước hoặc sau camera.
- **Cluster** chuyển giữa một nhóm +9 và mười hướng.
- **Live style** đổi sprite và màu mà không đăng ký lại.
- **Reset case** đặt lại mục hiện tại. **Hide panel** thu gọn bảng điều khiển.

## Kéo thả vào scene

1. Kéo `Prefabs/ArrowIndicatorHUD.prefab` vào gốc scene. Prefab có Canvas Overlay,
   CanvasScaler và ArrowIndicator. Đặt Sorting Order cho phù hợp với HUD của game.
2. Gán World Camera và Distance Origin (thường là nhân vật). Trong **Styled Targets**,
   thêm một phần tử cho mỗi mục tiêu. Gán **Target**, **Icon**, **Color** và tùy chọn **Anchor**
   là IndicatorTarget. Anchor cung cấp WorldPosition, Target quyết định vòng đời.
3. Dùng **Initial Targets** cho các điểm dùng Tint mặc định. Khi trùng Target,
   cấu hình đầu tiên trong Styled Targets được ưu tiên. Các danh sách khởi tạo được đọc trong Awake.
4. Mở `Prefabs/ArrowMarker.prefab` để chỉnh kích thước icon, font, nhãn khoảng cách.
   Giữ các tham chiếu Direction, Icon và Distance trên ArrowMarkerView. Dùng sprite trắng nền trong
   để màu tint lên đúng. Mũi tên xoay quanh icon ngoài màn hình. Không gán icon sẽ hiện hình thoi
   trong màn hình. Nhãn trắng để giữ độ tương phản, nhóm dùng giao diện mục tiêu đại diện.

## Dùng Canvas có sẵn

Gắn ArrowIndicator lên RectTransform stretch toàn màn hình dưới Canvas Overlay hoặc Screen Space Camera. Dùng panel riêng, không có LayoutGroup. Cần TMP Essentials. Gán World Camera hoặc dùng Camera.main. Distance Origin mặc định là camera. Một đơn vị thế giới tương ứng một mét.

Kéo Transform vào Initial Targets hoặc gọi:

```csharp
arrows.Track(destination, homeIcon, Color.cyan);
arrows.SetStyle(destination, alertIcon, Color.yellow);
arrows.Track(vehicle.transform, vehicle, carIcon, Color.white); // vehicle là IndicatorTarget
arrows.Track(tree.transform, tree); // tree là IndicatorTarget, dùng WorldPosition
arrows.Untrack(destination);
arrows.Clear();
```

SetStyle trả false nếu mục tiêu chưa được đăng ký. Thay đổi hiển thị ở lần Refresh tiếp theo.
Mỗi Transform có một marker. Track trả false nếu null hoặc trùng. Không cần IndicatorManager. Marker tự tạo, tái dùng trong panel và không nhận raycast. Target inactive tạm ẩn, target bị hủy tự bỏ ở Refresh kế tiếp. Gọi Untrack trước khi trả target vào pool gameplay.

LateUpdate cập nhật hình thoi trong màn hình và mũi tên ở viền. Nhãn +N đếm các marker bị gộp vào marker đăng ký trước. Giới hạn vùng HUD bằng panel và Padding theo đơn vị Canvas. Tắt Use Safe Area khi panel đã tự xử lý vùng an toàn. Dùng cho số ít mục tiêu HUD vì so sánh giao nhau theo từng cặp.

Kiểm tra 8 hướng, phía sau camera, đổi tỷ lệ màn hình, 10 điểm trùng hướng, tắt và bật panel, hủy target và thao tác xuyên qua marker.

## Đo hiệu năng

Bản Full có IndicatorPerformanceTests.ArrowRefresh trong Play Mode. So sánh 16 và 64 mục tiêu,
camera tĩnh, camera di chuyển và cụm trùng hướng. Sau 100 lượt warm-up, test lấy trung vị 9 lô,
mỗi lô 100 lượt. GC tính trên luồng gọi. Phép đo không bao gồm dựng Canvas hoặc GPU.
Chỉ marker đại diện cập nhật UI. Mỗi lần Refresh vẫn chiếu lại tọa độ và kiểm tra gom nhóm.
Dùng SetStyle khi đổi màu hoặc icon vì module lưu trạng thái đã vẽ để tránh ghi lặp.

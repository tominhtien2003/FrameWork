# Target Scanner

Module quét mục tiêu độc lập, dùng chung `using FrameWork;` cho 2D và 3D. Gắn **Target Scanner** lên bot, tháp hoặc vùng quét. Chọn **Physics Mode**, **Target Layers** và **Radius**. Scanner chỉ chạy khi gameplay gọi.

Chọn GameObject có scanner để xem bán kính trong Scene View. Chế độ 2D vẽ vòng tròn trên mặt phẳng XY. Chế độ 3D vẽ khung hình cầu. Tâm là **Origin**, hoặc vị trí scanner nếu để trống. Gán `scanner.Radius = 6f;` để đổi bán kính cho các lượt quét tiếp theo. Bán kính 0 tắt quét.

- **Layer** áp dụng trên collider. **Required Tag** áp dụng trên mục tiêu hoặc collider theo **Tag Source**. Dùng tên tag đã khai báo hoặc để trống.
- **Scan Target** là marker tùy chọn. Gắn lên root để các collider con trả về cùng một mục tiêu. Marker còn có điểm ngắm, phe và trạng thái cho phép quét. Nếu không có marker thì scanner dùng Rigidbody cha hoặc Transform của collider. Khi lọc theo component, Transform của component được ưu tiên trước Rigidbody.
- **Component** dùng overload generic. Component có thể nằm trên collider hoặc trên cha. Các điều kiện đang bật kết hợp theo AND. Predicate tái sử dụng hỗ trợ luật OR hoặc điều kiện riêng. Predicate nên chỉ đọc dữ liệu và không gọi quét lại trên cùng scanner.
- **Obstacle Layers** chỉ gồm vật cản. Để đối tượng quét và mục tiêu ngoài mask này. Raycast bỏ qua trigger. Góc nhìn dùng Forward trong 3D hoặc Right trong 2D. 2D bỏ qua Z khi đo khoảng cách.
- Nếu scanner đặt trên một object con của bot, gán **Self Root** là root của bot để bỏ qua toàn bộ collider của chính nó.

## API

```csharp
using FrameWork;

// Tìm gần nhất. hit.Target là Transform, hit.AimPosition là vị trí chụp ở lượt quét.
scanner.TryFindNearest(out TargetScanHit hit);

// Yêu cầu một component cụ thể, nếu dự án có lớp Health.
scanner.TryFindNearest<Health>(out var health);

// Giữ mục tiêu cũ nếu còn hợp lệ và ứng viên gần hơn chưa đủ khoảng cách.
scanner.Scan();
var target = scanner.CurrentTarget;

// Dùng lại mảng do game cấp sẵn. Chỉ đọc phần tử 0..count-1.
int count = scanner.ScanNonAlloc(results, out bool truncated);
```

Dùng `Scan<T>` để vừa giữ mục tiêu vừa lấy component. `TeamMask = 1 << 2` chỉ nhận mục tiêu có marker thuộc phe 2. `TeamMask = -1` tắt lọc phe. `Clear()` bỏ mục tiêu đang giữ.

## Hiệu năng

Bộ đệm vật lý và bộ lọc mục tiêu trùng được cấp sẵn ở `Awake`. Có thể gọi `Warmup()` trước lượt quét đầu. Khi quét nhiều mục tiêu, kết quả không sắp xếp. Khi tìm gần nhất, scanner chỉ giữ mục tiêu tốt nhất và mục tiêu cũ còn hợp lệ.

`PhysicsBufferFull` hoặc `truncated` có nghĩa kết quả có thể thiếu. Khi bộ đệm physics đầy, mục tiêu gần nhất chỉ được xác định trong nhóm collider đã nhận. Tăng **Buffer Capacity** hoặc thu hẹp layer/bán kính nếu thường gặp trường hợp này.

Gọi scanner theo lịch gameplay hoặc lượt bot. Tái dùng buffer và predicate. Lambda bắt biến tạo mới ở nơi gọi có thể cấp phát.



## Chọn theo điểm

Dùng scanner.TryFindBest(TargetScanner.LowestHealth, out var hit) để chọn tỷ lệ máu thấp nhất. Game cập nhật ScanTarget.HealthFraction trong khoảng 0 đến 1. Mục tiêu không có marker bị bỏ qua khi chọn theo máu. HighestPriority dùng Priority, mặc định 0 khi thiếu marker. Có thể truyền hàm chấm điểm riêng. Điểm hữu hạn cao nhất thắng, hòa thì lấy gần hơn. Hàm không ghi CurrentTarget. Kiểm tra PhysicsBufferFull nếu nhiều collider.

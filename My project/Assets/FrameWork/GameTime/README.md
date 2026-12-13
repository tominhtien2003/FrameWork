# Game Time

DailyLogin, DailyTask và Wheel Lucky mặc định đổi ngày lúc 0 giờ địa phương. Để dùng cùng mốc 5 giờ sáng Việt Nam cho mọi người chơi, thêm một **FrameWork > Game Time** vào scene khởi động. Tắt **Use Device Zone**, đặt **Offset Minutes** bằng 420 và **Reset Hour** bằng 5. Kéo hàm cập nhật UI vào **On New Day**.

```csharp
using FrameWork;

// Trong phương thức xử lý nút
GameTime.Speed = 0.5f;
GameTime.Pause();
GameTime.Resume(); // Tiếp tục ở tốc độ 0,5
int day = GameTime.DayKey; // yyyyMMdd
```

Giờ lịch vẫn chạy khi tạm dừng. Tuần bắt đầu thứ Hai. Khi bỏ qua nhiều ngày, mỗi sự kiện chỉ gọi một lần. Đặt Offline Key riêng cho từng hồ sơ để đọc OfflineSeconds, giới hạn bằng Max Offline Hours.

Sau Awake của controller, gọi `GameTime.Clock.SyncServer(utc)` với DateTime UTC do backend cung cấp. Đồng hồ không tự gọi mạng. Với phần thưởng có giá trị, backend cần xác nhận giao dịch. Dùng `new GameClock()` riêng khi thử Advance để tránh ảnh hưởng lịch nhận thưởng.

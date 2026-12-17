# Reward System

Dùng RewardService làm nơi cấp thưởng duy nhất. Mỗi nguồn cần SaveKey riêng theo profile và một chuỗi ID tăng dần. Không dùng lại khóa của profile khác hoặc xóa riêng khóa .sequence.

```csharp
// Giữ rewards trong suốt vòng đời profile.
var rewards = new RewardService(inventory);
rewards.Bind(login);
rewards.Bind(tasks);
rewards.Bind(wheel);
// Thực hiện sau khi manager và popup đã khởi tạo.
bool loginReady = rewards.Recover(login);
bool tasksReady = rewards.Recover(tasks);
bool wheelReady = rewards.Recover(wheel);
```

1. Gọi Claim hoặc Spin như cũ. Bind chỉ đăng ký callback, không tự phát lại giao dịch. Khi dùng RewardService, bỏ handler cấp tiền cũ. Gọi Unbind(source) khi tháo một nguồn hoặc Dispose() khi kết thúc profile. Sau `Dispose`, các lệnh `Bind`, `Recover` và `TryGrant` ném `ObjectDisposedException`. Tạo service mới cho ví mới.
2. Nguồn ghi Pending trước callback. TryGrant kiểm tra toàn bộ phần thưởng và ghi số dư cùng biên nhận mới nhất của nguồn. ID trùng và payload giống trả AlreadyApplied. ID cũ hơn hoặc trùng ID nhưng khác payload trả Rejected. Chỉ dùng TryGrant cho nguồn tin cậy tuân thủ thứ tự này.
3. Khi giao dịch bị từ chối, callback ném InvalidOperationException để giữ Pending. DailyLogin và DailyTask chuyển lỗi ra game. Wheel ghi log. Dọn chỗ trống hoặc khôi phục catalog, sau đó gọi Recover đúng profile. Recover trả false nếu còn bận hoặc chưa thể xác nhận. Tránh đổi profile giữa lượt.
4. Khi mở lại sau gián đoạn, Recover cấp phần chưa ghi hoặc chỉ xác nhận biên nhận đã có. Không gọi Acknowledge thủ công khi dùng adapter này. PlayerPrefs không phải lưu trữ chống gian lận và không bảo đảm khôi phục khi thiết bị hỏng. Giao dịch có giá trị thực cần đối soát với server.

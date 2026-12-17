# Rà soát Unity FrameWork 2.3 ngày 18/12/2026

Đã rà soát theo nhóm module và chạy các bộ test của repo trên bản sao Assets, Unity 6000.3.29f1 Windows. Ưu tiên dữ liệu, luồng cấp thưởng, gameplay, chi phí runtime và quy trình cài đặt. Theo quy ước repo, bỏ qua thay đổi nội bộ EventBus, Base UI, Tick và Tutorial. Có xét UI tính năng. Độ phủ phụ thuộc các ca kiểm thử hiện có.

## Lỗi dữ liệu và giao dịch đã sửa

| Vị trí | Tình huống | Hành vi sau sửa |
|---|---|---|
| Foundation/SaveService | Cloud v1 thiếu profile hoặc file bị ghi bởi instance khác | Yêu cầu đúng profile, ghi thành công trước khi thay dữ liệu trong RAM. Vẫn đọc v1 local. |
| Foundation/SaveService, Data/PendingReward | Chuỗi ba byte bị GetInt đọc thành số hợp lệ | Kiểm tra cả GetString. Trên Editor này chuỗi bad được đọc thành 6578530. |
| DailyLogin, Tasks, Wheel Lucky | Sequence sai kiểu, âm, 0 hoặc hết miền Int32 | Chặn trước khi trừ lượt, sao hoặc ghi đè. Khi có pending hợp lệ vẫn cho đối soát và xác nhận. |
| UI/Wheel Lucky | Bộ đếm âm, ngày không hợp lệ | Không cho quay miễn phí hoặc mở Ads để tránh ghi đè dữ liệu hỏng. |
| Integrations/PurchaseService | Token đã hủy hoặc dispose khi ví báo Changed | Không mở mua nếu đã hủy. Nếu đã ghi ví, trả Applied và hoãn xác nhận đến lần phát lại. |

Khi khóa thưởng hỏng, đối soát biên nhận trong Inventory và bản sao lưu trước khi sửa. Không xóa sequence để bắt đầu lại từ 1.

## Gameplay và công cụ

- ComponentPool.Count loại trừ ô trống do TrimInactive. Warmup và ScheduleWarmup lấp lại các ô trống, giữ lease đang chạy.
- Ability dùng cùng độ chính xác float với đồng hồ đầu vào. Đã thử hồi chiêu từ 0,1 giây thêm 0,4 giây. FollowTarget từ chối vô cực và giữ lệnh di chuyển hiện tại.
- ActionTemplates tái sử dụng chuỗi trạng thái và nhãn XP. Health Check dùng chung snapshot component, đường dẫn prefab và kế hoạch sửa trong một lượt quét. Repairs chỉ lập kế hoạch khi thiếu config.
- GameTable.Diff nhận biết đảo thứ tự. Config Validator kiểm tra schema và preset của Config.table.csv nhận diện qua prefab và asmdef do Generator tạo. Nếu đổi tên hoặc di chuyển các file này, chỉ còn kiểm tra bảng chung.
- Installer chặn cập nhật giữ lại nhiều Unsafe DLL. Khi có một DLL ngoài và một bản do installer quản lý, xem trước -Update -ReplaceModules với toàn bộ nhóm muốn giữ. Nếu có nhiều DLL ngoài, xử lý trùng trước.

## Kết quả cuối

- 150/150 Edit Mode và 216/216 Play Mode. Không có ca bỏ qua hoặc chưa kết luận. Test-FrameWorkImport.ps1 và git diff --check đạt. So khớp SHA-256 của 340 file C#, asmdef, asmref và JSON. Không tính test từ game sinh tạm ngày 17/12.
- GC.GetAllocatedBytesForCurrentThread không phát hiện mẫu 1 KB. RuntimeAllocationTests dùng thêm ProfilerRecorder trên thread hiện tại, có kiểm tra sau Reset và Start. Không ghi nhận sự kiện GC.Alloc sau làm nóng cho 1.000 lần đọc Status của từng mẫu Runner, Survivor và Tower Defense. Kết quả chỉ áp dụng cho đoạn đo, không bao gồm vẽ toàn bộ GUI.
- Một lần chạy Editor đo 20 đợt Pool ở cỡ 32, 256 và 1.000 lần lượt mất tổng 0,828 ms, 6,662 ms và 33,922 ms. Mười lần cập nhật Inventory trên 1.000 item mất tổng 9,99 ms. Lưu JSON vẫn phụ thuộc kích thước kho. Không dùng số 0 byte của benchmark Inventory vì đối chứng không hoạt động.
- Chưa chạy lại Android IL2CPP, UPM, cấu hình bỏ ZString, SDK thật, thiết bị hoặc migration dữ liệu thực trong lượt này. Cần đo Player và thử ngắt tiến trình ở các mốc ghi dữ liệu trước phát hành.

# Gameplay tùy chọn

- BuffService nhận StatService. Apply số âm để giảm chỉ số, Refresh thay cường độ và thời gian, Stack giới hạn số cộng dồn. Gọi Tick với delta gameplay. Dùng Remove hoặc Dispose để tháo modifier. Không xóa modifier do buff sở hữu từ bên ngoài.
- WaveSpawner nhận ComponentPool, giới hạn số đang sống, seed. StartWave nhận số lượng, khoảng cách thời gian và Bounds. Tick trả số spawn. Khi game trả object rồi thuê lại, Clear chỉ thu hồi đúng lượt do wave tạo.
- WalletService bọc InventoryService. Mỗi giao dịch Credit cần ID ổn định duy nhất. Cùng ID khác payload bị từ chối. GetHistory(0) trả thay đổi gần nhất. Chỉ giữ 100 thay đổi. Biên nhận chống trùng không bị cắt theo lịch sử.
- AchievementService.Claim nhận ID cố định, ConditionSet, ConditionContext, mã tiền và số lượng. Không tiêu điều kiện trước khi cấp. Biên nhận là cờ đã nhận, ghi cùng số dư. Nếu túi đầy, gọi lại với điều kiện còn hợp lệ. Dùng ID mới cho mốc mới.
- Dành tiền tố fw.credit/, fw.achievement/ và fw.iap/ riêng cho receipt. Theo dõi kích thước snapshot nếu có nhiều giao dịch. PlayerPrefs cục bộ không thay thế xác thực và đối soát trên server.
- Mở Features Playground. Dữ liệu demo dùng khóa fw.features.demo.v1.

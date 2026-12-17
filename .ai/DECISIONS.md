# DECISIONS

13/12/2026 — Phạm vi review loại trừ EventBus, Base UI và Tick. UI tính năng vẫn thuộc phạm vi. Chưa đổi kiến trúc.
13/12/2026 — Loại trừ thêm Tutorial theo yêu cầu. Giữ RewardsClaimed cho game giữ bản sao lâu dài. Dùng RewardsReady nếu chỉ đọc ngay. Chỉ cấp lượt Ads khi game gọi ResolveAd đúng id và xác nhận thành công.
ZSTRING do Unity tự xác định trong assembly FrameWork theo package, tránh phụ thuộc define của project đích. FRAMEWORK_DISABLE_ZSTRING ép dùng bộ đệm ký tự khi package vẫn có mặt.

13/12/2026 — Không tự phát lại thưởng sau lỗi. Ví phải lưu cặp SaveKey và Id cùng số dư. JSON task lỗi giữ nguyên và dừng khởi tạo. Pool dùng con trỏ tìm ô rảnh để ưu tiên chỉ số thấp.

13/12/2026 — Dùng cặp SaveKey và ID tăng dần để chống cấp trùng. Gộp số dư và biên nhận vào cùng một JSON. Giữ DataController độc lập. PlacementLayout kiểm tra bản sao board trước khi áp dụng, tối đa 64 bước undo.

13/12/2026 — Giữ mặc định giờ địa phương, cho phép cấu hình múi giờ cố định và mốc ngày. Tách giờ lịch khỏi timeScale. ConditionSet đóng cổng khi thiếu dữ liệu kể cả trong Any hoặc Not để tránh mở khóa sai.

17/12/2026 — Dùng biên nhận mới trên snapshot Inventory v1, giữ trường mặc định cho dữ liệu cũ. Không ghi lại snapshot mới bằng phiên bản cũ. Chỉ nhận offline sau MarkDeparture hợp lệ. Chọn kiểm tra trước build theo đuôi .table.csv và .table.json để tránh ràng buộc định dạng riêng của game.

# BUGS

Wheel Lucky có chế độ Ads mẫu cho quay ngay khi HasAds bật và hết lượt miễn phí. Đã xác nhận qua code, chưa kiểm tra Play Mode. Cần tích hợp xác nhận xem Ads trước khi phát hành.
13/12/2026 — Đã bỏ quay Ads tự động. Play Mode kiểm tra thiếu handler, hủy, callback cũ, thành công và tắt popup. Chưa có SDK thực.
13/12/2026 — ToolWindowSmokeTests gọi menu UI Tools đã đổi thành Replace Font. Đã cập nhật tên trong test. Chạy Edit Mode với đồ họa để tạo được EditorWindow.
13/12/2026 — Đối chiếu code xác nhận cache UserMoney chưa nạp trước Awake, DailyTask ghi đè JSON lỗi và Wheel Lucky không bắt buộc handler cấp thưởng. Xem FRAMEWORK_REVIEW.md. Chưa tái hiện trong Unity hoặc sửa.

13/12/2026 — Đã sửa các lỗi Data, JSON, nhận thưởng, bot bật sớm, parent inactive và import dở trong FRAMEWORK_REVIEW.md. Test Editor qua, gồm Pool tự trả khi OnGet và manager trùng SaveKey. Chưa thử kill tiến trình thật.

13/12/2026 — Test NavMesh phát hiện ResetPath xóa isStopped. Halt đặt lại isStopped sau ResetPath. Test qua cả hai cấu hình. RewardService chặn Recover giữa lượt Wheel, vô hiệu handler đã gỡ và giữ Pending sau ngắt ví.

13/12/2026 — DailyTask từng có thể mất tiến độ khi lùi ngày. Giữ ngày lưu hợp lệ mới hơn khi tải và chỉ làm mới khi ngày tiến lên. Đã qua test hồi quy Play Mode.

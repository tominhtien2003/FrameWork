# BUGS

17/12/2026 — Health.HasId dùng objectReferenceEntityIdValue quá sớm trên Unity 6.3, gây CS1061. Đồng bộ điều kiện UNITY_6000_6_OR_NEWER với ToolEditorUtility. Đã qua 119/119 Edit Mode trên 6000.3.29f1.

Wheel Lucky có chế độ Ads mẫu cho quay ngay khi HasAds bật và hết lượt miễn phí. Đã xác nhận qua code, chưa kiểm tra Play Mode. Cần tích hợp xác nhận xem Ads trước khi phát hành.
13/12/2026 — Đã bỏ quay Ads tự động. Play Mode kiểm tra thiếu handler, hủy, callback cũ, thành công và tắt popup. Chưa có SDK thực.
13/12/2026 — ToolWindowSmokeTests gọi menu UI Tools đã đổi thành Replace Font. Đã cập nhật tên trong test. Chạy Edit Mode với đồ họa để tạo được EditorWindow.
13/12/2026 — Đối chiếu code xác nhận cache UserMoney chưa nạp trước Awake, DailyTask ghi đè JSON lỗi và Wheel Lucky không bắt buộc handler cấp thưởng. Xem FRAMEWORK_REVIEW.md. Chưa tái hiện trong Unity hoặc sửa.

13/12/2026 — Đã sửa các lỗi Data, JSON, nhận thưởng, bot bật sớm, parent inactive và import dở trong FRAMEWORK_REVIEW.md. Test Editor qua, gồm Pool tự trả khi OnGet và manager trùng SaveKey. Chưa thử kill tiến trình thật.

13/12/2026 — Test NavMesh phát hiện ResetPath xóa isStopped. Halt đặt lại isStopped sau ResetPath. Test qua cả hai cấu hình. RewardService chặn Recover giữa lượt Wheel, vô hiệu handler đã gỡ và giữ Pending sau ngắt ví.

13/12/2026 — DailyTask từng có thể mất tiến độ khi lùi ngày. Giữ ngày lưu hợp lệ mới hơn khi tải và chỉ làm mới khi ngày tiến lên. Đã qua test hồi quy Play Mode.

17/12/2026 — Đã sửa mua ngược kỳ sau reload, chế tạo bỏ qua thời gian, recipe thiếu định nghĩa, nhận liên tục khi online, template đọc sai CSV có nháy, sinh scene khi active và API ProfilerRecorder.Running không có trên 6.3. Xem ROADMAP_2_3.md cho phạm vi xác minh.
17/12/2026 — Build Android trên 6.3 cần URP_COMPATIBILITY_MODE cho cấu hình URP hiện tại. Đã thêm define Android. IPostprocessBuildWithReport trả Unknown và tổng 0 khi gọi sớm, nay đọc trực tiếp dung lượng file. Đã kiểm tra 54.007.062 byte.
18/12/2026 — Đã sửa cloud thay dữ liệu trước khi ghi, IAP đã hủy, khóa sequence và bộ đếm Wheel, warmup sau trim, biên hồi chiêu và FollowTarget, so sánh bảng, validator template và trùng Unsafe. Xem FRAMEWORK_REVIEW_2026-12-18.md.
18/12/2026 — Probe import Edit Mode không thấy trang mới khi dùng delayCall trong batch mode. Chuyển sang EditorApplication.update tự hủy đăng ký. Đã qua probe tạo, đổi tên và xóa asset trong project tạm.
20/12/2026 — Prefab Factory thử nghiệm gặp InvalidOperationException khi tạo scene additive với untitled scene. Đã dùng NewPreviewScene, dọn trong finally. Chạy lại tạo prefab cùng test thành công.

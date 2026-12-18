# DECISIONS

13/12/2026 — Phạm vi review loại trừ EventBus, Base UI và Tick. UI tính năng vẫn thuộc phạm vi. Chưa đổi kiến trúc.
13/12/2026 — Loại trừ thêm Tutorial theo yêu cầu. Giữ RewardsClaimed cho game giữ bản sao lâu dài. Dùng RewardsReady nếu chỉ đọc ngay. Chỉ cấp lượt Ads khi game gọi ResolveAd đúng id và xác nhận thành công.
ZSTRING do Unity tự xác định trong assembly FrameWork theo package, tránh phụ thuộc define của project đích. FRAMEWORK_DISABLE_ZSTRING ép dùng bộ đệm ký tự khi package vẫn có mặt.

13/12/2026 — Không tự phát lại thưởng sau lỗi. Ví phải lưu cặp SaveKey và Id cùng số dư. JSON task lỗi giữ nguyên và dừng khởi tạo. Pool dùng con trỏ tìm ô rảnh để ưu tiên chỉ số thấp.

13/12/2026 — Dùng cặp SaveKey và ID tăng dần để chống cấp trùng. Gộp số dư và biên nhận vào cùng một JSON. Giữ DataController độc lập. PlacementLayout kiểm tra bản sao board trước khi áp dụng, tối đa 64 bước undo.

13/12/2026 — Giữ mặc định giờ địa phương, cho phép cấu hình múi giờ cố định và mốc ngày. Tách giờ lịch khỏi timeScale. ConditionSet đóng cổng khi thiếu dữ liệu kể cả trong Any hoặc Not để tránh mở khóa sai.

17/12/2026 — Dùng biên nhận mới trên snapshot Inventory v1, giữ trường mặc định cho dữ liệu cũ. Không ghi lại snapshot mới bằng phiên bản cũ. Chỉ nhận offline sau MarkDeparture hợp lệ. Chọn kiểm tra trước build theo đuôi .table.csv và .table.json để tránh ràng buộc định dạng riêng của game.
18/12/2026 — Giữ một Unity project theo lựa chọn của người dùng. Không triển khai Multi-Game Workspace.
18/12/2026 — Dùng quy tắc tự tra cứu trong AGENTS.md và mẫu AI Agents. Modules.json chỉ liệt kê nhóm, cần đối chiếu source và asset thực tế.
18/12/2026 — Knowledge Base quét nguồn cục bộ để dùng được khi Editor đóng, chỉ ghi trang thay đổi và bảo vệ ghi chú bằng hash. Tách gợi ý nghiệp vụ do agent bảo trì khỏi chỉ mục sinh tự động. Không dùng regex làm bằng chứng hành vi runtime.
18/12/2026 — Giữ 15 vai trò và model hiện tại. Lead chọn Quick, Standard, Production theo rủi ro. Quick không quét catalog rộng. Tận dụng TASKS.md để bàn giao, không sinh hồ sơ riêng. Kết quả gate không cấp quyền phát hành.
18/12/2026 — Dùng hộp thư nội bộ không thêm package, tắt polling khi Bridge tắt. Chỉ cho sửa scene hiện hành với handle đã đọc, không tự lưu hoặc sửa prefab instance. Play/Stop chỉ báo đã yêu cầu, cần kiểm tra lại.
18/12/2026 — Dùng Hub 2.4.0 và Knowledge Base cho công việc viết code. Quyết định này thay cho việc duy trì Unity Editor Bridge 2.5. Ưu tiên tra cứu hẹp, kiểm thử theo rủi ro và bộ nhớ ngắn.
18/12/2026 — 2.4.1 cài AI mặc định qua Install.cmd. Ưu tiên agent, config và memory có trước. Chỉ nối vùng thiếu trong AGENTS.md và hash mới trong registry. Không sao chép ký ức của repo nguồn. Giữ importer gốc cho cài tùy chọn.

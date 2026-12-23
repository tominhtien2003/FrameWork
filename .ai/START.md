# FrameWork · Điểm vào

Unity project ở `My project`, Unity 6000.3.29f1, URP 17.3.0. Source ở `Assets/FrameWork`. Kiểm tra git status và thay đổi đang làm trước khi sửa. Giữ nguyên chỉnh sửa ngoài phạm vi. Không dùng bản Unity khác mở project gốc.

- Việc đang làm xem dòng liên quan của `.ai/TASKS.md`. Trước khi nối module đọc phần tương ứng trong `.ai/ARCHITECTURE.md`.
- Từ gốc Unity chạy `pwsh -NoProfile -File Assets/FrameWork/Tools/Installer/Assist.ps1 "hành vi"`. Dùng Knowledge.ps1 nếu thiếu Assist. Không chạy cả hai lặp lại. Xác minh source, prefab, define, nơi gọi, cleanup và test trước khi sửa.
- Tổng quan module, scene thử và giới hạn đã biết ở `FRAMEWORK_OVERVIEW.md`. Tra theo tiêu đề. Lịch sử cũ ở `FRAMEWORK_HISTORY.md`. Cập nhật nhật ký hiện hành trong tổng quan.
- Installer phát hành 2.10.1 giữ runtime 2.8.0. Source đang phát triển có thay đổi riêng. Xem `FRAMEWORK_HUB.md` khi cài hoặc nâng cấp. Giữ bản phát hành và thử thay đổi trên bản sao.
- Save, migration, thanh toán, thưởng và callback phức tạp dùng Production, đủ Reviewer và QA. WAIT khi thiếu bằng chứng, không suy PASS từ biên dịch. Giữ log gốc. Với build thử dùng thư mục tạm riêng, xem mục Dọn bản build test trong tổng quan.

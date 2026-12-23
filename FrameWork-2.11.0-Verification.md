# FrameWork 2.11.0 — Kiểm tra bộ cài nội bộ, 23/12/2026

- Assist: 120/120 ca gốc + 100/100 ca hồi quy + 10/10 ca bổ sung. Xác minh trên ZIP giải nén và lại trên từng đích: cài mới và nâng cấp từ 2.10.1. Hai chỉ mục cài đặt khớp hash ở 940 tệp. Khi nâng cấp, tệp tùy chỉnh kiểm tra trong Assets và ghi chú .ai/PROJECT.md được giữ lại.
- Token đầu ra Assist trên cùng 220 câu, tiktoken o200k_base: Compact 10.629 → 10.522 (~1,0%); Summary 6.125 → 6.044 (~1,3%). Đây không phải token của cả phiên AI. Mẫu khởi động và trích 8 API không đổi.
- Bộ cài giữ các tệp ngoài Tools/Installer đã có trong 2.10.1 theo hash; thêm các thư mục Contracts, GameFlow, Input và UI/Widgets đã có sẵn trong mã nguồn nhưng thiếu ở ZIP trước. Không cập nhật game 100 Mile.
- Unity PC 6000.6.9f1 batchmode: nhập và biên dịch bản cài mới, exit 0. Dự án đã lược bỏ built-in AI cần bật com.unity.modules.ai để dùng lớp NavMeshMovement. Chưa chạy lại Unity 6000.3.29f1, Play Mode hay Android; chưa đổi sang bản Unity khác trong repo gốc.
- Chỉ dùng nội bộ theo README vì bộ cài giữ gói PrimeTween có sẵn. Không phát tán công khai.

SHA-256: F0C978076D0E61966ED847C2EC40969BB17906C039B3743F6BCFCD8FBE7A9FCF
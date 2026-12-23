# FrameWork 2.11.1 — Bản vá GameFlow nội bộ, 23/12/2026

- Khi gỡ listener lúc đang phát sự kiện, hoãn dồn danh sách đến cuối lượt ngoài cùng để không dịch chỉ số và gọi lặp. Listener được thêm lại chờ lượt chuyển trạng thái khác. Vẫn giữ chuyển lồng nhau và trạng thái IsNotifying được khôi phục khi thoát.
- StartLevel kiểm tra khả năng chuyển trước khi đổi level/lượt hồi sinh. Khi chuyển hợp lệ thì callback vẫn nhận level mới.
- 5 ca C# trong runner kiểm tra thuần .NET: 2.11.0 cũ qua 1/5, sau vá qua 5/5. Sau warm-up, 20.000 lượt chuyển có gỡ và thêm lại listener: 0 byte managed trên thread hiện tại, đối chứng cấp phát 1.048 byte. Đây không phải Profiler trên Android hoặc toàn game.
- Unity PC 6000.6.9f1: Edit Mode 5/5 trên sandbox cài ZIP. Setup cài mới và nâng cấp 2.11.0 → 2.11.1 đều qua và giữ ghi chú tùy chỉnh. Assist trên sandbox nâng cấp vẫn khớp 230/230.
- Không đổi Input System, SaveContributor hay project 100 Mile. Chưa chạy toàn bộ Play Mode, Unity 6000.3.29f1 hoặc Android. Chỉ dùng nội bộ vì bộ cài giữ package kèm theo từ 2.11.0.

SHA-256: 355570BD815312115B7741B4EA1C75D0D9816D5E3B91495EC9712FDCCACBAF36
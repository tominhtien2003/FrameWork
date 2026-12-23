# TASKS

## Roadmap yêu cầu ngày 17/12/2026

Đã triển khai và chạy test lần lượt từ 1 đến 9. Mốc 10 đã qua Edit và Play Mode. Cần thiết bị Android để đo, provider sandbox để xác minh Ads/IAP và bản sao dữ liệu thực cho migration. Xem ROADMAP_2_3.md.

1. v1.4 Health Check và bảo toàn dữ liệu.
2. v1.5 Game Data Editor và Config Validator.
3. v1.6 Combat, Ability và Interaction.
4. v1.7 Progression, Upgrade, Shop và Loot Table.
5. v1.8 Quest, Offline Reward, Crafting và Production.
6. v1.9 Game Balance Simulator.
7. v2.0 Framework Hub và Game Generator.
8. v2.1 AI Development.
9. v2.2 Game Template.
10. v2.3 Kiểm tra phát hành và tối ưu trên thiết bị.

Đã kiểm tra Play Mode cho các luồng chính trong Tests/Runtime/RuntimeAllocationTests.cs. Tiếp theo nên đo IL2CPP trên máy đích, gồm JSON, TMP, VFX, pool đầy và SDK quảng cáo. Xem phạm vi tại FRAMEWORK_OVERVIEW.md.
Đã kiểm tra Badge và Indicator trong hai chế độ ZString. Nên xem lại text tiếng Việt dài, glyph và cảm giác nhấn trên thiết bị.
13/12/2026 — Đã kiểm tra cả bốn vai trò, sửa các nhóm trong FRAMEWORK_REVIEW.md và chạy test. Còn thử kill giữa lượt, đo Player IL2CPP và chi phí ghi PlayerPrefs.

13/12/2026 — Hoàn tất tích hợp ví Inventory, RewardService và nâng cấp theo yêu cầu. Tiếp theo đo Player, kiểm tra SDK và thử gián đoạn thật giữa ghi ví và xác nhận.

13/12/2026 — Đã hoàn tất scene tích hợp và test RewardPlaygroundTests. Mở ở Game View ngang. Tiếp tục thử trên thiết bị đích.

13/12/2026 — Đã thêm 16 ca GameSystemsTests và scene tích hợp. Chờ thử giao diện trên thiết bị và tích hợp nguồn UTC thật nếu game cần.
18/12/2026 — Đã rà soát và chạy hồi quy sau roadmap. Còn xác minh Player trên thiết bị, UPM, cấu hình không ZString, dữ liệu và SDK thật cho bản sửa mới.
18/12/2026 — Đã triển khai Knowledge Base và lọc context. Khi thêm module, bổ sung từ khóa và ràng buộc trong KnowledgeHints.txt. Chờ kiểm tra Unity UPM và lượng token thực tế.
18/12/2026 — Hub 2.4.0 hoàn thành Quick, Standard, Production và Quality Gate. Bằng chứng trong PROGRESS.md. Theo dõi độ phù hợp phân loại trên nhiệm vụ thật.
18/12/2026 — Đã triển khai Bridge 2.5 cho scene hiện hành. Chưa triển khai dựng prefab, config và nối reference tự động của 2.6.
18/12/2026 — Đã gỡ Unity Editor Bridge và ZIP 2.5. Đóng hướng Bridge, giữ Workflow 2.4 cùng Knowledge Base.
18/12/2026 — Hoàn tất AI Auto Setup 2.4.1 và ZIP. Có thể kiểm tra tiếp việc gọi 15 vai trò trên host Codex trong phiên mới ở game đích.
20/12/2026 — Hoàn thành graph tĩnh và kiểm tra gọi 15 vai trò trên host hiện tại. Chưa thử giao diện thủ công hoặc phiên Codex mới ở game đích. ZIP 2.4.1 giữ nguyên.
20/12/2026 — Hoàn tất đóng gói và cài thử ZIP 2.5.0 trên project mới. Chưa thử Play Mode hay phiên Codex riêng ở game đích.
20/12/2026 — Đã làm Prefab Factory 3D cho Player thụ động, Melee và Turret. Chưa có trong ZIP 2.5.0.
20/12/2026 — Hoàn tất ZIP 2.6.0, cài mới, cài lặp và kiểm tra Prefab Factory trong Editor qua batchmode. Chưa kiểm tra giao diện bằng tay hoặc Player trên thiết bị.
20/12/2026 — Đã chốt và kiểm thử ZIP FrameWork 2.7.0 AI-Native. Còn kiểm chứng luồng agent tự chạy trên project mới từ yêu cầu tới thay đổi và test; ưu tiên giảm gợi ý API dư trên bộ câu mới. Chưa cài 2.7.0 vào 100 Mile Down.
- 21/12/2026 — Indicator và ArrowIndicator 2.8.0. Đạt 24/24 Play Mode trên bản sao module Unity 6000.6.9f1, đo CPU/GC sau warm-up, thử panel ngang/dọc và xác minh ZIP. Còn kiểm tra toàn project Unity 6000.3.29f1, safe area có tai thỏ, thao tác và Profiler trên Android thật.
- 23/12/2026 — AI Skills. Đã thử lưu cấu hình và Verify Edit Mode trên bản sao Unity 6000.6.9f1. Chờ kiểm tra trực quan tab AI Skills và nhập, xuất hồ sơ trên Unity 6000.3.29f1.
- 23/12/2026 — Định tuyến đạt 120/120 và 100/100. Xem CONTEXT_VERIFICATION.md. Ba trong 10 câu thăm dò khác còn gợi ý dư. Trước phát hành kiểm tra Unity 6000.3.29f1.

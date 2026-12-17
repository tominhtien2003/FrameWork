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

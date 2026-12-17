# PROGRESS

17/12/2026 — Roadmap 1/10 v1.4. Health Check kiểm tra SaveKey và cấu hình thưởng. ImportLegacy kiểm tra khóa sai kiểu trước khi ghi. Unity 6000.3.29f1 đạt 119/119 Edit Mode và 163/163 Play Mode. Xem ROADMAP_2_3.md cho các mốc mới hơn.

13/12/2026 — Rà soát các nhóm module tại FRAMEWORK_OVERVIEW.md. Đã tích hợp ZString, tối ưu DailyTask, Feedback, Badge, Tween, CommandQueue và vòng quay. Unity 6000.3.29f1 Play Mode qua 7/7 trong My project/Logs/RuntimePassedCheck.xml. Chưa đo Player, SDK quảng cáo và thiết bị thật.
Edit Mode 63/63 (My project/Logs/EditorPassedCheck.xml), gồm test Replace Font và hai test PlacementBoard. Đã thử script import với DLL Unsafe có sẵn.
13/12/2026 — Đã đồng bộ IndicatorButton và làm ZString tùy chọn. Hai bản import Unity 6000.3.29f1 đều qua 9/9 Play Mode. Đã xác minh compiler chỉ có ZSTRING trên bản cài package. Chưa so ảnh hoặc đo GC riêng cho TMP.
13/12/2026 — Tạo .codex/agents/framework-reviewer.toml ở phạm vi repo, kiểm tra TOML và các trường bắt buộc. Đã chạy một lượt review độc lập bằng agent trong phiên, chưa kiểm tra nạp cấu hình ở phiên mới. Chưa sửa runtime.
13/12/2026 — Đủ bốn agent trong .codex/agents. Đã kiểm tra TOML, tên, trường bắt buộc và tham chiếu trong AGENTS.md. Chưa thử điều phối ở phiên mới.
13/12/2026 — Rà soát tĩnh theo module trong FRAMEWORK_REVIEW.md. Ưu tiên dữ liệu, thưởng, sau đó đo Pool và lưu DailyTask. Chưa sửa runtime hay chạy Unity.

13/12/2026 — Đã sửa P1, P2, tối ưu runtime và import theo FRAMEWORK_REVIEW.md. Editor 6000.3.29f1 qua 63 Edit Mode, 30 Play Mode trên mỗi cấu hình ZString. Đã dọn project thử. Chưa đo IL2CPP.

13/12/2026 — Thêm Inventory, Rewards, nâng Movement, HFSM, Targeting, ObjectPlacement, Feedback, Localization và Pool. Đã xóa GameDebugger. 64/64 Edit Mode, 48/48 Play Mode mỗi cấu hình ZString, 216 file khớp. Xem FRAMEWORK_REVIEW.md.

13/12/2026 — SceneExample/Reward Playground.unity tích hợp sáu module. Play Mode Unity 6000.3.29f1 qua 49/49 trên bản import có ZString. Đã kiểm tra ảnh và so khớp mã, scene, asmdef. Chưa thử Ads thật.

13/12/2026 — Hoàn tất ba module và Game Systems Playground. Unity 6000.3.29f1 qua 64/64 Edit Mode và 65/65 Play Mode mỗi cấu hình ZString. So khớp 231 file mỗi bản import.

17/12/2026 — Roadmap 2/10 v1.5. Thêm GameTable, GameDataWindow, GameConfigValidator, GameTableTests kèm meta, sửa HubWindow, Modules.json, FRAMEWORK_HUB.md và bộ nhớ. Edit Mode 131/131 trên 6000.3.29f1. Chưa thao tác cửa sổ thủ công.

17/12/2026 — Roadmap 3/10 v1.6. Thêm Features/Combat, InteractionService, Tests/Runtime/CombatInteractionTests và meta. Cập nhật README Features, Modules.json. Play Mode 169/169.

17/12/2026 — Roadmap 4/10 v1.7. Thêm ShopService, Progression, ShopProgressionTests và meta, cập nhật InventoryService, README Inventory và Features, Modules.json. Sửa lỗi nhận đơn kỳ cũ bằng lưu period cùng giao dịch. Play Mode 174/174 sau sửa.

17/12/2026 — Roadmap 5/10 v1.8. Thêm QuestService, ProductionQueue, QuestProductionTests và meta, sửa InventoryService, README Features, Modules.json. Chặn bỏ qua thời gian, item không tồn tại và ghi mốc sau lỗi. Play Mode 180/180.

17/12/2026 — Roadmap 6/10 v1.9. Thêm Features/BalanceSimulator, Editor/BalanceWindow, WheelSimulation, asmdef Editor, BalanceTests, WheelSimulationTests và meta. Sửa asmdef test Editor, README Features và Modules.json. Installer đạt, 132/132 Edit, 188/188 Play.

17/12/2026 — Roadmap 7/10 v2.0. Thêm GameGenerator, ModuleDashboard, GeneratorTests và meta. Sửa HubWindow, InstallerWindow, Modules.json, hai script PowerShell cài và test, FRAMEWORK_HUB.md. Sửa tạo scene additive khi chưa lưu và khi đã active. Installer đạt, sinh DemoRunner bằng probe tạm, Edit 140/140 gồm một test game sinh ra.

17/12/2026 — Roadmap 8/10 v2.1. Thêm ContextBuilder, DevelopmentPanel, DevelopmentTests và meta. Sửa HubWindow, CodingAnalyzer, Modules.json, FRAMEWORK_HUB.md. Edit Mode 148/148. Chưa chạy lệnh CI riêng.

17/12/2026 — Roadmap 9/10 v2.2. Thêm Features/TemplatePlayground, ActionTemplates, EconomyTemplates, TemplateTests và meta. Sửa GameGenerator, Modules.json, README Features và FRAMEWORK_HUB.md. Sinh 7 game và probe tạm trong bản sao, Edit 155/155, Play 199/199 gồm khởi tạo prefab và kiểm tra config.

17/12/2026 — Roadmap 10/10 v2.3. Thêm ReleaseCheck, ReleaseTests, DeviceBenchmark, DeviceBenchmarkTests và meta, ROADMAP_2_3.md. Sửa TemplatePlayground, TemplateTests, InventoryService, QuestService, QuestProductionTests, README Features, Modules.json, ProjectSettings.asset (define Android), FRAMEWORK_HUB.md, tổng quan và .ai/{ARCHITECTURE,DECISIONS,BUGS,LESSONS,PROGRESS,TASKS}. Đã sửa đọc CSV, chặn nhận online, cache GUIStyle, sửa bộ đếm Unity 6.3 và báo cáo dung lượng APK. Android Edit 157/157, Play 202/202 trong Editor, 339 file khớp SHA-256, build ARM64 IL2CPP thử thành công. Đã dọn Roadmap1217Ten gồm probe, game mẫu sinh tạm, bản sao cấu hình, cache, log, XML, APK và đầu ra tạm của importer. Chưa thử thiết bị, SDK thật hoặc migration dữ liệu người chơi.
18/12/2026 — Rà soát sau roadmap, xem FRAMEWORK_REVIEW_2026-12-18.md. Đã sửa runtime, Hub và importer. Unity 6000.3.29f1 bản Assets qua 150 Edit và 216 Play, test PowerShell đạt, 340 file khớp. Chưa chạy lại Player hoặc SDK thật.
18/12/2026 — Tạo FrameWork-2.3.0-Installer.zip nội bộ, gồm Install.cmd, Setup.ps1, README.txt, Import-FrameWork.ps1, FRAMEWORK_HUB.md, nguồn FrameWork kèm meta và PrimeTween. Đã giải nén, chạy Setup.ps1 với đường dẫn có khoảng trắng, xác nhận 6 nhóm Assets không kèm test và tarball. Đã dọn KitCheck1218. Chưa mở Unity trên bản cài này.
18/12/2026 — Chuẩn bị commit Framework 2.3.0, các bản sửa sau review, test, tài liệu và ZIP. Giữ cấu hình camera URP của Game Systems Playground có trong ZIP. Không đưa UniversalRenderPipelineGlobalSettings.asset và SceneTemplateSettings.json vào commit.

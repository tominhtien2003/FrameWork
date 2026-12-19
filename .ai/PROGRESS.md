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
18/12/2026 — Đối chiếu Game Generator với nhu cầu nhiều game. Đề xuất thử hai game trong Assets/0_Game, kiểm tra tách save và build. Chưa triển khai.
18/12/2026 — Người dùng giữ một Unity project, bỏ hướng nhiều game ở trên. Đang cân nhắc chọn submodule theo agent. Hub hiện chọn vai trò cài đặt.
18/12/2026 — AGENTS.md và mẫu Delegation.txt yêu cầu tự tra cứu theo hành vi ngay cả khi thiếu catalog. Đã đối chiếu mẫu và đường dẫn source. Chưa thử phiên mới.
18/12/2026 — Bổ sung quy tắc lần theo luồng thực thi và năm ví dụ trong ARCHITECTURE.md. Đối chiếu tĩnh source, test và mẫu agent, chưa chạy Unity hay phiên mới.
18/12/2026 — Framework Knowledge Base lập chỉ mục 445 file ngoài .meta, 54 nhóm có hướng dẫn và _Root. Unity 6000.3.29f1 project tạm đạt 30/30 Edit Mode chọn lọc, gồm probe import, đổi tên và xóa. Đã dọn Temp/Knowledge1218. Kiểm tra PowerShell với Assets và cấu trúc UPM nhúng cài một phần. Chưa đo token thật, chạy Unity UPM hoặc phiên agent mới.
18/12/2026 — Đề xuất kiểm chứng quy trình AI bằng một vòng chơi hoàn chỉnh trên thiết bị, đối chiếu ReleaseCheck.cs và báo cáo review. Chưa chọn game hoặc nền tảng, chưa triển khai.
18/12/2026 — Hoàn thành Hub 2.4.0. Unity 6000.3.29f1 trên bản sao đủ Assets đạt 166/166 Edit Mode, Workflow.ps1 đọc đúng XML. Importer qua hồi quy. ZIP 2.4.0 khớp 1.005 file, Setup cài sáu nhóm. Chưa đo token thực tế hoặc thử phiên Codex mới. Không đổi runtime, chưa chạy lại Play Mode.
18/12/2026 — Hoàn thành Hub 2.5.0. Unity 6000.3.29f1 project tạm đạt 48/48 Edit Mode chọn lọc, thử cả chín lệnh qua PowerShell gồm Play/Stop, chặn ghi chỉ đọc và ID trùng. Test importer đạt. ZIP cài sáu nhóm, 1.013 file khớp. Chưa thử UI bằng tay hoặc chạy toàn bộ Edit/Play Mode 2.5.
18/12/2026 — Đã gỡ Editor Bridge 2.5 theo yêu cầu. 1.005 file FrameWork khớp ZIP 2.4.0, không thiếu file. Đã tạo lại 56 trang Knowledge, thử truy vấn và ba mức Workflow. Không chạy lại Unity trong lượt này.
18/12/2026 — Đối chiếu ZIP 2.4.0. Knowledge tự sinh sau import. Game đích cần cài AI Agents kèm bảng phân công và xuất Coding Rules riêng. ZIP chưa có mục Viết code tiết kiệm ngữ cảnh bổ sung riêng tại repo.
18/12/2026 — Hoàn thành 2.4.1. Install.cmd khởi tạo AI tại gốc game. Test-AISetup.ps1 đạt, Unity 6000.3.29f1 qua 45/45 Edit Mode chọn lọc gồm kiểm tra Hub không cần ghi thêm sau cài. Thử CMD nhập đường dẫn, chạy lặp và nâng cấp 2.4.0 Assets/UPM giữ nhóm, manifest và bộ nhớ. ZIP khớp 1.005 file. Chưa thử gọi agent trong phiên Codex mới hoặc chạy Play Mode.
20/12/2026 — Dependency Graph và Impact Analysis trong Dashboard và Workflow. CLI Assets và fixture UPM thấy 30 assembly, Pool thuộc Core với 12 consumer. Unity 6000.3.29f1 Installer Edit Mode đạt 97/97 sau khi ưu tiên SDK 8.0.318 của Unity 6000.6.9f1 trong PATH riêng của tiến trình. Đã gọi và nhận phản hồi từ 15/15 vai trò trong repo này.
20/12/2026 — ZIP 2.5.0 SHA-256 7D50654E0B4ED01A19CA024C1D009BF6FB042B29915CB6EE1A0502E2A61068EE. Cài mặc định từ ZIP trên project mới Unity 6000.3.29f1, exit 0, đủ sáu DLL runtime và 15 TOML. Impact thấy Foundation có Addressables và Integrations phụ thuộc. Cài lại thêm 0 file AI, manifest giữ nguyên.
20/12/2026 — Prefab Factory trong mã nguồn Features. Unity 6000.3.29f1 Edit 5/5 gồm test sinh theo GUID, Play 5/5 gồm hai ca đánh và tái sử dụng pool cùng ba ca AuthoredPool. Chưa thử UI thủ công hoặc đóng ZIP mới.
20/12/2026 — ZIP 2.6.0 SHA-256 0116D13890698AD7BC713DEA701E6BE983BA544524DF58146DCF56E69BEAC0B5. Cài từ ZIP vào project Unity mới, kiểm tra lại 869 hash. Prefab Factory tạo đủ ba mẫu. Edit 3/3 và Play 2/2 với prefab thật, kiểm tra ngoài tầm, đuổi, đứng yên, chết và lấy lại từ pool. Project mặc định cần thêm Unity Test Framework nếu muốn sinh test.
20/12/2026 — Chốt FrameWork 2.7.0 AI-Native. SHA-256 ZIP: 615989ED482B5AF2B7EE0B2371A5611064BEEB7B0D8AC1018B6A48725ACE19DF. So khớp 1.043 tệp ZIP/879 hash cài đặt; 15 vai trò, cài lặp không thêm file AI. Unity 6000.3.29f1: 211/211 Edit Mode có chọn lọc và 229/229 Play Mode; Verify test riêng 1/1, XML thiếu scope giữ WAIT. Bộ 50 câu chưa dùng để chỉnh từ khóa: từ khóa đủ 32/50 (đúng trọn tập 14/50); lựa chọn agent đã ghi đủ 50/50 (đúng trọn tập 30/50). Chưa kiểm chứng cả luồng agent tự chạy trên bản cài mới trong phiên Codex mới.

# ARCHITECTURE

Runtime ở My project/Assets/FrameWork. DailyTaskManager quản lý DailyTaskService và lưu PlayerPrefs. PopupWheelLuckySimple đọc LuckyWheelConfig và phát RewardsClaimed.
13/12/2026 — LuckyWheelService xử lý trọng số và PlayerPrefs. Popup quản lý Ads, animation và callback. RewardsReady chỉ cho đọc trong callback. DailyTaskManager tái dùng DailyTaskState nội bộ khi ghi JSON.
BadgeView dùng versionDefines trong FrameWork.asmdef để chọn ZString hoặc Int32.TryFormat và TMP.SetCharArray. IndicatorButtonView và prefab đồng bộ từ 100Mile, dùng PrimeTween, bốn sprite và Otomanopee One.

13/12/2026 — RewardJournal dùng .pending và .sequence theo SaveKey. Manager Login, Task và popup Wheel lưu trước callback, cho phép đối soát Pending và Acknowledge. DailyTask ghi tiến độ ở LateUpdate hoặc khi disable.

13/12/2026 — InventoryService lưu snapshot version 1 theo profile, gồm item và biên nhận gần nhất theo khóa nguồn. RewardService nối IRewardSource trên DailyLogin, DailyTask và Wheel. PlacementLayout quản lý instance và history riêng. HfsmMonitor chỉ ở Editor. Không còn assembly GameDebugger.

13/12/2026 — GameTime.Clock cung cấp ngày game cho DailyLogin, DailyTask và Wheel Lucky. ConditionGate đọc ConditionContext từ StatBlock, Inventory, Tasks, lịch và giá trị tùy chỉnh. StatBlock nối Movement và ScanTarget.

17/12/2026 — Features chứa các service gameplay, mô phỏng và vòng chơi demo. FrameWork.Features.Editor phụ thuộc Features và FrameWork. Installer Editor nạp TemplatePlayground bằng tên type để hỗ trợ cài thiếu Features. InventoryService lưu biên nhận kỳ và mốc offline cùng số dư. Xem ROADMAP_2_3.md.

## Luồng cần kiểm tra khi tích hợp FrameWork

Đường dẫn tính từ My project/Assets/FrameWork. Đọc mục liên quan rồi đối chiếu phiên bản source đang dùng.

- **Khởi động và đổi scene.** Bootstrap/GameBootstrap.cs gọi Initialize rồi StartServices. ReleaseServices giải phóng theo thứ tự ngược và hủy Context cũ. Lấy lại Context sau khi khởi động lại. Scope không hủy hộ service mượn. Xem Tests/Runtime/HubScopeTests.cs.
- **Tìm mục tiêu.** Targeting/TargetScanner.cs dùng TryFindNearest cho khoảng cách. TryFindBest lọc tầm nhìn và điều kiện, bỏ điểm NaN hoặc vô cực, ưu tiên điểm cao rồi khoảng cách gần. Xử lý false trước khi ra lệnh di chuyển. Kiểm tra mất mục tiêu và hai mục tiêu bằng điểm.
- **Đặt vật và dùng pool.** ObjectPlacement/PlacementController.cs dùng TryPlace để tạo prefab với parent đang hoạt động nếu có. Với pool, dùng TryReserveCurrent. Bên gọi giữ reservation và Release khi lấy vật thất bại hoặc trả vật. Kiểm tra đặt lại được cùng ô sau lỗi. ObjectPlacement/Tests/Editor/PlacementBoardTests.cs kiểm tra tầng lưới.
- **Pool đặt sẵn.** Đọc Pool/PoolManager.cs và Tests/Runtime/AuthoredPoolTests.cs trước khi chọn pool. Không dựa vào tự tăng số lượng khi hết slot đặt sẵn. Kiểm tra slot trùng, vật đang active và lỗi OnInit.
- **Thưởng và phục hồi.** Rewards/README.md và Rewards/RewardService.cs quy định một nơi cấp thưởng. Bind theo profile, Recover sau khởi tạo nguồn. Recover trả false khi nguồn chưa sẵn sàng, cấp bị từ chối hoặc xác nhận thất bại. Không tự cộng lại hoặc xóa pending. Giữ SaveKey riêng và đối chiếu ID khi thử lại. Unbind hoặc Dispose khi kết thúc. Xem InterruptedDeliverySurvivesReloadAndAcknowledgesOnce trong Tests/Runtime/RewardSafetyTests.cs.

## Framework Knowledge Base

Tools/Installer/Editor/FrameworkKnowledge.cs quét thư mục nguồn thật. KnowledgeUpdater.cs gọi sau reload và import từ Hub.Root. Tools/Installer/Knowledge.ps1 dùng chung bộ sinh ngoài Unity. Đầu ra ở My project/.ai/Framework/Knowledge/. INDEX.md định tuyến theo tên kiểu và cụm từ trong KnowledgeHints.txt. ContextBuilder chỉ dẫn tới tối đa bốn trang. Đọc đoạn source và test liên quan để xác minh hành vi. Chi tiết trong FRAMEWORK_HUB.md.
18/12/2026 — Hub 2.4.0. ProductionWorkflow.cs dùng chung cho ContextBuilder và Workflow.ps1. Hub xem trước kế hoạch WAIT, PowerShell tổng hợp bằng chứng và XML NUnit. Quy tắc chat nằm trong AGENTS.md và mẫu Delegation.txt. Không thêm module runtime.
18/12/2026 — Đã gỡ Unity Editor Bridge. Hub dùng Workflow 2.4.0 và Knowledge Base.
18/12/2026 — Install.cmd gọi Setup.ps1 để nhận diện bản cài, dùng Import-FrameWork.ps1 và Initialize-FrameWorkAI.ps1. PowerShell biên dịch lại các lớp Hub dùng chung bằng Add-Type để sinh Coding Rules và Knowledge ngay cả khi Unity đóng. AI ghi sau bước nhập framework. Mã Unity riêng có điều kiện UNITY_EDITOR.
20/12/2026 — ModuleDashboard và Impact.ps1 dùng chung Editor/DependencyGraph.cs. Quét asmdef, asmref và GUID trong Hub.Root. BFS ngược đa nguồn trả đường ảnh hưởng ngắn nhất và test. Workflow.ps1 gọi khi có Paths. Hub.Resolve vẫn quản lý phụ thuộc cài đặt.
20/12/2026 — PrefabFactory trong Features/Editor tạo ActorConfig và prefab 3D trong Assets/0_Game/Prefabs. Hub chỉ hiện nút khi có Features.Editor. FactoryActor nối ScanTarget, TargetScanner, Combatant, Ability và PoolItem. Player là mục tiêu team 0. Melee dùng MoveTowards để đuổi thẳng, không yêu cầu NavMesh hoặc khởi động lại tween mỗi khung hình. Turret đứng yên. OnGet khôi phục HP và cooldown, chết trả pool hoặc tắt object.

# ARCHITECTURE

Runtime ở My project/Assets/FrameWork. DailyTaskManager quản lý DailyTaskService và lưu PlayerPrefs. PopupWheelLuckySimple đọc LuckyWheelConfig và phát RewardsClaimed.
13/12/2026 — LuckyWheelService xử lý trọng số và PlayerPrefs. Popup quản lý Ads, animation và callback. RewardsReady chỉ cho đọc trong callback. DailyTaskManager tái dùng DailyTaskState nội bộ khi ghi JSON.
BadgeView dùng versionDefines trong FrameWork.asmdef để chọn ZString hoặc Int32.TryFormat và TMP.SetCharArray. IndicatorButtonView và prefab đồng bộ từ 100Mile, dùng PrimeTween, bốn sprite và Otomanopee One.

13/12/2026 — RewardJournal dùng .pending và .sequence theo SaveKey. Manager Login, Task và popup Wheel lưu trước callback, cho phép đối soát Pending và Acknowledge. DailyTask ghi tiến độ ở LateUpdate hoặc khi disable.

13/12/2026 — InventoryService lưu snapshot version 1 theo profile, gồm item và biên nhận gần nhất theo khóa nguồn. RewardService nối IRewardSource trên DailyLogin, DailyTask và Wheel. PlacementLayout quản lý instance và history riêng. HfsmMonitor chỉ ở Editor. Không còn assembly GameDebugger.

13/12/2026 — GameTime.Clock cung cấp ngày game cho DailyLogin, DailyTask và Wheel Lucky. ConditionGate đọc ConditionContext từ StatBlock, Inventory, Tasks, lịch và giá trị tùy chỉnh. StatBlock nối Movement và ScanTarget.

17/12/2026 — Features chứa các service gameplay, mô phỏng và vòng chơi demo. FrameWork.Features.Editor phụ thuộc Features và FrameWork. Installer Editor nạp TemplatePlayground bằng tên type để hỗ trợ cài thiếu Features. InventoryService lưu biên nhận kỳ và mốc offline cùng số dư. Xem ROADMAP_2_3.md.

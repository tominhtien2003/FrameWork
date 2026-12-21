# Unity FrameWork

Cập nhật ngày 20/12/2026. Đọc file này khi bắt đầu phiên mới để biết framework có gì, tìm code ở đâu, mở scene nào và tiếp tục phần nào. Các đường dẫn trong bảng module tính từ `My project/Assets/FrameWork`.

## Project và điểm vào

- Unity project nằm ở `My project`, dùng Unity **6000.3.29f1** và URP **17.3.0**. Xem `ProjectSettings/ProjectVersion.txt` và `Packages/manifest.json` trong Unity project.
- PrimeTween 1.4.10 được cài từ tarball trong `My project/LocalPackages`. Manifest dùng đường dẫn tương đối để Unity 6.3 đọc được trên máy khác.
- Runtime gồm FrameWork.Core, FrameWork.Gameplay, FrameWork.Foundation, FrameWork, FrameWork.Features và FrameWork.Integrations. Xem [phụ thuộc, cách chuyển asmdef và kết quả sáu giai đoạn](ROADMAP_VERIFICATION.md).
- Foundation Playground thử lưu profile, Gameplay Playground thử SpatialGrid và stat phụ thuộc, Features Playground thử buff, spawn và ví, Integration Playground dùng provider giả. Scene nằm lần lượt trong Foundation, SceneExample, Features và Integrations.
- [FrameWork Scene](My%20project/Assets/FrameWork/SceneExample/FrameWork%20Scene.unity) là scene mẫu tổng quát. [SampleScene](My%20project/Assets/Scenes/SampleScene.unity) nằm trong thư mục Scenes của project.
- [Game Systems Playground](My%20project/Assets/FrameWork/SceneExample/Game%20Systems%20Playground.unity) dùng GameTime, Stats và Conditions. Mở Play, chọn Sang ngày, Tăng 1 cấp, Đeo giày +5 và Buff +20%. Xem README.md trong từng thư mục.
- [Reward Playground](My%20project/Assets/FrameWork/SceneExample/Reward%20Playground.unity) dùng Inventory, Reward System, DailyLogin, DailyTask, Wheel Lucky và Indicator. Mở scene rồi bấm Play ở Game View ngang. Dùng TMP Essential Resources và Input Manager hoặc Both.
- [ArrowIndicator Playground](My%20project/Assets/FrameWork/ArrowIndicator/Examples/ArrowIndicator%20Playground.unity) mở 4 tình huống về hướng, phía sau camera, gom nhóm và đổi icon/màu. Dùng prefab ArrowIndicatorHUD và ArrowMarker.
- [Indicator Playground](My%20project/Assets/FrameWork/Indicator/Examples/Indicator%20Playground.unity) là scene thử riêng của Indicator. Mở scene, bấm **Play**, chọn mục trong tab **Game**. Mỗi mục có hướng dẫn, trạng thái chọn target, số lần kích hoạt và **Reset case**.
- [Object Placement Playground](My%20project/Assets/FrameWork/ObjectPlacement/Examples/Object%20Placement%20Playground.unity) thử đặt trên lưới, xoay footprint, biên lưới, ô cấm, chồng lấn, gỡ và reset.

## Mang FrameWork sang project khác

Đóng Unity của game, chạy Install.cmd và nhập đường dẫn project. Bản 2.8.0 tự cấu hình AI, giữ tùy chỉnh và bộ nhớ cũ. Mở Codex tại gốc game. Các lệnh Import-FrameWork.ps1 bên dưới dùng khi muốn cài thủ công.

Xem [Framework Hub 2.8.0](FRAMEWORK_HUB.md) cho quy trình cài Assets hoặc UPM nhúng, quét project, Auto Setup, sửa reference, sinh tài liệu AI và cài 15 vai trò Codex từ tab AI Agents. Hub dùng chung Tools/Installer/Modules.json với importer. GameBootstrap.Context cung cấp ServiceScope có thể lồng nhau cho service do game sở hữu.

Mở Tools/FrameWork/Installer trên Windows với PowerShell 7 hoặc dùng script. Chọn nhóm bằng -Modules, mặc định Full có cả test. -EnableBackends thêm versionDefines. -Update dành cho bản có chỉ mục do Installer tạo, kiểm tra file sửa cục bộ và sao lưu asset cũ. Không có -Update thì script dừng nếu đã cài.

Trên Windows, đóng Unity của project đích rồi chạy từ thư mục gốc repo này:

```powershell
.\Import-FrameWork.ps1 -ProjectPath 'D:\GameUnity\MyGame' -WhatIf
.\Import-FrameWork.ps1 -ProjectPath 'D:\GameUnity\MyGame'
```

- Script dành cho project Unity 2022.3 hoặc Unity 6. Nó chép `Assets/FrameWork` cùng các file `.meta`, thêm package còn thiếu và giữ nguyên mục dependency có sẵn. Nếu project đích đã có FrameWork, script dừng để tránh ghi đè.
- PrimeTween 1.4.10 dùng tarball trong `LocalPackages` của **project đích** khi cần cài mới. UniTask và ZString dùng commit đã khóa của project này và cần Git/mạng nếu Unity chưa cache. uGUI, TMP (riêng trên Unity 2022.3) và Test Framework dùng mặc định theo dòng Unity nếu còn thiếu.
- Mở lại Unity để resolve package. Nếu project chưa có font mặc định của TMP và muốn dùng prefab UI mẫu, import **TMP Essential Resources**. Kiểm tra Console trước khi chạy scene mẫu. Với scene tổng quát, dùng URP nếu muốn hiển thị như repo mẫu.
- Script giữ cấu hình render, input, phiên bản Unity và các define của project đích. Nếu cần backend PrimeTween hoặc UniTask ở các API có điều kiện, bật `PRIME_TWEEN` hoặc `UNITASK` cho build target muốn dùng. Spine vẫn bật riêng theo README của module.

## Roadmap 2.3

Hub có Game Data Editor, Config Validator, Game Generator, Module Dashboard và AI Development. Khi có Features, sinh một trong bảy mẫu chơi thử và dùng Game Balance Simulator. Xem [hướng dẫn Features](My%20project/Assets/FrameWork/Features/README.md) cho Combat, Ability, Interaction, Progression, Upgrade, Shop, Loot, Quest, Offline Reward, CraftRecipe, ProductionQueue và template. Release Check và DeviceBenchmark hỗ trợ kiểm tra phát hành. Xem [kết quả theo giai đoạn](ROADMAP_2_3.md).

## Nền tảng runtime

- [Foundation](My%20project/Assets/FrameWork/Foundation/README.md) có SaveService, profile v2, backup, autosave, nhập dữ liệu cũ chủ động, ICloudProfile, ResourceService, SceneService và ConfigStore. Chưa tự chuyển PlayerPrefs cũ.
- [Features](My%20project/Assets/FrameWork/Features/README.md) có BuffService, WaveSpawner, WalletService, AchievementService. [Integrations](My%20project/Assets/FrameWork/Integrations/README.md) có RewardedAds, WheelAdsBridge, PurchaseService, Analytics và Remote Config. Cần kết nối SDK và backend của game.

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `Bootstrap` | `GameBootstrap` quản lý vòng đời service qua `IGameService.Init`, `StartService`, `Release`. |
| `Data` | `DataController`, `PrefData` và `Data.prefab` quản lý tiền, level và cài đặt bằng PlayerPrefs. |
| [Inventory](My%20project/Assets/FrameWork/Inventory/README.md) | InventoryService giới hạn stack và slot. Snapshot theo profile lưu cả số lượng và biên nhận. |
| [Rewards](My%20project/Assets/FrameWork/Rewards/README.md) | RewardService.Bind nối DailyLogin, DailyTask và Wheel. Recover đối soát giao dịch chờ. |
| `Identity` | `RuntimeId` và `IRuntimeEntity` định danh entity lúc chạy. |
| `EventBus` | Event kiểu mạnh qua `IGameEvent`, `EventChannel`, registry và subscription. |
| `Tick` | `TickScheduler`, nhóm tick, `ITickable`, `ITickSystem` và `TickManager.prefab`. |
| `Timing` | `TimerService`, `TimerHandle` và `Cooldown`. Có tài liệu riêng cho timer và cooldown. |
| `Async` | `AsyncWait` và runner cho thao tác chờ bất đồng bộ. |
| `Commands` | `CommandQueue` điều phối lệnh theo hàng đợi. |
| `Pool` | `PoolManager`, `MT_PoolManager`, `PoolItem` cho tái sử dụng object. Pool theo prefab hoặc slot đặt sẵn qua CreatePreplaced(slots). Warmup, ScheduleWarmup, PeakActive và ExhaustionCount. |

## Gameplay và tương tác

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `HFSM` | State machine phân cấp qua `Hfsm`, `HfsmState`. `BotBrain` và `BotTickManager` nối với Unity. EnableHistory bật bộ đệm vòng và cửa sổ Tools/FrameWork/HFSM Monitor. |
| `Movement` | `MovementController` kết hợp `NavMeshMovement` hoặc `TweenMovement`. `Waypoints` có `WaypointRoute`, `RouteFollower` và luồng checkpoint. Pause, Resume và SpeedMultiplier hỗ trợ Tween và NavMesh. |
| `Targeting` | `TargetScanner` tìm mục tiêu gameplay qua `ScanTarget`. TryFindBest hỗ trợ khoảng cách khi hòa điểm, ưu tiên, máu và hàm tùy chỉnh. |
| `ObjectPlacement` | `PlacementGrid` cho lưới XZ/XY, `PlacementBoard` quản lý ô, `PlacementController` điều khiển preview và đặt, `PlacementItem` cấu hình prefab/footprint. Có API reservation để nối pool. PlacementLayout quản lý di chuyển, xóa, 64 bước undo/redo và JSON theo prefab key. Xem [cách dùng](My%20project/Assets/FrameWork/ObjectPlacement/README.md). |
| ArrowIndicator | HUD độc lập, Styled Targets và SetStyle chỉnh icon/màu cho từng Transform, gom điểm chồng, chỉ hướng ngoài màn hình và sau camera, hiện khoảng cách trong safe area. |
| `Indicator` | `IndicatorManager` chọn target theo range, priority và độ ổn định chuyển mục tiêu. Có line of sight 2D/3D, chọn tay, UI bám điểm neo, click/hold/auto, Hold Events, Hold Repeat, cooldown theo action, progress, badge và cập nhật action lúc chạy. Prefab gồm System, Target, Container và Button. Button dùng mẫu 100Mile, icon mặc định, Otomanopee One, hiệu ứng nhấn và progress Hold/Auto. |
| `DailyLogin` | Config, service, manager và state cho thưởng đăng nhập hằng ngày. Manager lưu trạng thái qua PlayerPrefs. |
| `Tasks` | Config, định nghĩa, service và manager cho nhiệm vụ hằng ngày. Mỗi bảng có khóa lưu riêng. Xem phần bảo toàn dữ liệu và thưởng. |
| `Badges` | Catalog và key sinh sẵn, `BadgeService`, state, view, debugger và tích hợp Daily Login/Daily Task. |
| `TutorialConvert` | `TutorialManager`, sequence ScriptableObject, bước tutorial, điều kiện continue/signal, target hub, path, view và lưu hoàn thành qua store. Store mặc định dùng PlayerPrefs. |

### Các tình huống trong Reward Playground

- Nhận điểm danh 50 xu. Bấm Collect ba lần để nhận 2 ngọc và 3 sao. Đổi 3 sao lấy 20 xu. Tiêu 10 xu và nạp lại để kiểm tra số dư.
- Bấm Click / Đổi để chuyển sang Hold 1 giây, Auto 1,4 giây rồi về Click. Ra ngoài tầm để ẩn Indicator và trở lại để kích hoạt Auto lần nữa.
- Quay miễn phí một lần mỗi ngày. Lượt tiếp theo mô phỏng Ads thành công hoặc hủy. Kim chỉ ô thưởng, ví nhận qua RewardService.
- Bấm Xóa demo hai lần trong 4 giây, lấp đầy túi trước khi điểm danh. Thưởng chuyển sang chờ. Dọn hộp rồi Khôi phục. Dữ liệu chỉ dùng tiền tố fw.rewardlab.demo. Test tự động dùng GUID riêng.
- Scene chứa cấu hình riêng và template manager inactive. RewardPlayground tạo instance khi chạy. Không thêm scene vào Build Settings tự động.

### Các tình huống trong Indicator Playground

- **Click / Hold / Auto** thử click, giữ hoặc nhả sớm, tự kích hoạt theo thời gian, dismiss và reopen.
- **Runtime actions** thử text, icon, badge, khả dụng, thêm/xóa action và gọi `TryActivate()`.
- **Range / Priority** kéo Observer giữa hai target để thử trong/ngoài range, thứ tự ưu tiên và độ ổn định khi chuyển.
- **Line of sight 3D** và **Line of sight 2D** bật/tắt vật cản, chuyển giữa collider thường và trigger.
- **Manual / Camera** thử `Display()`, `Hide()`, `EnableAutomaticSelection()`, ngoài khung hình và phía sau camera.
- Xem [hướng dẫn Indicator](My%20project/Assets/FrameWork/Indicator/README.md) để lắp prefab vào scene khác.

## UI, âm thanh và hiệu ứng

Skill [unity-game-uiux](Skills/unity-game-uiux/SKILL.md) dùng cho UI/UX Unity. [Installer 2.8.0](FrameWork-2.8.0-Installer.zip) cài vào .agents/skills/unity-game-uiux qua Install.cmd hoặc Setup.ps1. Bộ nhớ [UIUX](My%20project/.ai/UIUX/) thuộc từng game, không chuyển qua ZIP.

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `UI` | `UIManager`, `UIService`, `UIView`, `UIPopup`, `UIButtonCustom`, thông báo và transition fade/scale/slide. |
| `UI/Setup` | `CanvasScalerFitter`, `MobileSafeArea`. |
| `UI/FloatingText`, `UI/RewardFly` | Manager, view và prefab cho chữ nổi và icon phần thưởng bay. |
| `UI/Wheel Lucky` | `PopupWheelLuckySimple` quản lý hiển thị, `LuckyWheelService` chọn thưởng và lưu lượt theo `LuckyWheelConfig`. Xem hướng dẫn Ads bên dưới. |
| `UI/Tools` | `UITheme`, `UIThemeBinding` và cửa sổ Editor hỗ trợ UI. |
| `Tweening` | `TweenAnimator` với track animation cho Transform/RectTransform và preview trong Editor. |
| `Localization` | `LocalizationManager`, `LocalizationTable`, `LocalizedText` và công cụ Inspector. Import CSV có Undo và hỗ trợ font TMP theo ngôn ngữ. |
| `AudioManager` | Manager, prefab và handle phát âm thanh. Có tài liệu cách dùng cùng Feedback. |
| `Feedback` | `Feedback`, FeedbackPreset, preview Inspector, danh sách entry, VFX và pool VFX. |
| `Haptics`, `Plugins/iOS` | `HapticManager` và cầu nối native `FrameworkHaptics.mm`. |
| `CameraEffects` | Camera shake có handle/runner và `CameraAspectFitter`. |
| `SpineAnimation` | `SpineAnimationBase` cho SkeletonAnimation và SkeletonGraphic. Hỗ trợ khởi tạo, đổi asset, đổi skin, play/stop và callback one-shot. Xem [cách bật module](My%20project/Assets/FrameWork/SpineAnimation/README.md). |

### Vòng quay và hiển thị số

- Đăng ký đúng một handler `AdRequested` khi dùng Ads. Popup cập nhật UI khi thêm hoặc gỡ handler. Chuyển mã yêu cầu cho callback của SDK và gọi `ResolveAd(id, rewarded)` trên main thread cả khi hủy hoặc lỗi. Chỉ truyền true khi SDK xác nhận thưởng. Đóng popup hủy yêu cầu đang đợi. SDK do game cung cấp.
- Đăng ký đúng một nơi nhận qua một trong hai sự kiện cấp thưởng. `RewardsReady` nhận `ReadOnlySpan<WheelReward>` trong callback. `RewardsClaimed` giữ API cũ và tạo bản sao riêng. Không cấp thưởng qua cả hai. Gọi `RebuildSlots()` sau khi đổi cấu hình khi vòng quay đang rảnh.
- Trong assembly FrameWork, Unity tự định nghĩa `ZSTRING` khi có package `com.cysharp.zstring`. Không thêm thủ công. Khi thiếu package hoặc bật `FRAMEWORK_DISABLE_ZSTRING`, BadgeView dùng Int32.TryFormat và TMP.SetCharArray với mảng 12 ký tự tái sử dụng. Khi import, thêm `-WithoutZString` để bỏ qua cài ZString và chép DLL Unsafe. Package Git khóa ở b9c1d8a8, cần DLL System.Runtime.CompilerServices.Unsafe 6.0.0 từ NuGet trong `Plugins/Unsafe`. Script import bỏ qua DLL khi phát hiện file cùng tên trong Assets hoặc Packages đích.

### Bảo toàn dữ liệu và thưởng

Khi dùng Inventory, đăng ký RewardService.Bind làm handler duy nhất. Gọi Recover sau khi nguồn khởi tạo và khi đã giải phóng chỗ trống. Gọi Dispose trước khi đổi profile và tạo service mới với ví mới. Bind, TryGrant và Recover từ chối service đã dispose. Không cấp tiền qua DataController lần nữa. Phần dưới mô tả hợp đồng nếu tự viết ví.

- DataController đọc trực tiếp PrefData để các đầu ghi dùng cùng số dư, level và cài đặt. DailyLogin và DailyTask giữ nguyên key đã tồn tại nhưng rỗng hoặc sai kiểu, báo lỗi khi Initialize. Với pending thiếu sequence hoặc payload sai cấu trúc, đối soát với biên nhận và bản sao lưu trước khi phục hồi. Không tự xóa giao dịch.

- Mỗi DailyLoginManager, DailyTaskManager và vòng quay cần SaveKey riêng. Dành cả hậu tố `.pending` và `.sequence` cho giao dịch. Chỉ cấp thưởng qua API manager hoặc popup. Gọi trực tiếp service bỏ qua cơ chế này.
- Đăng ký đúng một callback cấp thưởng đồng bộ. Trước khi gọi, framework lưu kết quả cùng trạng thái đã trừ lượt hoặc sao vào PlayerPrefs rồi gọi Save. Callback trả về bình thường được coi là đã cấp thành công. Nếu có lỗi, callback phải ném exception. Manager chuyển lỗi cho bên gọi, Wheel ghi log. Giao dịch còn chờ chặn lần nhận hoặc quay kế tiếp.
- Trong callback, đọc `Pending.Id` nếu ví cần chống trùng. Sau khi tải lại, kiểm tra `Pending` sau Initialize hoặc RebuildSlots. Nếu có giao dịch, đối soát cặp SaveKey và Id trong ví. Chỉ cấp `Pending.Rewards` nếu chưa cấp, lưu số dư cùng ID, sau đó gọi `Acknowledge(pending.Id)`. Không tự cấp lại khi chưa biết ví đã ghi hay chưa. PlayerPrefs không bảo đảm giao dịch nguyên tử với ví ngoài.
- DailyTaskManager giữ nguyên dữ liệu khi JSON hoặc ngày không hợp lệ và báo lỗi khởi tạo. Khôi phục từ bản lưu hợp lệ trước khi thử lại. Tiến độ thông thường được ghi ở LateUpdate, khi tắt manager và khi pause. Gọi Save nếu cần đọc JSON ngay trong cùng frame.
- PlacementController.TryPlace yêu cầu parent đang hoạt động. Khi dùng parent inactive cho pool, dùng TryReserveCurrent và tự quản lý Release.

## Công cụ Unity Editor

Từ bản 2.6.0, [Prefab Factory](My%20project/Assets/FrameWork/Features/README.md) tạo Player, Melee và Turret 3D kèm cấu hình và tùy chọn sinh test.

Module Dashboard có Dependency Graph và Impact Analysis theo assembly. Xem [hướng dẫn CLI và giới hạn](FRAMEWORK_HUB.md) cho Impact.ps1 và Workflow.ps1 -Paths trong mã nguồn.

- Hub 2.4 chọn Quick, Standard hoặc Production theo nhiệm vụ. AI Development xem trước tiêu chí, Workflow.ps1 tổng hợp bằng chứng và XML NUnit. Xem FRAMEWORK_HUB.md.

- [Framework Knowledge Base](FRAMEWORK_HUB.md#framework-knowledge-base) tự cập nhật theo import. Agent tra theo nhiệm vụ qua Tools/Installer/Knowledge.ps1 và chỉ đọc trang liên quan tại My project/.ai/Framework/Knowledge/.

- Framework Hub → Coding Rules quản lý bảy preset và quy tắc riêng trong ProjectSettings/FrameWorkCoding.json. AI Documentation sinh 12 nhóm tài liệu, cập nhật vùng quản lý của AGENTS.md và .editorconfig. Có bốn mẫu script và Code Validator chạy Roslyn theo yêu cầu trong Assets/0_Game.

| Thư mục | Đã có |
| --- | --- |
| `ButtonEditor`, `Editor` | Attribute `[FrameWork.Button]`, Inspector nút bấm và editor/drawer cho badge, feedback, button UI, tween. |
| `Tools/Common` | Field Inspector và tiện ích dùng chung cho Editor tools. |
| `Tools/QuickActions` | Cửa sổ Quick Actions. |
| `Tools/ReferenceFinder` | Tìm tham chiếu asset/object. |
| `Tools/SceneDiagnostics` | Collider Viewer, màu collider, hình wire và quét missing reference. |
| `Tools/AssetAndPivot` | Asset Size Viewer và Pivot Wrapper. |
| `Tools/AllocationReport` | Đọc và xem báo cáo allocation theo callsite. |
| `Tools/Animation` | `BoneBinder` và `TPoseResetter`. |

## Rà soát cấp phát runtime ngày 13/12/2026

Phạm vi là rà soát tĩnh theo module và đo một số luồng trong Unity Editor. Loại trừ EventBus, Base UI, Tick và Tutorial. Không suy ra kết quả Player từ test Editor.

| Nhóm | Kết quả và giới hạn |
| --- | --- |
| Feedback, Tweening | Tái dùng snapshot và effect theo vị trí, giữ thứ tự khi Delay bằng nhau. TrackState là struct. Đổi loại hiệu ứng, tăng số slot hoặc Instantiate VFX vẫn có thể cấp phát. |
| Tasks, Badges, DailyLogin, Data | Kiểm tra ngày bằng DateTime, tra ProgressKey bằng HashSet, tái dùng trạng thái lưu và danh sách listener. JSON và bản sao dữ liệu công khai vẫn cấp phát. |
| Wheel Lucky, FloatingText, RewardFly, UI Setup | Dùng RewardsReady cho đường nhận thưởng không cần bản sao. Pool của hai hiệu ứng UI giữ nguyên. Đo thêm chi phí dựng TMP, Canvas và cập nhật safe area trên thiết bị. |
| Commands, Async | Bỏ closure cho lệnh đồng bộ và thuê mảng khi hủy hàng đợi. Request, completion source và cancellation token source vẫn có vòng đời riêng. |
| Pool, CameraEffects, Timing, HFSM | Có bộ nhớ tái sử dụng. Đo lại khi số phần tử đồng thời vượt mức đã khởi tạo. |
| Movement, Targeting, Indicator, ObjectPlacement | Giữ bộ đệm dò mục tiêu, dữ liệu lưới và logic di chuyển. Cần thử khi đầy buffer và nhiều vật cản. Giữ thứ tự đăng ký Indicator khi tắt scene reload. |
| Bootstrap, Identity, Localization | Tạo danh sách service, ID và bảng dịch ở bước khởi tạo. Không đổi API chỉ để loại bỏ cấp phát một lần. |
| AudioManager, Haptics, Plugins, SpineAnimation | Cần thiết bị cho rung và âm thanh. Spine phụ thuộc runtime ngoài. Không đo các backend này. |
| Editor, ButtonEditor, Tools, UI Tools, SceneExample | Kiểm tra bằng biên dịch và các test công cụ hiện có. Không áp ngân sách GC gameplay cho cửa sổ Editor hoặc ví dụ. |

## Trạng thái xác minh

- 18/12/2026 — [Rà soát sau roadmap 2.3](FRAMEWORK_REVIEW_2026-12-18.md). Unity 6000.3.29f1 đạt 150/150 Edit Mode, 216/216 Play Mode và test importer. Chặn khóa thưởng hỏng, xác minh profile cloud, hoãn xác nhận IAP khi dispose, sửa warm-up, kiểm tra template và đo GC có đối chứng.

- 17/12/2026 — Coding Rules qua 98/98 Edit Mode và 163/163 Play Mode trên Assets, 28/28 test Hub trên UPM không ZString kể cả sau khi sinh và biên dịch bốn template. Xem FRAMEWORK_HUB.md để biết giới hạn và kết quả từng mốc.

- 17/12/2026 — Framework Hub qua 88/88 Edit Mode, 163/163 Play Mode trên bản Assets. Bản UPM nhúng không ZString qua 18/18 test Hub sau cập nhật. Chi tiết từng mốc và giới hạn trong FRAMEWORK_HUB.md.

- 17/12/2026 — Sau sáu giai đoạn, 70/70 Edit Mode và 160/160 Play Mode trên Unity 6000.6.9f1 ở bản mặc định và bản bỏ ZString bật UNITASK/PRIME_TWEEN. Cập nhật bản thứ hai sau import và chạy lại cũng đạt 230/230. Đối chiếu 298 file mỗi bản, bốn asmdef bản thứ hai có thêm versionDefines theo cấu hình.

- 17/12/2026 — Sau khi sửa 7 P1 và 19 P2 trong [báo cáo theo module](FRAMEWORK_REVIEW_2026-12-17.md), hai bản import có và không ZString trên Unity 6000.6.9f1 đều qua 65/65 Edit Mode và 105/105 Play Mode. Đối chiếu 251 file mỗi bản. Chưa chạy trên Unity 6000.3.29f1 của project chính, Player IL2CPP hoặc thiết bị thật.

- 13/12/2026, sau khi thêm Reward Playground. Unity 6000.3.29f1 Play Mode có ZString qua 49/49 trên project import tạm, gồm RewardPlaygroundTests. Đã so khớp 221 file C#, asmdef, scene mới và meta scene. Chưa thử thiết bị hoặc SDK thật.

- 13/12/2026, sau khi thêm Inventory và Rewards, nâng cấp bảy module và xóa GameDebugger. Unity 6000.3.29f1 qua 64/64 Edit Mode, 48/48 Play Mode trên mỗi cấu hình có và không có ZString. Đối chiếu SHA-256 của 216 file C# và asmdef ở mỗi bản import. Không còn tham chiếu GameDebugger trong source, asmdef, scene và prefab. Xem [đánh giá theo module](FRAMEWORK_REVIEW.md).

- 13/12/2026, sau sửa P1, P2 và tối ưu. Unity 6000.3.29f1 Edit Mode 63/63, Play Mode 30/30 trên mỗi cấu hình có và không có ZString. Xem [số đo và phạm vi](FRAMEWORK_REVIEW.md).

- 13/12/2026, hai project tạm import từ script trên Unity 6000.3.29f1, mỗi project qua 9/9 Play Mode với và không có ZString. Hai test mới nằm ở `Tests/Runtime/FeatureViewTests.cs`. Không đo GC riêng cho cập nhật TMP hoặc tween nút.

- 13/12/2026, Unity 6000.3.29f1. Edit Mode 63/63, gồm hai test PlacementBoard. Play Mode 7/7. Báo cáo trong `My project/Logs/EditorPassedCheck.xml` và `RuntimePassedCheck.xml`. Chạy test cửa sổ Editor với thiết bị đồ họa.
- Sau warm-up, mỗi phép thử 1.000 lần đo 0 byte managed trên thread hiện tại cho kiểm tra ngày kèm bật/tắt Badge, DailyTaskService.AddProgress, Feedback Event, TweenAnimator.Prepare và quay Ads giả lập qua RewardsReady. Test quay kết thúc trực tiếp, không chạy SDK, TMP hoặc toàn bộ animation. Xem `Tests/Runtime/RuntimeAllocationTests.cs`.

- Repo có source test cho AllocationReport, Animation, AssetAndPivot, QuickActions, ReferenceFinder, SceneDiagnostics và smoke test công cụ chung. Mở **Window > General > Test Runner** trong Unity để chạy các test hiện có.
- Máy hiện có báo cáo XML từ các lần chạy trước ở gốc workspace, gồm Indicator Upgrade, Waypoints, Badge và HFSM. Dùng các báo cáo đó làm lịch sử. Muốn xác nhận checkout hiện tại thì chạy lại test.
- **Indicator Playground** có trong working tree khi viết file này. Script đã biên dịch bằng compiler của Unity và các file ID trong scene đã được kiểm tra. Play Mode của scene mới còn chờ xác nhận vì Unity batch gặp lỗi kết nối Licensing Client.
- **Object Placement** đã biên dịch runtime, scene script và hai test Edit Mode bằng compiler của Unity. Kiểm tra lõi bên ngoài Unity cho kết quả 0 byte managed trong 100.000 vòng kiểm tra, giữ và giải phóng ô sau warm-up. Hai test board đã qua ngày 13/12/2026. Còn chờ đo preview trong Player.

## Nên làm tiếp hôm nay

Đã chạy Edit và Play Mode trên Unity 6000.3.29f1. Đo DeviceBenchmark trên thiết bị IL2CPP, kiểm tra migration trên bản sao dữ liệu game trước khi chuyển từng module sang SaveService. Thử provider thật trên môi trường sandbox của nhà cung cấp.

## Dùng cho phiên sau

Mỗi chat mới trong repo này bắt đầu bằng việc đọc toàn bộ file này theo quy ước trong `AGENTS.md`. Khi sửa một module, đối chiếu code, README của module và `git status`.

### Dọn bản build test

- Xuất bản build chỉ dùng để kiểm tra vào thư mục tạm riêng cho từng lượt.
- Sau khi ghi kết quả kiểm tra, xóa bản build test và các file đầu ra tạm do lượt đó tạo. Dọn cả khi build hoặc test thất bại. Kiểm tra lại thư mục đầu ra trước khi kết thúc lượt.
- Giữ lại bản build người dùng yêu cầu nhận. Giữ scene mẫu và mã nguồn test trong repo.

## Nhật ký thay đổi

- 21/12/2026 — Tối ưu IndicatorManager và IndicatorTarget (lưu Transform lúc đăng ký), ArrowIndicator (chỉ cập nhật marker đại diện và thuộc tính UI thay đổi). Bổ sung IndicatorExtensionTests, tạo IndicatorPerformanceTests.cs và meta. Cập nhật hai README, KnowledgeHints, Knowledge, Modules.json, FRAMEWORK_HUB, tổng quan và .ai/TASKS. Tạo [FrameWork-2.8.0-Installer.zip](FrameWork-2.8.0-Installer.zip), giữ ZIP cũ. Đã đối chiếu 1.072 tệp nguồn và thêm README.txt trong ZIP. Test-FrameWorkImport và Test-AISetup trên bản giải nén đạt. Nâng từ 2.7.0 UIUX và cài lặp giữ .ai/PROJECT.md, 62/62 tệp hai module khớp hash.
  - Play Mode Unity 6000.6.9f1 trên bản sao module đạt 24/24, gồm 32 vị trí dọc và ngang trước/sau camera. Chưa chạy toàn project 6000.3.29f1 hoặc đo thiết bị Android.
  - Trung vị µs/lượt trước và sau, warm-up 100, 9 lô × 100, luồng chính Editor batchmode không đồ họa. Indicator quét 128 mục tiêu 67,486 → 27,906 và 512 mục tiêu 263,161 → 99,237. Arrow Refresh tĩnh 16 điểm 122,645 → 58,214, tĩnh 64 điểm 914,214 → 201,025, camera di chuyển 64 điểm 1.095,485 → 243,396, gom nhóm 64 điểm 324,920 → 182,464. Mỗi ca 0 byte cấp phát quản lý cả trước và sau. Không tính khởi tạo, Canvas rebuild, GPU hay raycast LOS.

- 21/12/2026 — ArrowIndicator thêm Styled Targets, Track và SetStyle, ArrowMarkerView, Prefabs/ArrowIndicatorHUD và ArrowMarker, Examples/ArrowIndicator Playground và ArrowIndicatorPlayground.cs cùng meta. Cập nhật README, IndicatorExtensionTests, KnowledgeHints, Knowledge, .ai/UIUX, .ai/TASKS và tổng quan. 13/13 Play Mode trên bản sao module Unity 6000.6.9f1, gồm mở scene và kiểm tra prefab. Chưa xác minh Unity 6000.3.29f1 và hình ảnh trên thiết bị.

- 21/12/2026 — Mở rộng IndicatorAction, IndicatorButtonView và README với sự kiện giữ, lặp và hồi chiêu. Thêm ArrowIndicator, ArrowGlyph, README, IndicatorExtensionTests (11 ca) và meta. Cập nhật tổng quan, .ai/TASKS, KnowledgeHints và đồng bộ Knowledge (INDEX, Indicator, ArrowIndicator, Tests). Đã biên dịch nhóm runtime và test bằng Roslyn Unity 6000.6.9f1, kiểm tra diff. Chờ Play Mode 6000.3.29f1 và HUD trên thiết bị.

- 21/12/2026 — Khi tra cứu Indicator, Knowledge.ps1 đồng bộ .ai/Framework/Knowledge/Inventory.md và Tests.md. Đã kiểm tra diff chỉ đổi chỉ mục và mã băm trong hai trang này. Không sửa runtime.

- 21/12/2026 — Cập nhật Initialize-FrameWorkAI.ps1, Test-AISetup.ps1, FRAMEWORK_HUB và tổng quan. Tạo FrameWork-2.7.0-UIUX-Installer.zip (1.050 tệp), giữ ZIP gốc. Test-AISetup chạy trên bản giải nén đạt cài mới, cài lặp, giữ tùy chỉnh, từ chối marker và cấu hình lỗi. Ba phiên Codex CLI mới đọc skill dùng chung và bản project cho HUD, bỏ qua khi tính sát thương. Chưa chạy Unity Editor.

- 21/12/2026 — Thêm unity-game-uiux gồm lõi, metadata và 5 tài liệu trong Skills, cài bản dùng chung trên máy. Nối AGENTS.md, ui_ux_designer và mẫu bộ cài, sửa KnowledgeHints, đồng bộ INDEX và UI. Thêm DESIGN_SYSTEM, COMPONENTS, DECISIONS trong My project/.ai/UIUX và cập nhật tổng quan. Hai bản qua quick_validate, khớp hash. Knowledge định tuyến đúng 3 truy vấn UI và 3 ngoài UI. Chưa thử tự chọn skill trong phiên Codex mới. Không đổi runtime hay đóng gói lại ZIP.

- 20/12/2026 — Chốt ZIP FrameWork 2.7.0 AI-Native cùng danh mục API, định tuyến, kiểm tra tái sử dụng, ví dụ biên dịch được và Verify. Bộ cài cuối: 1.043 tệp, 879/879 hash tệp cài, đủ sáu nhóm và 15 vai trò; cài lặp không thêm file AI. Unity 6000.3.29f1: 211/211 Edit Mode có chọn lọc, 229/229 Play Mode, chạy Verify thêm 1/1. NUnit thiếu thời điểm hoặc danh sách ca vẫn WAIT. Bộ 50 câu chưa dùng để chỉnh từ khóa đạt đủ API 32/50 bằng từ khóa, 50/50 khi đưa vào lựa chọn của agent; riêng lựa chọn agent khớp đúng tập API 30/50. Đây là điểm định tuyến, không phải 50 tính năng đã triển khai. Không sửa 100 Mile Down.

- 20/12/2026 — Tạo FrameWork-2.6.0-Installer.zip (1.033 file), cập nhật README.txt trong gói, Tools/Installer/Modules.json, FRAMEWORK_HUB.md, tổng quan và .ai/{PROGRESS,TASKS}. Tạo và dọn Temp/Release260 gồm README, bản giải nén, project mới, manifest test, Check260, GameChecks, prefab, config, test sinh tự động, log và XML. Unity 6000.3.29f1 mở bản cài mặc định, cài lặp giữ manifest, 869/869 hash khớp. Thêm Test Framework 1.6.0 vào project tạm, mở menu Factory, kiểm tra chống ghi đè và tầm đánh sai. Bổ sung ReturnAll trong lớp pool thử nghiệm. Edit Mode 3/3, Play Mode 2/2. Dịch vụ cloud Unity lỗi kết nối.

- 20/12/2026 — Thêm Features/{ActorConfig,FactoryActor,Editor/PrefabFactory}.cs, Features/Tests/Editor (asmdef và PrefabFactoryTests), Tests/Runtime/FactoryActorTests.cs cùng meta. Sửa Features/{Combat.cs,Editor/FrameWork.Features.Editor.asmdef,README.md}, Tools/Installer/Editor/{HubWindow.cs,KnowledgeHints.txt}. Đồng bộ Knowledge/{Features,INDEX,Targeting,Tests,Tools.Installer}, tổng quan và .ai/{ARCHITECTURE,PROGRESS,TASKS,BUGS}. Tạo và dọn ProbeFactory20.cs, Assets/0_Game với prefab, config và test tạm, Temp/FactoryKnowledge20 và log/XML Factory*. Khôi phục define Android trong ProjectSettings.asset. Unity 6000.3.29f1 Edit 5/5, Play 5/5 chọn lọc. ZIP cũ giữ nguyên.

- 20/12/2026 — Đóng gói FrameWork-2.5.0-Installer.zip với Dependency Graph và Impact Analysis. Sửa Tools/Installer/Modules.json, FRAMEWORK_HUB.md, README.txt trong ZIP, tổng quan và .ai/{PROGRESS,TASKS}. Tạo và dọn Temp/Release250 gồm README, bản giải nén, project Unity mới và log. Đối chiếu 1.019 file, Install.cmd cài đủ sáu nhóm, 15 TOML, Unity 6000.3.29f1 biên dịch thành công. CLI thấy 19 assembly, cài lặp không đổi manifest. Dịch vụ cloud Unity báo lỗi kết nối. Chưa thử Play Mode trong game mới.

- 20/12/2026 — Thêm Tools/Installer/{Editor/DependencyGraph.cs,Impact.ps1,Tests/DependencyGraphTests.cs} và meta. Nối Editor/ModuleDashboard.cs, Workflow.ps1, Editor/KnowledgeHints.txt. Đồng bộ Knowledge/{Features,Tools.Installer,INDEX}.md, FRAMEWORK_HUB.md, tổng quan và .ai/{ARCHITECTURE,PROGRESS,TASKS,LESSONS}. Tạo và dọn Temp/ImpactKnowledge19, ImpactUPM19 và log/XML Impact19, Impact19Retry. Khôi phục define Android trong ProjectSettings.asset do Unity tự sửa. CLI Assets và fixture UPM đạt. Installer Edit Mode 95/97 lần đầu, 97/97 với SDK 8.0.318. Gọi được 15/15 vai trò trong repo. Chưa thử UI thủ công, game đích hay đóng gói lại.


- 18/12/2026 — Thêm Install.cmd, Setup.ps1, Initialize-FrameWorkAI.ps1, Test-AISetup.ps1 và FrameWork-2.4.1-Installer.zip (README trong gói). Sửa Tools/Installer/Modules.json, Editor/{AgentCatalog,CodingConfig,CodingDocuments,CodingPresets,CodingStandards,EditorRules,FrameworkKnowledge}.cs để dùng chung mã với PowerShell. Làm mới Knowledge, FRAMEWORK_HUB.md, tổng quan, nhật ký và .ai/{ARCHITECTURE, DECISIONS, LESSONS, PROGRESS, TASKS}. Tạo và dọn fixture Test-AISetup cùng Temp/AI241, AI241Unity, AI241Final. Kiểm tra cài mới, chạy lại, giữ cấu hình, marker sai, nâng cấp 2.4.0 Assets/UPM, ZIP 1.005 file. Unity 6000.3.29f1 đạt 45/45 Edit Mode chọn lọc. Chưa thử phiên Codex mới hoặc Play Mode.

- 18/12/2026 — Ghi kết quả đối chiếu ZIP 2.4.0 và bước cấu hình AI cho game mới vào .ai/PROGRESS.md và nhật ký. Chỉ đọc gói cài đặt, không sửa ZIP.

- 18/12/2026 — Trở về 2.4.0. Xóa ZIP 2.5, Tools/Installer/Bridge.ps1, Editor/BridgeInbox.cs, Editor/EditorBridge.cs, Tests/BridgeTests.cs và meta. Khôi phục Modules.json, Agents/Delegation.txt, Editor/DevelopmentPanel.cs, Editor/KnowledgeHints.txt và FRAMEWORK_HUB.md từ ZIP 2.4. Làm mới Knowledge, gỡ chỉ dẫn Bridge và bổ sung quy tắc tiết kiệm ngữ cảnh trong AGENTS.md. Cập nhật tổng quan, nhật ký và .ai/{ARCHITECTURE, DECISIONS, LESSONS, PROGRESS, TASKS}. Đối chiếu 1.005 file khớp bản 2.4, thử truy vấn và phân loại ba mức. Không chạy lại Unity.

- 18/12/2026 — Hub 2.5.0. Thêm Tools/Installer/Bridge.ps1, Editor/{BridgeInbox, EditorBridge}.cs, Tests/BridgeTests.cs và meta. Sửa DevelopmentPanel.cs, Modules.json, KnowledgeHints.txt, Agents/Delegation.txt, AGENTS.md, Knowledge tự sinh, FRAMEWORK_HUB.md, tổng quan, nhật ký và .ai/{ARCHITECTURE, DECISIONS, LESSONS, PROGRESS, TASKS}. Tạo FrameWork-2.5.0-Installer.zip, giữ 2.4. Đã tạo và dọn Temp/Bridge25 gồm probe, bản giải nén và project cài thử. Unity 6000.3.29f1 đạt 48/48 Edit Mode chọn lọc sau khi cô lập object test theo GUID. Thử chín lệnh thật gồm Play/Stop, quyền đọc, tên request sai và ID trùng. Hồi quy importer đạt, ZIP cài sáu nhóm, đối chiếu 1.013 file. Chưa thử UI thủ công hay chạy toàn bộ test 2.5.

- 18/12/2026 — Hub 2.4.0. Thêm Tools/Installer/Editor/ProductionWorkflow.cs, Workflow.ps1, Tests/WorkflowTests.cs và meta. Cập nhật Modules.json, ContextBuilder, DevelopmentPanel, KnowledgeHints, Agents/Delegation.txt, AGENTS.md, trang Knowledge tự sinh, FRAMEWORK_HUB.md, tổng quan, nhật ký và .ai/{ARCHITECTURE, CONVENTIONS, DECISIONS, PROGRESS, TASKS, LESSONS}. Tạo FrameWork-2.4.0-Installer.zip, giữ bản 2.3.0. Đã tạo và dọn Temp/Workflow24, Temp/Workflow24Full và project test importer. Sau khi bổ sung tài nguyên, đồ họa, quyền ghi và SDK 8 cho môi trường test, đạt 166/166 Edit Mode Unity 6000.3.29f1. Kiểm tra PASS, FAIL, WAIT với XML, hồi quy importer, đối chiếu 1.005 file ZIP và cài sáu nhóm thành công. Chưa chạy Play Mode, phiên agent mới hoặc đo token thực tế.

- 18/12/2026 — Ghi đề xuất thử quy trình sản xuất game bằng AI vào .ai/PROGRESS.md và nhật ký. Đã đọc ReleaseCheck.cs và báo cáo review, chưa chạy build.

- 18/12/2026 — Framework Knowledge Base. Thêm Tools/Installer/Editor/{FrameworkKnowledge.cs, KnowledgeUpdater.cs, KnowledgeHints.txt}, Knowledge.ps1, Tests/KnowledgeTests.cs và meta. Sửa ContextBuilder.cs, Documentation.cs, Agents/Delegation.txt và AGENTS.md. Sinh 56 trang ở My project/.ai/Framework/Knowledge, gồm INDEX, _Root và 54 nhóm. Cập nhật FRAMEWORK_HUB.md, tổng quan, nhật ký và .ai/{ARCHITECTURE, DECISIONS, PROGRESS, TASKS, BUGS}. Đối chiếu 445 file và truy vấn PowerShell, kể cả cấu trúc UPM cài một phần. Tạo và dọn project Temp/Knowledge1218. Unity 6000.3.29f1 đạt 30/30 Edit Mode chọn lọc sau khi thay delayCall bằng update, gồm probe import, đổi tên và xóa. Chưa chạy Unity UPM, đo token thật hoặc đóng gói lại ZIP.

- 18/12/2026 — Bổ sung quy tắc phân tích vòng đời và lỗi vào AGENTS.md, Tools/Installer/Agents/Delegation.txt. Ghi năm luồng trong .ai/ARCHITECTURE.md, cập nhật .ai/PROGRESS.md và nhật ký. Đối chiếu tĩnh, chưa chạy Unity.

- 18/12/2026 — Bổ sung tự tra cứu và dùng lại API, prefab theo hành vi trong AGENTS.md và Tools/Installer/Agents/Delegation.txt. Cập nhật .ai/PROGRESS.md, .ai/DECISIONS.md và nhật ký. Mẫu khớp repo, chưa thử phiên mới hoặc đóng gói lại ZIP.

- 18/12/2026 — Ghi quyết định giữ một project trong .ai/DECISIONS.md, cập nhật .ai/PROGRESS.md và nhật ký. Đã kiểm tra AgentPanel và TOML, chọn submodule mới là đề xuất.

- 18/12/2026 — Ghi đề xuất nhiều game vào .ai/PROGRESS.md và nhật ký. Đã đối chiếu FRAMEWORK_HUB.md, chưa sửa runtime hoặc chạy Unity.

- 18/12/2026, Pool đặt sẵn. Thêm CreatePreplaced(slots) và FromPreplaced(slots) vào PoolManager.cs; giữ nguyên đường prefab. Bỏ qua slot bị hủy thay vì báo cạn sai, không sinh slot bù. Thêm AuthoredPoolTests, AuthoredPoolLostSlotTests, hai kiểu fixture và meta; cập nhật README Pool cùng bảng tổng quan này. Unity 6000.3.29f1 sandbox: 150/150 Edit Mode và 223/223 Play Mode; 1.000 vòng thuê/trả slot còn sống không GC.Alloc, có đối chứng dương. Chưa đo Android, không nhập thay đổi này sang 100Mile.

- 18/12/2026 — Chuẩn bị commit Framework 2.3.0, các bản sửa sau review, test, tài liệu và ZIP. Giữ cấu hình camera URP của Game Systems Playground có trong ZIP. Không đưa UniversalRenderPipelineGlobalSettings.asset và SceneTemplateSettings.json vào commit. Cập nhật tổng quan và .ai/PROGRESS.md.

- 18/12/2026 — Tạo FrameWork-2.3.0-Installer.zip nội bộ, gồm Install.cmd, Setup.ps1, README.txt, Import-FrameWork.ps1, FRAMEWORK_HUB.md, nguồn FrameWork kèm meta và PrimeTween. Đã giải nén, chạy Setup.ps1 với đường dẫn có khoảng trắng, xác nhận 6 nhóm Assets không kèm test và tarball. Đã dọn KitCheck1218. Chưa mở Unity trên bản cài này. Cập nhật .ai/PROGRESS.md và tổng quan.

### 18/12/2026 — Rà soát sau 10 giai đoạn

- Sửa SaveService, PurchaseService, PendingReward, DailyLoginManager, DailyTaskManager, LuckyWheelService, PopupWheelLuckySimple, PoolManager, Combat, MovementController và ActionTemplates. Sửa Health, ReuseResolver, ProjectScanner, GameConfigValidator, GameTable và Import-FrameWork.ps1.
- Thêm PoolWarmupRegressionTests và meta. Mở rộng CombatInteractionTests, ReviewGameplayTests, RewardSafetyTests, RoadmapPhase2Tests, RoadmapPhase5Tests, RuntimeAllocationTests, TemplateTests, GameTableTests, Test-FrameWorkImport.ps1. Tạo FRAMEWORK_REVIEW_2026-12-18.md, sửa tổng quan và .ai/{PROGRESS,TASKS,BUGS,LESSONS}. Đã dọn Review1218 gồm project thử, PrefsProbe, log, XML, dữ liệu profiler và các fixture importer. Kết quả và phần còn chờ ở báo cáo trên.

- 17/12/2026 — Roadmap 10/10 v2.3. Thêm ReleaseCheck, ReleaseTests, DeviceBenchmark, DeviceBenchmarkTests và meta, ROADMAP_2_3.md. Sửa TemplatePlayground, TemplateTests, InventoryService, QuestService, QuestProductionTests, README Features, Modules.json, ProjectSettings.asset (define Android), FRAMEWORK_HUB.md, tổng quan và .ai/{ARCHITECTURE,DECISIONS,BUGS,LESSONS,PROGRESS,TASKS}. Đã sửa đọc CSV, chặn nhận online, cache GUIStyle, sửa bộ đếm Unity 6.3 và báo cáo dung lượng APK. Android Edit 157/157, Play 202/202 trong Editor, 339 file khớp SHA-256, build ARM64 IL2CPP thử thành công. Đã dọn Roadmap1217Ten gồm probe, game mẫu sinh tạm, bản sao cấu hình, cache, log, XML, APK và đầu ra tạm của importer. Chưa thử thiết bị, SDK thật hoặc migration dữ liệu người chơi.

- 17/12/2026 — Roadmap 9/10 v2.2. Thêm Features/TemplatePlayground, ActionTemplates, EconomyTemplates, TemplateTests và meta. Sửa GameGenerator, Modules.json, README Features và FRAMEWORK_HUB.md. Sinh 7 game và probe tạm trong bản sao, Edit 155/155, Play 199/199 gồm khởi tạo prefab và kiểm tra config.

- 17/12/2026 — Roadmap 8/10 v2.1. Thêm ContextBuilder, DevelopmentPanel, DevelopmentTests và meta. Sửa HubWindow, CodingAnalyzer, Modules.json, FRAMEWORK_HUB.md. Edit Mode 148/148. Chưa chạy lệnh CI riêng.

- 17/12/2026 — Roadmap 7/10 v2.0. Thêm GameGenerator, ModuleDashboard, GeneratorTests và meta. Sửa HubWindow, InstallerWindow, Modules.json, hai script PowerShell cài và test, FRAMEWORK_HUB.md. Sửa tạo scene additive khi chưa lưu và khi đã active. Installer đạt, sinh DemoRunner bằng probe tạm, Edit 140/140 gồm một test game sinh ra.

- 17/12/2026 — Roadmap 6/10 v1.9. Thêm Features/BalanceSimulator, Editor/BalanceWindow, WheelSimulation, asmdef Editor, BalanceTests, WheelSimulationTests và meta. Sửa asmdef test Editor, README Features và Modules.json. Installer đạt, 132/132 Edit, 188/188 Play.

- 17/12/2026 — Roadmap 5/10 v1.8. Thêm QuestService, ProductionQueue, QuestProductionTests và meta, sửa InventoryService, README Features, Modules.json. Chặn bỏ qua thời gian, item không tồn tại và ghi mốc sau lỗi. Play Mode 180/180.

- 17/12/2026 — Roadmap 4/10 v1.7. Thêm ShopService, Progression, ShopProgressionTests và meta, cập nhật InventoryService, README Inventory và Features, Modules.json. Sửa lỗi nhận đơn kỳ cũ bằng lưu period cùng giao dịch. Play Mode 174/174 sau sửa.

- 17/12/2026 — Roadmap 3/10 v1.6. Thêm Features/Combat, InteractionService, Tests/Runtime/CombatInteractionTests và meta. Cập nhật README Features, Modules.json. Play Mode 169/169.

- 17/12/2026 — Roadmap 2/10 v1.5. Thêm GameTable, GameDataWindow, GameConfigValidator, GameTableTests kèm meta, sửa HubWindow, Modules.json, FRAMEWORK_HUB.md và bộ nhớ. Edit Mode 131/131 trên 6000.3.29f1. Chưa thao tác cửa sổ thủ công.

### 17/12/2026 — Roadmap 1/10

- v1.4 sửa Health, Modules.json, HubTests, SaveService, RoadmapPhase2Tests, README Foundation, FRAMEWORK_HUB.md, tổng quan và .ai/{BUGS,LESSONS,PROGRESS,TASKS}. Bảo vệ nhập số nguyên, kiểm tra SaveKey, sửa CS1061 trên 6.3. Test importer đạt. Bản sao Roadmap1217Ten trên Unity 6000.3.29f1 đạt 119/119 Edit và 163/163 Play sau khi tạo lại ProjectSettings thử và dùng SDK 8 trên PATH.

### 17/12/2026 — Đề xuất sau Hub 1.3.0

- Đồng bộ .ai/PROGRESS.md với kết quả đã ghi và bổ sung mục nhật ký này. Đã đọc Health.cs và hướng dẫn Hub. Chưa thay đổi mã hoặc chạy lại Unity.

### 17/12/2026 — Framework Hub 1.3.0, AI Agents

- Đóng gói 15 mẫu TOML trong Tools/Installer/Agents, thêm 11 vai trò vào .codex/agents của repo và giữ 4 vai trò gốc. Hub có tab AI Agents, danh mục, bảng phân công cho Lead, preview, kiểm tra xung đột và sao lưu khi cập nhật. Ghi phiên bản 1.3.0 trong Modules.json. Lead giữ quyền điều phối và ghi nhật ký.
- Hoàn tất tương thích file cũ trong AgentInstaller, bảo vệ vùng Coding Rules trong AgentRouting, làm rõ hành vi preset trong AgentPanel và bổ sung test hồi quy trong AgentTests. Chỉ các phiên bản đã nhận diện mới được tái sử dụng; file tùy chỉnh không bị ghi đè. Cập nhật hướng dẫn FRAMEWORK_HUB.md và mục tổng quan này.
- Test Installer đạt, Assets **112/112 Edit Mode và 163/163 Play Mode**, UPM nhúng bỏ ZString **43/43 Edit Mode (42 test Hub và 1 test tích hợp cài từ bốn agent gốc)** trên Unity 6000.6.9f1. Kiểm tra TOML của cả 15 vai trò và 15 mẫu. Chưa thử gọi từng vai trò từ Codex, giao diện Editor bằng tay hoặc Unity 6000.3.29f1. Các bản thử được dùng riêng và dọn sau kiểm tra.

### 17/12/2026 — Framework Hub 1.2.0, chín giai đoạn Coding Rules

- Thêm CodingStandards, CodingConfig, CodingPresets, CodingPanel, CodingDocuments, EditorRules, ScriptTemplates, CodingAnalyzer, CodingReport, nguồn Roslyn Rules.cs.txt và Rules.csproj.txt, CodingTests cùng thư mục và meta tại Tools/Installer. Cập nhật Modules.json, HubWindow và Documentation để dùng cấu hình game, sinh và sao lưu tài liệu con, giữ nội dung ngoài marker, chặn ghi khi file thay đổi sau preview. Cập nhật FRAMEWORK_HUB.md và tổng quan này.
- Chạy test importer và cả hai bộ Unity sau từng mốc, kết quả cuối 261/261 trên Assets. Tạo và dọn CodingRun, CodingUPM, project test importer, probe Editor, script, cấu hình và tài liệu thử, cache Roslyn, backup, log và XML tạm. Không áp dụng cấu hình, sinh AGENTS hay .editorconfig vào project chính. Chưa chạy trên Unity gốc, chưa kiểm tra giao diện thủ công.

### 17/12/2026 — Framework Hub 1.1.0, 12 giai đoạn

- Thêm Hub, Modules.json, Manifest, ProjectScanner, ReuseResolver và Dependencies trong Tools/Installer. Sửa Import-FrameWork.ps1 để chia sẻ phụ thuộc, kèm Hub khi cài từng nhóm, hỗ trợ UPM nhúng, lọc Unsafe trước khi kiểm tra hash và GUID. Cập nhật InstallerWindow, Test-FrameWorkImport.ps1 và kiểm tra dữ liệu game, xung đột, cài và cập nhật package.
- Mở rộng GameBootstrap với ServiceScope, thêm HubScopeTests. Thêm Setup, HubWindow, Documentation, Recipes, Health, asmdef test Editor, HubTests và meta liên quan. Kiểm tra Undo, chống tạo trùng prefab nhiều manager, giữ nội dung AGENTS ngoài marker, sinh danh mục và sáu hướng dẫn gameplay. Không sinh tài liệu AI vào project gốc.
- Tạo FRAMEWORK_HUB.md, cập nhật hướng dẫn và kết quả tại đây. Sau từng mốc chạy test importer, Edit Mode và Play Mode. Mốc cuối đạt 251/251, đối chiếu 313 file. Dọn HubRun, HubUPM, testplan, backup, log, XML và project tạm của test importer. Chưa kiểm tra trên phiên bản Unity gốc và thiết bị.

### 17/12/2026 — Triển khai tuần tự sáu giai đoạn

1. Sửa Bootstrap, CommandQueue, AsyncWait, TargetScanner, FloatingText, CameraShake, Spine, HapticManager, InventoryService, kiểm tra DLL trong importer, công cụ Theme/Undo, BoneBinder, Asset Size, Pivot và Allocation Report. Thêm benchmark. Sau sửa, đạt 65 Edit và 117 Play.
2. Thêm Foundation, adapter Resources và Addressables tùy chọn, save/profile, scene, config, README. Chuyển ví dụ Foundation từ SceneExample vào assembly riêng. Đạt 65 và 132.
3. Nâng Pool, HFSM và Monitor, Movement, SpatialGrid, Stats, Inventory, Equipment, Placement, Indicator, FeedbackLibrary và timeline, Audio, Localization. Thêm Gameplay Playground. Đạt 65 và 143.
4. Thêm Features, buff, spawn, ví, thành tựu, biên nhận và lịch sử Inventory, cập nhật modifier Stats và ID thuê Pool. Thêm scene, script ví dụ và README. Đạt 65 và 151.
5. Thêm Integrations, provider giả, scene, README, kết nối ví và quyền truy cập assembly cho IAP. Kiểm tra phát lại sau 101 giao dịch. Đạt 65 và 160.
6. Tách Core và Gameplay bằng asmdef/asmref, cập nhật tham chiếu runtime, editor và test, điều chỉnh quyền truy cập PoolItem.OwnerPool. Thêm cửa sổ Installer, mở rộng Import-FrameWork.ps1, tạo Test-FrameWorkImport.ps1. Thêm RoadmapPhase1–6Tests cùng các file .meta cho mã, thư mục, scene và tài liệu mới. Tạo ROADMAP_VERIFICATION.md và cập nhật tổng quan, hướng dẫn, trạng thái, việc tiếp theo tại đây. Đạt 70 và 160, test PowerShell đạt. Dọn project thử RoadmapRun, RoadmapMinimal, RoadmapFallback, mẫu kiểm tra importer, backup và đầu ra tạm. Chưa đo được GC đáng tin cậy hoặc kiểm tra SDK, thiết bị thật.

- 17/12/2026 — Sửa PoolManager, DataController, PendingReward, DailyLoginManager, DailyTaskManager, RewardService, hai adapter Badge, PopupWheelLuckySimple, GameTimeController, StatService và ConditionSet. Sửa IndicatorManager, Hfsm, MovementController, RouteFollower, PlacementBoard, PlacementLayout, TweenAnimator, AudioManager, AudioPlaybackHandle, Feedback, LocalizationManager, CanvasScalerFitter và RewardFlyManager. Chống vòng tham chiếu trong ToolEditorUtility và ReferenceFinderWindow, hỗ trợ Unity 6.6 trong ColliderColorStore, scanner và ToolWindowSmokeTests. Sửa ReferenceFinderTests cùng asmdef. Thêm ReviewEconomyTests, ReviewGameplayTests, ReviewCallbackItem và CyclicReferenceProbe cùng meta ở Tests/Runtime. Chuyển probe khỏi thư mục Editor để gắn được lên GameObject. Cập nhật README DailyLogin, Tasks, Rewards, Pool, báo cáo ngày 17/12 và tổng quan. Tạo và dọn ReviewRun1217, ReviewRun1217Fallback cùng log và XML. Dùng Unity 6000.6.9f1 do máy thiếu 6000.3.29f1, bỏ dependency VR chỉ ở bản thử. Hai cấu hình đều qua 65/65 Edit Mode và 105/105 Play Mode, 41 ca mới. Hash 251 file mỗi bản khớp. Chưa thử SDK Ads, tải audio nền trên thiết bị, ngắt tiến trình thật hoặc IL2CPP.

- 17/12/2026 — Thêm FRAMEWORK_REVIEW_2026-12-17.md với vị trí mã, mức ưu tiên, hướng xử lý và ca kiểm thử. Cập nhật ngày, trạng thái xác minh và nhật ký trong FRAMEWORK_OVERVIEW.md. Đã đối chiếu tĩnh với mã và test hiện có. Chưa sửa runtime, chạy Unity hoặc đo Player.

Mỗi lượt có thay đổi workspace đều ghi tại đây, gồm thêm, sửa, xóa, đổi tên, di chuyển và tạo mới. Gộp các thay đổi liên quan, ghi kết quả xác minh hoặc việc còn chờ. Cập nhật cả phần tổng quan nếu nội dung hiện tại đã đổi.

- 13/12/2026 — Thêm GameTime, Conditions, Stats, README từng module, tooltip tiếng Việt, ConditionRuleDrawer, Game Systems Playground, GameSystemsPlayground.cs, Demo Unlock.asset và GameSystemsTests cùng meta. DailyLogin, DailyTask và Wheel Lucky dùng lịch chung. Giữ tiến độ DailyTask khi lùi ngày, làm mới lượt quay miễn phí trên popup. Inventory và Tasks cung cấp kiểm tra mã cho Conditions. Cập nhật tổng quan và bộ nhớ .ai. Unity 6000.3.29f1 qua 64/64 Edit Mode, 65/65 Play Mode trên mỗi bản có và không ZString, 231 file mỗi bản khớp. Đã tạo và dọn ReviewRun1213 gồm hai project, script dựng scene, log và XML. Chưa thử Player hoặc nguồn giờ máy chủ thật.

- **21/11/2026** — Thêm Indicator Playground với sáu nhóm test, script điều khiển và hướng dẫn trong README Indicator. Đã biên dịch script và kiểm tra tham chiếu scene. Play Mode còn chờ xác nhận.
- **21/11/2026** — Tạo file tổng quan framework, bổ sung nhật ký và thêm `AGENTS.md` để duy trì nhật ký qua các phiên.
- **21/11/2026** — Cập nhật `AGENTS.md` và phần hướng dẫn phiên sau để yêu cầu đọc toàn bộ file tổng quan ngay khi bắt đầu mỗi chat mới trong repo.
- **21/11/2026** — Thêm `SpineAnimationBase`, assembly tùy chọn `FrameWork.SpineAnimation` và README bật module. Đối chiếu API với mã nguồn spine-unity 4.2. Project chưa import Spine Runtime nên còn chờ xác nhận trong Play Mode.
- **21/11/2026** — Bọc `SpineAnimationBase.cs` và các import Spine bằng `#if FRAMEWORK_SPINE` theo mẫu `PRIME_TWEEN`. Cập nhật README Spine và kiểm tra define khớp với asmdef.
- **21/11/2026** — Thêm module Object Placement, scene Playground, README và hai test cho biên, ô cấm, chồng lấn và reservation cũ. Đã biên dịch toàn bộ C# và đo 0 byte managed cho lõi board qua 100.000 vòng. Play Mode, Unity Test Runner và profiling preview còn chờ Licensing Client.
- **21/11/2026** — Thêm Tooltip Inspector và comment tiếng Việt cho Object Placement. Giải thích gốc và trục lưới, pivot, footprint, vòng đời giữ ô và cách preview tái sử dụng dữ liệu.
- **21/11/2026** — Thêm quy ước dọn bản build test và file đầu ra tạm trước khi kết thúc lượt.
- **21/11/2026** — Sửa lỗi vị trí PrimeTween sau khi project chuyển sang Unity 6.3. Di chuyển tarball và metadata ra `LocalPackages`, cập nhật manifest, lockfile và đích của installer. Giữ nguyên nội dung PrimeTween 1.4.10.
- **21/11/2026** — Thêm script mang FrameWork sang project khác, giữ phiên bản package đã có, chép tarball PrimeTween tới vị trí hợp lệ và bổ sung hướng dẫn cho Unity 2022.3/6. Đã thử chế độ xem trước và chép thật trên hai cấu trúc project tạm, kiểm tra giữ dependency đã có, đúng đường dẫn PrimeTween và từ chối ghi đè. Còn chờ xác minh Unity resolve package và biên dịch trên project đích thực tế.

- **13/12/2026** — Khởi tạo .ai/ gồm PROJECT, ARCHITECTURE, CONVENTIONS, DECISIONS, PROGRESS, TASKS, BUGS và LESSONS (.md). Ghi nhận review tĩnh vòng quay, nhiệm vụ, Feedback, Badge, Targeting và RewardFly. Chưa sửa runtime, chưa đo GC trong Player.

- **13/12/2026** — Rà soát runtime và công cụ ngoài EventBus, Base UI, Tick và Tutorial. Thêm ZString vào manifest, lockfile, FrameWork.asmdef và Import-FrameWork.ps1, bổ sung Plugins/Unsafe với DLL, giấy phép và thông báo. Sửa BadgeView, BadgeService, Badge và adapter, DailyTaskService/Manager, Feedback/FeedbackEntry, TweenAnimator, CommandQueue, IndicatorTarget và GameDebugInputBlocker. Thêm LuckyWheelService, sửa PopupWheelLuckySimple và LuckyWheelConfig để xác nhận Ads và hỗ trợ RewardsReady. Thêm Tests/Runtime, asmdef, test và các .meta liên quan. Sửa menu Replace Font trong ToolWindowSmokeTests. Cập nhật tổng quan và bộ nhớ .ai. Unity đã tạo log, XML trong Logs và ghi lại ba file cấu hình Editor, đã hoàn nguyên ba thay đổi tự sinh. Dọn project import tạm sau khi thử tránh trùng DLL. Kết quả cuối 63/63 Edit Mode, 7/7 Play Mode. Chưa đo Player hoặc tích hợp SDK Ads.

- **13/12/2026** — Thêm version define ZSTRING trong FrameWork.asmdef, fallback bộ đệm trong BadgeView, tùy chọn -WithoutZString trong Import-FrameWork.ps1. Đồng bộ IndicatorButtonView, prefab, bốn sprite, Otomanopee One TTF/SDF cùng metadata từ thư mục framework của 100Mile. Bổ sung giấy phép OFL và .meta. Cập nhật README Indicator, tổng quan, .ai, asmdef test và thêm FeatureViewTests.cs cùng .meta. Unity đang mở project chính nên dùng hai project import tạm. Mỗi bản qua 9/9 Play Mode. Đã kiểm tra hash file nguồn và define của compiler. Dọn hai project tạm sau kiểm tra. Chưa đối chiếu ảnh trong Game View.

- **13/12/2026** — Thêm .codex/agents/framework-reviewer.toml cho review Unity theo phạm vi repo. Đã kiểm tra cú pháp TOML và trường bắt buộc, chưa thử nạp ở phiên mới. Ghi kết quả rà soát tĩnh về rủi ro cấp thưởng và save vào .ai/PROGRESS.md và .ai/TASKS.md. Chưa sửa runtime hay chạy test tái hiện.

- **13/12/2026** — Thêm framework-architect.toml, performance-engineer.toml và qa-engineer.toml trong .codex/agents, giữ framework-reviewer.toml. Bổ sung điều phối theo task và giới hạn ngữ cảnh trong AGENTS.md. Cập nhật .ai/PROGRESS.md, TASKS.md và CONVENTIONS.md. Đã kiểm tra bốn TOML, tên duy nhất, trường bắt buộc, tham chiếu và phần hướng dẫn cũ. Chưa thử nạp ở phiên mới.
- **13/12/2026** — Thêm [báo cáo rà soát module](FRAMEWORK_REVIEW.md), cập nhật .ai/PROGRESS.md, TASKS.md và BUGS.md. Đã đối chiếu tĩnh với mã nguồn. Chưa sửa runtime, chạy Unity hoặc đo Player trong lượt này.

- **13/12/2026** — Sửa DataController, thêm PendingReward.cs và meta, sửa manager và service DailyLogin, DailyTask, popup và service Wheel Lucky. Tối ưu PoolManager, Feedback, IndicatorManager, TargetScanner, AsyncWait và CameraAspectFitter. Sửa BotBrain, BotTickManager, PlacementController và Import-FrameWork.ps1. Sửa RuntimeAllocationTests, thêm RewardSafetyTests, InteractionRegressionTests, ReturnOnceOnGetItem và TickProbeBrain cùng meta. Cập nhật FRAMEWORK_REVIEW.md, tổng quan và .ai/ARCHITECTURE, DECISIONS, PROGRESS, TASKS, BUGS, LESSONS. Project chính có lockfile. Tạo và dọn ReviewRun1213 gồm snapshot cấu hình, hai project thử, XML và log. Lần đầu thiếu TMP, bổ sung từ project chính. Kết quả cuối 63/63 Edit Mode, 30/30 Play Mode trên từng bản, rollback import qua. Chưa đo IL2CPP.

- **13/12/2026** — Thêm Inventory và Rewards cùng service, README, metadata. Sửa DailyLoginManager, DailyTaskManager, LuckyWheelService và PopupWheelLuckySimple để nối IRewardSource. Nâng MovementController, MovementSystem, NavMeshMovement, TweenMovement, RouteFollower, Hfsm, ScanTarget, TargetScanner, PlacementBoard, Feedback, FeedbackEditor, LocalizationTable, LocalizationManager, LocalizedText, LocalizationTableEditor, asmdef Editor và PoolManager. Thêm HfsmMonitor, PlacementLayout, FeedbackPreset, LocalizationCsv, README Pool và meta. Xóa Tools/GameDebugger cùng runtime, Editor, test, asmdef và metadata, bỏ nút QuickActionsWindow và mục ToolWindowSmokeTests. Sửa RuntimeAllocationTests, thêm FrameworkFeatureTests và Tests/Editor với asmdef, LocalizationCsvTests, FrameworkInspectorTests và meta. Cập nhật hướng dẫn Movement, HFSM, Targeting, ObjectPlacement, FeedbackUsage, Localization, tổng quan, báo cáo review và bộ nhớ .ai. Tạo và dọn ReviewRun1213 gồm hai project thử, log và XML. Sửa thứ tự ResetPath và isStopped sau test NavMesh. Kết quả cuối 64/64 Edit Mode và 48/48 Play Mode mỗi cấu hình. Chưa đo Player IL2CPP.

- **13/12/2026** — Thêm SceneExample/Reward Playground.unity, RewardPlayground.cs, RewardDial.cs, Tests/Runtime/RewardPlaygroundTests.cs và các meta. Cập nhật tổng quan, .ai/PROGRESS, TASKS và LESSONS. Tạo và dọn ReviewRun1213 gồm project import, công cụ dựng scene, mã chụp ảnh, ảnh tạm, log và XML. Giữ ảnh minh họa ngoài repo trong thư mục visualizations. Kiểm tra ảnh 1320 × 780, bổ sung CanvasRenderer và chỉnh vị trí Indicator. Play Mode cuối qua 49/49, gồm Click, Hold, Auto, đổi tầm, quản lý thưởng, Ads giả lập, túi đầy, khôi phục và reset. Chưa thử trên thiết bị.

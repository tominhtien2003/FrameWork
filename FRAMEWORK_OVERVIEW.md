# Unity FrameWork

Cập nhật ngày 23/12/2026. Đọc phần liên quan khi cần để biết framework có gì, tìm code ở đâu, mở scene nào và tiếp tục phần nào. Các đường dẫn trong bảng module tính từ `My project/Assets/FrameWork`.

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

- **Model Desk AI (29/12/2026):** CLI `Setup.ps1` từ source hoặc `FrameWork-2.11.1-Model3D-Installer.zip` tự cài thêm 4 role project-local và skill `lam-viec-3d-framework` cùng luật Lead → Reuse → 3D Lead nếu thiếu model; giữ 15 role cơ sở và config cũ. Đây là add-on AI của runtime 2.11.1, không đổi runtime Unity; bản ZIP gốc giữ nguyên. Tab AI Agents trong Unity vẫn quản 15 role cơ sở; dùng CLI Setup để lấy bộ 3D. Xem `.agents/skills/lam-viec-3d-framework/references/project-routing.md`.

Đóng Unity của game, chạy Install.cmd và nhập đường dẫn project. Bản 2.10.1 tự cấu hình AI, giữ tùy chỉnh và bộ nhớ cũ. Mở Codex tại gốc game. Các lệnh Import-FrameWork.ps1 bên dưới dùng khi muốn cài thủ công.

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

- [Foundation](My%20project/Assets/FrameWork/Foundation/README.md) có SaveService, profile v2, backup, autosave, nhập dữ liệu cũ chủ động, ICloudProfile, `ISaveContributor`, `SaveContributorHost`, `SaveMigrationPipeline`, `IKeyValueStore` (`PlayerPrefsKeyValueStore`, `MemoryKeyValueStore`), ResourceService, SceneService và ConfigStore. Chưa tự chuyển PlayerPrefs cũ.
- [Features](My%20project/Assets/FrameWork/Features/README.md) có BuffService, WaveSpawner, WalletService, AchievementService. [Integrations](My%20project/Assets/FrameWork/Integrations/README.md) có RewardedAds, WheelAdsBridge, PurchaseService, Analytics và Remote Config. Cần kết nối SDK và backend của game.

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `Bootstrap` | `GameBootstrap` quản lý vòng đời service qua `IGameService.Init`, `StartService`, `Release`. |
| `Contracts` | `ITimeSource` (`UnityTimeSource`, `ManualTimeSource`), `IGameRandom` (`SeededGameRandom`), `IDamageable`/`DamageInfo`, `IInteractable`/`InteractionContext`, `IPoolable`. |
| `GameFlow` | `GameFlowController` và `GameFlowService` điều phối vòng đời màn chơi (`Boot` → `Menu` → `LoadLevel` → `Countdown` → `Playing` → `Pause` → `Win`/`Lose` → `Revive` → `NextLevel`). |
| `Input` | `IInputReader`, `InputProfile` (`Pointer`, `TapDragSwipe`, `Joystick`), `UnityInputReader` (hỗ trợ cả New Input System và Legacy Input) và `ManualInputReader`. |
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
| `Movement` | `MovementController` kết hợp `NavMeshMovement`, `TweenMovement` hoặc `Steering2DMovement`. `Waypoints` có `WaypointRoute`, `RouteFollower` và luồng checkpoint. Pause, Resume và SpeedMultiplier hỗ trợ Tween, NavMesh và 2D. |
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

Skill [unity-game-uiux](Skills/unity-game-uiux/SKILL.md) dùng cho UI/UX Unity. [Installer 2.10.1](FrameWork-2.10.1-Installer.zip) cài vào .agents/skills/unity-game-uiux qua Install.cmd hoặc Setup.ps1. Bộ nhớ [UIUX](My%20project/.ai/UIUX/) thuộc từng game, không chuyển qua ZIP.

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `UI` | `UIManager`, `UIService`, `UIView`, `UIPopup`, `UIButtonCustom`, thông báo và transition fade/scale/slide. |
| `UI/Setup` | `CanvasScalerFitter`, `MobileSafeArea`. |
| `UI/Widgets` | `CurrencyBarWidget` (buffer `char[]` không GC), `LoadingScreenWidget`, `SettingsPopupWidget`. |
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

- [Tra cứu theo mức, đọc source theo API, cache và số đo token](CONTEXT_VERIFICATION.md). Assist mặc định Compact, thêm -Detail Full để dùng dạng đầy đủ. Context.ps1 đọc khai báo C# và Report.ps1 tóm tắt log.

- [AI Skills và Game Loop](FRAMEWORK_HUB.md) trong mã nguồn. Hub quản lý 18 hướng dẫn Unity theo project. Knowledge và Assist dùng chung tối đa ba gợi ý mỗi yêu cầu. Verify và Workflow hỗ trợ LoopRound 1–3.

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

Đọc `.ai/START.md` theo `AGENTS.md` và tra phần liên quan khi cần. Khi sửa một module, đối chiếu code, README của module và `git status`.

### Dọn bản build test

- Xuất bản build chỉ dùng để kiểm tra vào thư mục tạm riêng cho từng lượt.
- Sau khi ghi kết quả kiểm tra, xóa bản build test và các file đầu ra tạm do lượt đó tạo. Dọn cả khi build hoặc test thất bại. Kiểm tra lại thư mục đầu ra trước khi kết thúc lượt.
- Giữ lại bản build người dùng yêu cầu nhận. Giữ scene mẫu và mã nguồn test trong repo.

## Nhật ký thay đổi

- 2026-12-29 | Model Desk | Global skill lam-viec-3d giữ nguyên, bản project-local lam-viec-3d-framework tránh trùng discovery. Hướng dẫn Blender 5.2.6 LTS đã cập nhật cho môi trường local/portable, chỉ dùng API được kiểm tra, giữ helper đo mesh local; không chạy vendor/MCP. ZIP 2.11.1-Model3D giữ nguyên runtime.

- 2026-12-29 | FrameWork Model Desk AI + Survive Your Idea | Thêm 4 role `model3d_*`, skill portable `lam-viec-3d-framework` (checklist, provenance, helper QA local), route ngoài các block FRAMEWORK_ cũ trong AGENTS.md; chỉ CLI AI installer: Initialize-FrameWorkAI.ps1 và kỳ vọng Test-AISetup.ps1, ZIP mới 2.11.1-Model3D, giữ ZIP gốc. SYI thêm bản project-local, AGENTS.md và ghi đường dẫn trong REUSE_MAP + PROGRESS. Lead kiểm asset bằng Reuse trước khi yêu cầu 3D Lead, không bắt buộc gọi skill thủ công. Không sửa Unity runtime/scene/prefab/.meta hoặc game khác; kiểm tra cấu hình tĩnh, không phải model/gameplay QA.

- 23/12/2026 — Rà 33 câu định tuyến. Cập nhật FrameworkKnowledge.cs, Capabilities.txt, KnowledgeHints.txt và đồng bộ My project/.ai/Framework/Knowledge. Thêm kiểm thử KnowledgeTests.cs cho cụm từ đi cùng nhau và tên module dùng làm từ bối cảnh. Cập nhật .ai/TASKS.md, tổng quan và [báo cáo](CONTEXT_VERIFICATION.md). Khớp chính xác 120/120 và 100/100, giữ 46 ca Production. Token Compact giảm từ 11.425 xuống 10.629. Agent 50/50, UnitySkills 34/34, Context 16/16, Edit Mode 35/35 trên bản sao Installer Unity 6000.6.9f1. Mười câu thăm dò khác khớp đúng 7/10, cả 10 đúng module đầu. Chưa kiểm tra Unity 6000.3.29f1. Giữ nguyên runtime, bộ đề và ZIP.

[Lịch sử trước tối ưu context](FRAMEWORK_HISTORY.md)

- 23/12/2026 — Tối ưu context đợt 1 và 2. Thêm .ai/START.md, chuyển nguyên phần nhật ký cũ sang FRAMEWORK_HISTORY.md, sửa AGENTS.md, .ai/CONVENTIONS.md, .ai/TASKS.md, tổng quan và quy tắc Agents/Delegation.txt. Cập nhật Assist.ps1, thêm Context.ps1, Report.ps1 và Tests/ContextTests.ps1 cùng meta, đồng bộ Knowledge. Thêm Test-Context.ps1, Test-ContextHoldout.json, Measure-Context.py và [báo cáo](CONTEXT_VERIFICATION.md). Đo o200k_base giảm 87,9% phần khởi động, 34,8% output mặc định 220 câu và 57,2% mẫu đọc 8 API. Giữ nguyên 220 kế hoạch JSON, 120/120 cũ, 67/100 mới khớp chính xác. Đạt 16 kiểm tra Context, 34 UnitySkills, 33 Edit Mode trên bản sao Installer 6000.6.9f1, import, setup, nâng cấp và cài lặp trên project mẫu. Đối chiếu 954 tệp ngoài Installer không đổi. Không phát hành ZIP, chưa chạy toàn project Unity 6000.3.29f1.

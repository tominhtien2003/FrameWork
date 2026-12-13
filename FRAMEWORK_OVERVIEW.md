# Unity FrameWork

Cập nhật ngày 13/12/2026. Đọc file này khi bắt đầu phiên mới để biết framework có gì, tìm code ở đâu, mở scene nào và tiếp tục phần nào. Các đường dẫn trong bảng module tính từ `My project/Assets/FrameWork`.

## Project và điểm vào

- Unity project nằm ở `My project`, dùng Unity **6000.3.29f1** và URP **17.3.0**. Xem `ProjectSettings/ProjectVersion.txt` và `Packages/manifest.json` trong Unity project.
- PrimeTween 1.4.10 được cài từ tarball trong `My project/LocalPackages`. Manifest dùng đường dẫn tương đối để Unity 6.3 đọc được trên máy khác.
- Runtime chính dùng namespace và assembly `FrameWork`. Assembly tham chiếu PrimeTween, UniTask, TextMeshPro, uGUI và ZString tùy chọn. Các công cụ Editor và một số nhóm test có asmdef riêng.
- [FrameWork Scene](My%20project/Assets/FrameWork/SceneExample/FrameWork%20Scene.unity) là scene mẫu tổng quát. [SampleScene](My%20project/Assets/Scenes/SampleScene.unity) nằm trong thư mục Scenes của project.
- [Game Systems Playground](My%20project/Assets/FrameWork/SceneExample/Game%20Systems%20Playground.unity) dùng GameTime, Stats và Conditions. Mở Play, chọn Sang ngày, Tăng 1 cấp, Đeo giày +5 và Buff +20%. Xem README.md trong từng thư mục.
- [Reward Playground](My%20project/Assets/FrameWork/SceneExample/Reward%20Playground.unity) dùng Inventory, Reward System, DailyLogin, DailyTask, Wheel Lucky và Indicator. Mở scene rồi bấm Play ở Game View ngang. Dùng TMP Essential Resources và Input Manager hoặc Both.
- [Indicator Playground](My%20project/Assets/FrameWork/Indicator/Examples/Indicator%20Playground.unity) là scene thử riêng của Indicator. Mở scene, bấm **Play**, chọn mục trong tab **Game**. Mỗi mục có hướng dẫn, trạng thái chọn target, số lần kích hoạt và **Reset case**.
- [Object Placement Playground](My%20project/Assets/FrameWork/ObjectPlacement/Examples/Object%20Placement%20Playground.unity) thử đặt trên lưới, xoay footprint, biên lưới, ô cấm, chồng lấn, gỡ và reset.

## Mang FrameWork sang project khác

Trên Windows, đóng Unity của project đích rồi chạy từ thư mục gốc repo này:

```powershell
.\Import-FrameWork.ps1 -ProjectPath 'D:\GameUnity\MyGame' -WhatIf
.\Import-FrameWork.ps1 -ProjectPath 'D:\GameUnity\MyGame'
```

- Script dành cho project Unity 2022.3 hoặc Unity 6. Nó chép `Assets/FrameWork` cùng các file `.meta`, thêm package còn thiếu và giữ nguyên mục dependency có sẵn. Nếu project đích đã có FrameWork, script dừng để tránh ghi đè.
- PrimeTween 1.4.10 dùng tarball trong `LocalPackages` của **project đích** khi cần cài mới. UniTask và ZString dùng commit đã khóa của project này và cần Git/mạng nếu Unity chưa cache. uGUI, TMP (riêng trên Unity 2022.3) và Test Framework dùng mặc định theo dòng Unity nếu còn thiếu.
- Mở lại Unity để resolve package. Nếu project chưa có font mặc định của TMP và muốn dùng prefab UI mẫu, import **TMP Essential Resources**. Kiểm tra Console trước khi chạy scene mẫu. Với scene tổng quát, dùng URP nếu muốn hiển thị như repo mẫu.
- Script giữ cấu hình render, input, phiên bản Unity và các define của project đích. Nếu cần backend PrimeTween hoặc UniTask ở các API có điều kiện, bật `PRIME_TWEEN` hoặc `UNITASK` cho build target muốn dùng. Spine vẫn bật riêng theo README của module.

## Nền tảng runtime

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
| `Pool` | `PoolManager`, `MT_PoolManager`, `PoolItem` cho tái sử dụng object. Warmup, ScheduleWarmup, PeakActive và ExhaustionCount. |

## Gameplay và tương tác

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `HFSM` | State machine phân cấp qua `Hfsm`, `HfsmState`. `BotBrain` và `BotTickManager` nối với Unity. EnableHistory bật bộ đệm vòng và cửa sổ Tools/FrameWork/HFSM Monitor. |
| `Movement` | `MovementController` kết hợp `NavMeshMovement` hoặc `TweenMovement`. `Waypoints` có `WaypointRoute`, `RouteFollower` và luồng checkpoint. Pause, Resume và SpeedMultiplier hỗ trợ Tween và NavMesh. |
| `Targeting` | `TargetScanner` tìm mục tiêu gameplay qua `ScanTarget`. TryFindBest hỗ trợ khoảng cách khi hòa điểm, ưu tiên, máu và hàm tùy chỉnh. |
| `ObjectPlacement` | `PlacementGrid` cho lưới XZ/XY, `PlacementBoard` quản lý ô, `PlacementController` điều khiển preview và đặt, `PlacementItem` cấu hình prefab/footprint. Có API reservation để nối pool. PlacementLayout quản lý di chuyển, xóa, 64 bước undo/redo và JSON theo prefab key. Xem [cách dùng](My%20project/Assets/FrameWork/ObjectPlacement/README.md). |
| `Indicator` | `IndicatorManager` chọn target theo range, priority và độ ổn định chuyển mục tiêu. Có line of sight 2D/3D, chọn tay, UI bám điểm neo, click/hold/auto, progress, badge và cập nhật action lúc chạy. Prefab gồm System, Target, Container và Button. Button dùng mẫu 100Mile, icon mặc định, Otomanopee One, hiệu ứng nhấn và progress Hold/Auto. |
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

- Đăng ký `AdRequested` trước khi mở popup. Nếu đăng ký muộn, gọi `RefreshUI()`. Chuyển mã yêu cầu cho callback của SDK và gọi `ResolveAd(id, rewarded)` trên main thread cả khi hủy hoặc lỗi. Chỉ truyền true khi SDK xác nhận thưởng. Đóng popup hủy yêu cầu đang đợi. SDK do game cung cấp.
- Đăng ký đúng một nơi nhận qua một trong hai sự kiện cấp thưởng. `RewardsReady` nhận `ReadOnlySpan<WheelReward>` trong callback. `RewardsClaimed` giữ API cũ và tạo bản sao riêng. Không cấp thưởng qua cả hai. Gọi `RebuildSlots()` sau khi đổi cấu hình khi vòng quay đang rảnh.
- Trong assembly FrameWork, Unity tự định nghĩa `ZSTRING` khi có package `com.cysharp.zstring`. Không thêm thủ công. Khi thiếu package hoặc bật `FRAMEWORK_DISABLE_ZSTRING`, BadgeView dùng Int32.TryFormat và TMP.SetCharArray với mảng 12 ký tự tái sử dụng. Khi import, thêm `-WithoutZString` để bỏ qua cài ZString và chép DLL Unsafe. Package Git khóa ở b9c1d8a8, cần DLL System.Runtime.CompilerServices.Unsafe 6.0.0 từ NuGet trong `Plugins/Unsafe`. Script import bỏ qua DLL khi phát hiện file cùng tên trong Assets hoặc Packages đích.

### Bảo toàn dữ liệu và thưởng

Khi dùng Inventory, đăng ký RewardService.Bind làm handler duy nhất. Gọi Recover sau khi nguồn khởi tạo và khi đã giải phóng chỗ trống. Gọi Dispose trước khi đổi profile. Không cấp tiền qua DataController lần nữa. Phần dưới mô tả hợp đồng nếu tự viết ví.

- Mỗi DailyLoginManager, DailyTaskManager và vòng quay cần SaveKey riêng. Dành cả hậu tố `.pending` và `.sequence` cho giao dịch. Chỉ cấp thưởng qua API manager hoặc popup. Gọi trực tiếp service bỏ qua cơ chế này.
- Đăng ký đúng một callback cấp thưởng đồng bộ. Trước khi gọi, framework lưu kết quả cùng trạng thái đã trừ lượt hoặc sao vào PlayerPrefs rồi gọi Save. Callback trả về bình thường được coi là đã cấp thành công. Nếu có lỗi, callback phải ném exception. Manager chuyển lỗi cho bên gọi, Wheel ghi log. Giao dịch còn chờ chặn lần nhận hoặc quay kế tiếp.
- Trong callback, đọc `Pending.Id` nếu ví cần chống trùng. Sau khi tải lại, kiểm tra `Pending` sau Initialize hoặc RebuildSlots. Nếu có giao dịch, đối soát cặp SaveKey và Id trong ví. Chỉ cấp `Pending.Rewards` nếu chưa cấp, lưu số dư cùng ID, sau đó gọi `Acknowledge(pending.Id)`. Không tự cấp lại khi chưa biết ví đã ghi hay chưa. PlayerPrefs không bảo đảm giao dịch nguyên tử với ví ngoài.
- DailyTaskManager giữ nguyên dữ liệu khi JSON hoặc ngày không hợp lệ và báo lỗi khởi tạo. Khôi phục từ bản lưu hợp lệ trước khi thử lại. Tiến độ thông thường được ghi ở LateUpdate, khi tắt manager và khi pause. Gọi Save nếu cần đọc JSON ngay trong cùng frame.
- PlacementController.TryPlace yêu cầu parent đang hoạt động. Khi dùng parent inactive cho pool, dùng TryReserveCurrent và tự quản lý Release.

## Công cụ Unity Editor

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

**Save/Profile bản tối thiểu.** Tiền, level và cài đặt hiện qua `PrefData`. Daily Login, Daily Task và tutorial cũng đang lưu qua các điểm riêng. Một service lưu profile chung sẽ cho các module mới một chỗ đọc/ghi nhất quán và tạo điểm nối để chuyển dữ liệu cũ về sau.

1. Tạo `SaveService` với API load/save profile, một schema có version và file JSON trong `Application.persistentDataPath`.
2. Làm một scene **Save Playground** để thử sửa dữ liệu, lưu, tải lại, reset và khôi phục từ bản dự phòng khi file chính hỏng.
3. Test ba luồng đầu tiên gồm lưu rồi đọc lại, mở lần đầu chưa có file và file hỏng. Tích hợp các module cũ sau khi chốt cách chuyển dữ liệu PlayerPrefs.

## Dùng cho phiên sau

Mỗi chat mới trong repo này bắt đầu bằng việc đọc toàn bộ file này theo quy ước trong `AGENTS.md`. Khi sửa một module, đối chiếu code, README của module và `git status`.

### Dọn bản build test

- Xuất bản build chỉ dùng để kiểm tra vào thư mục tạm riêng cho từng lượt.
- Sau khi ghi kết quả kiểm tra, xóa bản build test và các file đầu ra tạm do lượt đó tạo. Dọn cả khi build hoặc test thất bại. Kiểm tra lại thư mục đầu ra trước khi kết thúc lượt.
- Giữ lại bản build người dùng yêu cầu nhận. Giữ scene mẫu và mã nguồn test trong repo.

## Nhật ký thay đổi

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

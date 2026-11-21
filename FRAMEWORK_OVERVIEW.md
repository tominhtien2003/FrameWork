# Unity FrameWork

Cập nhật ngày 21/11/2026. Đọc file này khi bắt đầu phiên mới để biết framework có gì, tìm code ở đâu, mở scene nào và tiếp tục phần nào. Các đường dẫn trong bảng module tính từ `My project/Assets/FrameWork`.

## Project và điểm vào

- Unity project nằm ở `My project`, dùng Unity **2022.3.62f2** và URP **14.0.12**. Xem `ProjectSettings/ProjectVersion.txt` và `Packages/manifest.json` trong Unity project.
- Runtime chính dùng namespace và assembly `FrameWork`. Assembly tham chiếu PrimeTween, UniTask, TextMeshPro và uGUI. Các công cụ Editor và một số nhóm test có asmdef riêng.
- [FrameWork Scene](My%20project/Assets/FrameWork/SceneExample/FrameWork%20Scene.unity) là scene mẫu tổng quát. [SampleScene](My%20project/Assets/Scenes/SampleScene.unity) nằm trong thư mục Scenes của project.
- [Indicator Playground](My%20project/Assets/FrameWork/Indicator/Examples/Indicator%20Playground.unity) là scene thử riêng của Indicator. Mở scene, bấm **Play**, chọn mục trong tab **Game**. Mỗi mục có hướng dẫn, trạng thái chọn target, số lần kích hoạt và **Reset case**.
- [Object Placement Playground](My%20project/Assets/FrameWork/ObjectPlacement/Examples/Object%20Placement%20Playground.unity) thử đặt trên lưới, xoay footprint, biên lưới, ô cấm, chồng lấn, gỡ và reset.

## Nền tảng runtime

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `Bootstrap` | `GameBootstrap` quản lý vòng đời service qua `IGameService.Init`, `StartService`, `Release`. |
| `Data` | `DataController`, `PrefData` và `Data.prefab` quản lý tiền, level và cài đặt bằng PlayerPrefs. |
| `Identity` | `RuntimeId` và `IRuntimeEntity` định danh entity lúc chạy. |
| `EventBus` | Event kiểu mạnh qua `IGameEvent`, `EventChannel`, registry và subscription. |
| `Tick` | `TickScheduler`, nhóm tick, `ITickable`, `ITickSystem` và `TickManager.prefab`. |
| `Timing` | `TimerService`, `TimerHandle` và `Cooldown`. Có tài liệu riêng cho timer và cooldown. |
| `Async` | `AsyncWait` và runner cho thao tác chờ bất đồng bộ. |
| `Commands` | `CommandQueue` điều phối lệnh theo hàng đợi. |
| `Pool` | `PoolManager`, `MT_PoolManager`, `PoolItem` cho tái sử dụng object. |

## Gameplay và tương tác

| Thư mục | Đã có và điểm vào |
| --- | --- |
| `HFSM` | State machine phân cấp qua `Hfsm`, `HfsmState`. `BotBrain` và `BotTickManager` nối với Unity. |
| `Movement` | `MovementController` kết hợp `NavMeshMovement` hoặc `TweenMovement`. `Waypoints` có `WaypointRoute`, `RouteFollower` và luồng checkpoint. |
| `Targeting` | `TargetScanner` tìm mục tiêu gameplay qua `ScanTarget`. |
| `ObjectPlacement` | `PlacementGrid` cho lưới XZ/XY, `PlacementBoard` quản lý ô, `PlacementController` điều khiển preview và đặt, `PlacementItem` cấu hình prefab/footprint. Có API reservation để nối pool. Xem [cách dùng](My%20project/Assets/FrameWork/ObjectPlacement/README.md). |
| `Indicator` | `IndicatorManager` chọn target theo range, priority và độ ổn định chuyển mục tiêu. Có line of sight 2D/3D, chọn tay, UI bám điểm neo, click/hold/auto, progress, badge và cập nhật action lúc chạy. Prefab gồm System, Target, Container và Button. |
| `DailyLogin` | Config, service, manager và state cho thưởng đăng nhập hằng ngày. Manager lưu trạng thái qua PlayerPrefs. |
| `Tasks` | Config, định nghĩa, service và manager cho nhiệm vụ hằng ngày. Mỗi bảng có khóa lưu riêng. |
| `Badges` | Catalog và key sinh sẵn, `BadgeService`, state, view, debugger và tích hợp Daily Login/Daily Task. |
| `TutorialConvert` | `TutorialManager`, sequence ScriptableObject, bước tutorial, điều kiện continue/signal, target hub, path, view và lưu hoàn thành qua store. Store mặc định dùng PlayerPrefs. |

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
| `UI/Wheel Lucky` | `PopupWheelLuckySimple`, `LuckyWheelConfig`, slot view, prefab và asset config mẫu. |
| `UI/Tools` | `UITheme`, `UIThemeBinding` và cửa sổ Editor hỗ trợ UI. |
| `Tweening` | `TweenAnimator` với track animation cho Transform/RectTransform và preview trong Editor. |
| `Localization` | `LocalizationManager`, `LocalizationTable`, `LocalizedText` và công cụ Inspector. |
| `AudioManager` | Manager, prefab và handle phát âm thanh. Có tài liệu cách dùng cùng Feedback. |
| `Feedback` | `Feedback`, danh sách entry, VFX và pool VFX. |
| `Haptics`, `Plugins/iOS` | `HapticManager` và cầu nối native `FrameworkHaptics.mm`. |
| `CameraEffects` | Camera shake có handle/runner và `CameraAspectFitter`. |
| `SpineAnimation` | `SpineAnimationBase` cho SkeletonAnimation và SkeletonGraphic. Hỗ trợ khởi tạo, đổi asset, đổi skin, play/stop và callback one-shot. Xem [cách bật module](My%20project/Assets/FrameWork/SpineAnimation/README.md). |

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
| `Tools/GameDebugger` | Debug overlay lúc chạy, API `GameDebug`, provider và cửa sổ Editor. |
| `Tools/Animation` | `BoneBinder` và `TPoseResetter`. |

## Trạng thái xác minh

- Repo có source test cho AllocationReport, Animation, AssetAndPivot, GameDebugger, QuickActions, ReferenceFinder, SceneDiagnostics và smoke test công cụ chung. Mở **Window > General > Test Runner** trong Unity để chạy các test hiện có.
- Máy hiện có báo cáo XML từ các lần chạy trước ở gốc workspace, gồm Indicator Upgrade, Waypoints, Badge và HFSM. Dùng các báo cáo đó làm lịch sử. Muốn xác nhận checkout hiện tại thì chạy lại test.
- **Indicator Playground** có trong working tree khi viết file này. Script đã biên dịch bằng compiler của Unity và các file ID trong scene đã được kiểm tra. Play Mode của scene mới còn chờ xác nhận vì Unity batch gặp lỗi kết nối Licensing Client.
- **Object Placement** đã biên dịch runtime, scene script và hai test Edit Mode bằng compiler của Unity. Kiểm tra lõi bên ngoài Unity cho kết quả 0 byte managed trong 100.000 vòng kiểm tra, giữ và giải phóng ô sau warm-up. Unity batch dừng ở Licensing Client nên còn chờ chạy Test Runner, Play Mode và đo GC của preview trong Unity.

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

- **21/11/2026** — Thêm Indicator Playground với sáu nhóm test, script điều khiển và hướng dẫn trong README Indicator. Đã biên dịch script và kiểm tra tham chiếu scene. Play Mode còn chờ xác nhận.
- **21/11/2026** — Tạo file tổng quan framework, bổ sung nhật ký và thêm `AGENTS.md` để duy trì nhật ký qua các phiên.
- **21/11/2026** — Cập nhật `AGENTS.md` và phần hướng dẫn phiên sau để yêu cầu đọc toàn bộ file tổng quan ngay khi bắt đầu mỗi chat mới trong repo.
- **21/11/2026** — Thêm `SpineAnimationBase`, assembly tùy chọn `FrameWork.SpineAnimation` và README bật module. Đối chiếu API với mã nguồn spine-unity 4.2. Project chưa import Spine Runtime nên còn chờ xác nhận trong Play Mode.
- **21/11/2026** — Bọc `SpineAnimationBase.cs` và các import Spine bằng `#if FRAMEWORK_SPINE` theo mẫu `PRIME_TWEEN`. Cập nhật README Spine và kiểm tra define khớp với asmdef.
- **21/11/2026** — Thêm module Object Placement, scene Playground, README và hai test cho biên, ô cấm, chồng lấn và reservation cũ. Đã biên dịch toàn bộ C# và đo 0 byte managed cho lõi board qua 100.000 vòng. Play Mode, Unity Test Runner và profiling preview còn chờ Licensing Client.
- **21/11/2026** — Thêm Tooltip Inspector và comment tiếng Việt cho Object Placement. Giải thích gốc và trục lưới, pivot, footprint, vòng đời giữ ô và cách preview tái sử dụng dữ liệu.
- **21/11/2026** — Thêm quy ước dọn bản build test và file đầu ra tạm trước khi kết thúc lượt.

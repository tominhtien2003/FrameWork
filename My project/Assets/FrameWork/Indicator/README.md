# FrameWork Indicator

Module tương tác theo khoảng cách, được tách từ mẫu `0_Game/NewIndicatorSystem`.
Module hỗ trợ nhiều action trên một target, click, giữ để kích hoạt, tự kích hoạt,
progress fill, hiệu ứng nhấn, badge và ẩn sau khi thực hiện. UI bám điểm neo trong
world và ẩn khi điểm neo ra ngoài màn hình hoặc nằm phía sau camera.

Module chỉ cần uGUI và TextMeshPro. Không cần code trong `0_Game`, Cysharp,
Visual Scripting, PrimeTween, AudioManager hoặc một singleton của game.

## Thử nhanh

Mở `Examples/Indicator Playground.unity` trong Unity, bấm **Play** và chọn
tình huống trong cửa sổ **Game**. Mỗi mục có hướng dẫn và hiển thị target đang
được chọn, số lần kích hoạt và action gần nhất. Bấm **Reset case** để thử lại.

- **Click / Hold / Auto**: thử nhấn, giữ đủ thời gian, nhả sớm, chạy tự động,
  `Hide On Activate` và `Reopen()`.
- **Runtime actions**: đổi text, icon và badge, bật/tắt action hoặc target,
  thêm/xóa action và gọi `TryActivate()` từ code.
- **Range / Priority**: kéo Observer qua hai target để thử khoảng cách, priority
  và độ ổn định khi đổi target.
- **Line of sight 3D / 2D**: bật vật cản và chuyển giữa collider thường và trigger.
- **Manual / Camera**: thử `Display()`, `Hide()`, trở lại chọn tự động và đưa
  target ra khỏi khung hình hoặc ra sau camera.

Các prefab hoàn chỉnh nằm trong `Prefabs`:

| Prefab | Cách dùng |
| --- | --- |
| `IndicatorSystem` | Manager, Canvas và Container đã nối sẵn |
| `IndicatorTarget` | Một target có action mặc định và điểm neo cao 1.5 đơn vị |
| `IndicatorContainer` | View riêng để dùng với Canvas có sẵn của game |
| `IndicatorButton` | Giao diện nút dùng chung, có label TMP, icon, badge và hai progress fill |

1. Kéo IndicatorSystem.prefab vào scene và thêm EventSystem phù hợp với Input System đang sử dụng.
2. Gán `Observer` trên `IndicatorManager` bằng transform nhân vật.
   Gán `World Camera`, hoặc dùng camera mang tag `MainCamera`.
3. Kéo `IndicatorTarget.prefab` vào scene, đặt gần nhân vật hoặc làm con của đối
   tượng cần tương tác. Chỉnh `Anchor`, `Range`, `Display Text` và `On Activated`.
4. Play để thử. `Is Hold` bật thao tác giữ; `Auto Play` bật tự kích hoạt sau thời gian đặt.

Chỉ thêm một system cho luồng tương tác này. Không cần thêm camera hoặc nhân vật mẫu.

Prefab đã có CanvasScaler theo độ phân giải tham chiếu 1920×1080. Sửa
`IndicatorButton.prefab` để thay màu sắc, font và bố cục chung cho mọi target.
`IndicatorSystem` dùng container lồng; container tham chiếu button asset nên không
cần nối lại từng nút trong mỗi scene.
Label dùng TextMeshProUGUI với Otomanopee One SDF và Auto Size. Thêm font fallback cho ngôn ngữ thiếu glyph.
Nút mẫu dùng icon bàn tay khi action không có icon. Khi nhấn, Visuals phóng tới 1,2 lần trong 0,2 giây.
Hold dùng vòng tròn quanh icon, Auto dùng nền nút. Nhả sớm làm vòng Hold trở về 0 trong 0,5 giây.
Các hiệu ứng dùng PrimeTween. Sau khi import vào project khác, cần TMP Essential Resources cho shader font.

## Setup nhanh và lựa chọn ổn định

- **Priority** trên target: số lớn hơn được ưu tiên trước, nhưng vẫn phải trong Range và khả dụng.
- **Switch Distance Advantage**: target cùng Priority cần gần hơn ít nhất khoảng này để giành selection. Mặc định `0.25` đơn vị world.
- **Target Switch Delay**: ứng viên cùng Priority cần duy trì lợi thế đủ lâu mới được chọn. Mặc định `0.15` giây, dùng thời gian unscaled. Target hiện tại không hợp lệ hoặc target mới có Priority cao hơn sẽ chuyển ngay.
- Đặt cả hai giá trị trên về `0` nếu muốn cách chọn gần nhất tức thời như trước.

## Kiểm tra vật cản tùy chọn

**Require Line Of Sight** trên manager mặc định tắt. Khi bật, target bị vật cản che không được chọn tự động; view đang hiển thị cũng bị ẩn nếu tia bị chặn.

- Tia đi từ **Sight Origin** tới **WorldPosition** của target. Để trống Sight Origin thì dùng Observer; **Sight Offset** là offset theo trục World, có thể nâng điểm xuất phát lên ngang ngực.
- **Use Physics 2D** dùng Collider2D; tắt để dùng collider 3D.
- **Obstacle Layers** chỉ gồm layer thực sự có thể che tương tác, ví dụ tường và môi trường. Trigger không chặn tia.
- **Ignore Observer Root** bỏ qua collider của nhân vật và các object con. Để trống thì dùng Observer; nếu Observer là một bone/điểm neo con, nên gán root nhân vật tại đây.
- Collider thuộc target hoặc ancestor chứa target cũng được bỏ qua, trừ trường hợp ancestor chung chứa cả observer để tránh bỏ qua collider của toàn khu vực.
- Bộ đệm tia có tối đa 64 hit. Khi đầy, tool ưu tiên coi là bị che để tránh bỏ sót vật cản; thu hẹp Obstacle Layers trong scene có quá nhiều collider.

Line of sight điều khiển lựa chọn và hiển thị UI, không thay thế điều kiện gameplay trong `IndicatorAction.TryActivate()` khi game gọi trực tiếp API. Sau khi di chuyển collider bằng Transform trong test/code cần đồng bộ physics đúng thời điểm của game.

Container cache Canvas cha và làm mới cache khi đổi parent/cấu trúc Canvas; không tìm lại Canvas theo hierarchy ở mỗi frame hiển thị.

## Cấu trúc

| Component | Trách nhiệm |
| --- | --- |
| `IndicatorAction` | Text, icon, mode tương tác, điều kiện và callback hành động |
| `IndicatorTarget` | Điểm neo, bán kính, danh sách action và đăng ký vòng đời |
| `IndicatorManager` | Chọn target theo priority và khoảng cách, cập nhật vị trí UI |
| `IndicatorContainerView` | Tạo và tái sử dụng đủ button cho các action của target |
| `IndicatorButtonView` | Hiển thị dữ liệu, nhận click/hold, cập nhật progress |

## Setup trong game

1. Tạo `IndicatorManager`. Gán `Observer` là transform nhân vật hoặc một điểm
   dùng để đo khoảng cách. Gán `World Camera` là camera đang nhìn world.
2. Tạo `IndicatorContainerView` dưới Canvas **Screen Space - Overlay** hoặc
   **Screen Space - Camera**. Với Camera mode, phải gán camera cho Canvas.
3. Gán CanvasGroup, Content và Button Prefab của container. Gán container vào
   trường `View` của manager.
4. Trên prefab button, gán label TMP và các Image cần dùng. Hold/Auto Fill phải
   dùng Image Type **Filled**. Badge, icon và các progress Image là tùy chọn.
   Scene cần EventSystem và Canvas cần GraphicRaycaster để nhận thao tác.
5. Trên đối tượng world, thêm một hoặc nhiều `IndicatorAction` và một
   `IndicatorTarget`. Gán action vào danh sách của target hoặc dùng nút
   **Collect Actions** để lấy các action trên cùng GameObject.
6. Đặt `Range` theo đơn vị world, ví dụ `3` là bán kính ba đơn vị. `Anchor` và
   `World Offset` chỉ thay đổi vị trí hiển thị, không đổi tâm đo khoảng cách.
7. Nối sự kiện **On Activated** của action tới hàm game cần gọi.

Tất cả các target bật `Auto Register` tự đăng ký, kể cả khi xuất hiện trước manager.
Target bị disable hoặc destroy sẽ được loại khỏi lựa chọn. Module dùng một
manager và một view cho một luồng tương tác; không dùng chung một view giữa các manager.

## API và mở rộng

```csharp
using FrameWork;

// Đổi UI khi dữ liệu game thay đổi.
action.SetText("Open chest");
action.SetAvailable(hasKey);
action.Activated += HandleActivation;

// Gọi tương tác từ input riêng nếu cần.
action.TryActivate();

// Hiển thị target chỉ định thay vì chọn theo khoảng cách.
manager.Display(target);
manager.Hide();
manager.EnableAutomaticSelection();
```

Hủy đăng ký các event C# khi component của game ngừng sử dụng chúng.
`IndicatorAction.EvaluateAvailability()` là điểm mở rộng cho luật riêng.
`IndicatorTarget.CanInteract(observer)` là điểm mở rộng cho điều kiện của target.
`IndicatorManager.FindNearestTarget()` và `UpdateDisplay()` có thể override cho
cách chọn mục tiêu hoặc cách hiển thị khác.

Một action giữ hoặc tự động chỉ chạy khi UI đang hiển thị và action còn khả dụng.
Ẩn UI, đổi target hoặc nhả/thoát nút giữ sẽ hủy tiến độ liên quan.
`Hide On Activate` ẩn target đến khi target mất lựa chọn hoặc được gọi `Reopen()`.
Để thêm/xóa action lúc chạy, dùng `target.AddAction()` / `RemoveAction()`.
Gọi `target.Refresh()` sau khi tự thay đổi cấu trúc dữ liệu qua code mở rộng.

## Chuyển từ mẫu cũ

| Mẫu cũ | Base mới |
| --- | --- |
| `QU_InteractAction` | `IndicatorAction` |
| `QU_EventInteract` + `EventInteractDisableAddon` | `IndicatorTarget` |
| `QU_IndicatorController` + `QU_IndicatorProximity` + `QU_IndicatorScreenSpaceDisplay` | `IndicatorManager` |
| `QU_IndicatorContainer` | `IndicatorContainerView` |
| `QU_ButtonIndicator` | `IndicatorButtonView` |
| `ICanInteract` | Override `CanInteract` hoặc `EvaluateAvailability` |
| `ClickAction` | `On Activated` trong Inspector hoặc event `Activated` |
| `m_refresher.RefreshInfo` | `SetText`, `SetIcon`, `SetBadge`, `Refresh` |

Các prefab cũ vẫn tham chiếu script `QU_*`; chúng không tự đổi thành component mới.
Dùng các prefab đi kèm làm mẫu setup, hoặc tạo prefab mới rồi nối lại action/camera/observer.
Nếu giá trị `m_range` cũ được tinh chỉnh theo code cũ, chuyển sang
`Range = sqrt(m_range)`: code cũ so sánh khoảng cách bình phương với `m_range`.

Logic quảng cáo và bộ đếm quảng cáo thuộc game. Nối SDK qua action riêng và chỉ
trao thưởng khi nhận callback thành công; badge của module không tự chạy quảng cáo.
Mũi tên ghim cạnh màn hình không nằm trong phiên bản này; code tương ứng trong
mẫu cũ nằm sau `return` và chưa hoạt động.

Sau khi đã thử scene/prefab mới, có thể xóa `Assets/0_Game/NewIndicatorSystem`.
Module trong FrameWork không tham chiếu folder đó. Không xóa toàn bộ `0_Game`
nếu trong đó còn tài nguyên khác của project.

## Đóng gói và kiểm tra

Khi mang cả FrameWork sang project khác trên Windows, dùng `Import-FrameWork.ps1`
ở gốc repo theo hướng dẫn trong `FRAMEWORK_OVERVIEW.md`. Script thêm dependency
còn thiếu và đặt tarball PrimeTween ngoài thư mục `Assets` của project đích.

Export nguyên `Assets/FrameWork/Indicator` để giữ Runtime, UI và prefab.
Runtime FrameWork dùng chung `Assets/FrameWork/FrameWork.asmdef`, gồm cả `[FrameWork.Button]`.
Inspector dùng `Assets/FrameWork/Editor/FrameWork.Editor.asmdef`, chỉ biên dịch cho Editor.
Khi export, mang theo toàn bộ FrameWork và các dependency PrimeTween, TextMeshPro, uGUI.
Script game không có `.asmdef` riêng có thể dùng `[FrameWork.Button]` để tránh trùng tên attribute của thư viện khác.
Inspector vẽ nút là fallback: nếu có custom editor thông thường phù hợp, Unity ưu tiên editor đó; muốn giữ nút thì cần tích hợp phần vẽ nút vào editor riêng.
Assembly riêng của game cần thêm reference `FrameWork`.
Project nhận cần có uGUI, TextMeshPro và **TMP Essential Resources**. Import tài
nguyên TMP một lần qua **Window > TextMeshPro > Import TMP Essential Resources**
nếu project chưa có. Nếu dự án đích dùng font khác, đổi Font Asset trên label của
`IndicatorButton`.

## GC và hiệu năng

Prefab tạo sẵn một nút mặc định. Đặt **Prewarm Buttons** bằng số action tối đa
trên một target, hoặc gọi `view.Prewarm(count)` trong loading. Các nút được dùng
lại khi đổi target. Raycast chỉ cấp phát bộ đệm cho loại physics thực sự dùng.
TMP vẫn có thể cấp phát khi lần đầu gặp đoạn text dài hoặc glyph từ font fallback.

## Giữ lặp và hồi chiêu

Bật Is Hold, đặt Hold Duration cho lượt đầu và Repeat Interval cho các lượt sau.
Ví dụ chặt cây dùng Hold Duration 0,5 giây, tắt Auto Play và Hide On Activate,
gọi `action.SetHoldRepeat(true, 0.5f)` và `action.SetCooldown(0.3f)`.
Repeat mặc định tắt, Cooldown mặc định 0. Hide On Activate dừng sau lần thành công đầu.

Mỗi chu kỳ phát sự kiện C# `HoldStarted`, `HoldProgress(action, fraction)` từ 0 đến 1,
rồi `HoldCompleted` sau khi kích hoạt thành công hoặc `HoldCanceled` khi bị ngắt.
Ba sự kiện ngoài Progress nhận một IndicatorAction. Dùng Activated cho gameplay để tránh xử lý hai lần.
Progress có thể đạt 1 khi vẫn chờ hồi. Lúc đó thanh giữ hiển thị tiến độ hồi.
Lượt sau chờ cả interval và cooldown, tối đa một lượt mỗi frame. Nhả, kéo ra ngoài,
mất focus, đổi binding hoặc mất điều kiện sẽ ngắt giữ.

Cooldown thuộc action, áp dụng cho TryActivate, Click, Hold và Auto. Auto vẫn chỉ chạy một lần
mỗi lần hiển thị. IsAvailable giữ target trong lúc hồi. Dùng CanActivate, IsCoolingDown và
CooldownRemaining cho UI riêng. SetCooldown(0) xóa hồi. Cooldown dùng thời gian game,
bật Unscaled Cooldown để chạy khi pause. Hold và Auto theo Use Unscaled Time của view.
Ẩn view khi mở menu pause để ngắt giữ.

Xem [ArrowIndicator](../ArrowIndicator/README.md) để đánh dấu nhiều mục tiêu ngoài màn hình.

## Đo hiệu năng

Trong bản Full, chạy IndicatorPerformanceTests.IndicatorScan ở Play Mode để đo FindNearestTarget
với 128 và 512 target, không bật line of sight. Benchmark bỏ qua Selection Interval và đo từng lượt quét.
Transform được lưu khi Register. Manager vẫn chụp danh sách trước khi gọi luật tương tác để thay đổi
đăng ký trong callback có hiệu lực từ lượt quét sau.

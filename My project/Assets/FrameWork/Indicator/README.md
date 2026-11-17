# FrameWork Indicator

Module tương tác theo khoảng cách, được tách từ mẫu `0_Game/NewIndicatorSystem`.
Module hỗ trợ nhiều action trên một target, click, giữ để kích hoạt, tự kích hoạt,
progress fill, hiệu ứng nhấn, badge và ẩn sau khi thực hiện. UI bám điểm neo trong
world và ẩn khi điểm neo ra ngoài màn hình hoặc nằm phía sau camera.

Module chỉ cần uGUI và TextMeshPro. Không cần code trong `0_Game`, Cysharp,
Visual Scripting, PrimeTween, AudioManager hoặc một singleton của game.

## Thử nhanh

Các prefab hoàn chỉnh nằm trong `Prefabs`:

| Prefab | Cách dùng |
| --- | --- |
| `IndicatorSystem` | Manager, Canvas và Container đã nối sẵn |
| `IndicatorTarget` | Một target có action mặc định và điểm neo cao 1.5 đơn vị |
| `IndicatorContainer` | View riêng để dùng với Canvas có sẵn của game |
| `IndicatorButton` | Giao diện nút dùng chung, có font, icon, badge và hai progress fill |

1. Kéo IndicatorSystem.prefab vào scene và thêm EventSystem phù hợp với Input System đang sử dụng.
2. Gán `Observer` trên `IndicatorManager` bằng transform nhân vật.
   Gán `World Camera`, hoặc dùng camera mang tag `MainCamera`.
3. Kéo `IndicatorTarget.prefab` vào scene, đặt gần nhân vật hoặc làm con của đối
   tượng cần tương tác. Chỉnh `Anchor`, `Range`, `Display Text` và `On Activated`.
4. Play để thử. `Is Hold` bật thao tác giữ; `Auto Play` bật tự kích hoạt sau thời gian đặt.

Có thể kéo `IndicatorSystem.prefab` vào scene trực tiếp. Khi dùng cách này, scene
cần có EventSystem phù hợp với Input System đang sử dụng.
Chỉ thêm một system cho luồng tương tác này. Không cần thêm camera hoặc nhân vật mẫu.

Prefab đã có CanvasScaler theo độ phân giải tham chiếu 1920×1080. Sửa
`IndicatorButton.prefab` để thay màu sắc, font và bố cục chung cho mọi target.
`IndicatorSystem` dùng container lồng; container tham chiếu button asset nên không
cần nối lại từng nút trong mỗi scene.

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
| `IndicatorManager` | Chọn target gần observer nhất, cập nhật vị trí UI |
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
   `IndicatorTarget`. Gán action vào danh sách của target hoặc dùng context menu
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

Export nguyên `Assets/FrameWork/Indicator` để giữ Runtime, UI và prefab.
Runtime FrameWork dùng chung `Assets/FrameWork/FrameWork.asmdef`, gồm cả `[FrameWork.Button]`.
Inspector dùng `Assets/FrameWork/Editor/FrameWork.Editor.asmdef`, chỉ biên dịch cho Editor.
Khi export, mang theo toàn bộ FrameWork và các dependency PrimeTween, TextMeshPro, uGUI.
Script game không có `.asmdef` riêng có thể dùng `[FrameWork.Button]` để tránh trùng tên attribute của thư viện khác.
Inspector vẽ nút là fallback: nếu có custom editor thông thường phù hợp, Unity ưu tiên editor đó; muốn giữ nút thì cần tích hợp phần vẽ nút vào editor riêng.
Assembly riêng của game cần thêm reference `FrameWork`.
Giữ cả `Prefabs` và `Resources` để mang theo font, atlas, material, shader và license.
Project nhận cần có uGUI, TextMeshPro và **TMP Essential Resources**. Import tài
nguyên TMP một lần qua **Window > TextMeshPro > Import TMP Essential Resources**
nếu project chưa có. Font riêng của prefab không thay thế thiết lập TMP toàn project.
Module không đóng gói một `TMP Settings.asset` toàn cục để tránh đè cấu hình game.
Test và công cụ kiểm chứng được giữ trong project cô lập, không đóng gói vào player của game.
50/50 test đã qua, gồm đăng ký, chọn target, vòng đời action, prefab, raycast, click, hold và rebind lồng nhau.

## GC và hiệu năng

Đổi target và refresh UI đã được đo lại bằng Unity GC.Alloc trong Windows Mono Player.
Sau warmup, không ghi nhận allocation ở 9 tình huống đã kiểm tra, gồm 10.000 target
và đổi target khi có subscriber gameplay. Xem [PERFORMANCE.md](PERFORMANCE.md) để biết
số liệu trước/sau, phương pháp đo, đối chứng và giới hạn áp dụng.

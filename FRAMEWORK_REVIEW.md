# Rà soát Unity FrameWork ngày 13/12/2026

Rà soát tĩnh theo nhóm module trên working tree. Đường dẫn tính từ My project/Assets/FrameWork, riêng script import ở gốc repo. Theo AGENTS.md, mặc định loại EventBus, Base UI, Tick và TutorialConvert. Lần rà soát ban đầu chưa chạy Unity. Các tình huống dưới đây là ca kiểm thử đề xuất.

## Đánh giá nâng cấp ngày 13/12/2026

Thang tự đánh giá theo phạm vi yêu cầu. Mỗi nhóm có 3 điểm cho chức năng, 2 cho kiểm soát lỗi hoặc vòng đời, 2 cho test tự động, 1 cho import trên hai cấu hình và 1 cho hướng dẫn API. Điểm cuối dành cho xác minh trong game đích hoặc trên thiết bị. Đây là tiêu chí nội bộ, chưa có số đo chất lượng từ người chơi.

| Module | Điểm | Bằng chứng kiểm tra và giới hạn |
| --- | --- | --- |
| Inventory | 9/10 | Stack, slot, tải lại, từ chối số dư sai, tràn int, JSON hỏng và instance cũ. Chưa thử lỗi ổ đĩa. |
| Reward System | 9/10 | Batch thiếu chỗ, retry, ID trùng, payload khác, hai nguồn, Bind và Dispose, ngắt ví giữa lượt. Chưa kiểm tra kill tiến trình với SDK Ads. |
| Movement | 9/10 | Pause, Resume, đổi tốc độ, tháo và gắn lại Tween, NavMesh tạo khi chạy và Stop. Chưa thử OffMeshLink. |
| HFSM | 9/10 | Lịch sử giới hạn, chuyển bị từ chối, menu và repaint khi bật tắt ghi lịch sử. Chưa đo nhiều bot cùng theo dõi. |
| Targeting | 9/10 | Máu, ưu tiên, điểm tùy chỉnh, NaN và target bị vô hiệu. Chưa đo scene đông collider. |
| ObjectPlacement | 9/10 | Xoay, di chuyển, gỡ, Undo/Redo, nạp lại, JSON thiếu trường và reservation ngoài. Chi phí sao chép board cần đo ở map lớn. |
| Feedback | 9/10 | Preset dùng chung, Stop độc lập, thứ tự event và tạo Inspector. Chưa đối chiếu hình ảnh, âm thanh trên thiết bị. |
| Localization | 9/10 | CSV đa dòng, dấu nháy, sai số cột, trùng key, Undo. Cần kiểm tra glyph và layout bằng font thực tế. |
| Pool | 9/10 | Warmup theo đợt, giới hạn mỗi tick, bộ đếm, trả trong callback, 0 B managed trong test burst sau warm-up. Chưa đo prefab game đích. |

Unity 6000.3.29f1 qua 64 Edit Mode và 48 Play Mode có ZString. Cùng 48 Play Mode qua trên bản không có ZString. Không bỏ qua test. Tổng Edit Mode thay đổi do xóa 8 test GameDebugger và thêm 9 test Editor. So khớp 216 file C# và asmdef trên mỗi bản. Xóa module GameDebugger theo yêu cầu, không chấm điểm module đã xóa.

## Kết quả sau sửa ngày 13/12/2026

Các mục P1, P2 và hiệu năng bên dưới mô tả hiện trạng trước sửa. Đã sửa các nhóm này trong runtime và script import. Hướng dẫn đối soát thưởng nằm trong [tổng quan](FRAMEWORK_OVERVIEW.md#bảo-toàn-dữ-liệu-và-thưởng).

- Unity 6000.3.29f1, hai project import tạm có TMP Essential Resources. Đối chiếu SHA-256 của 194 file C# trên mỗi bản, đều khớp workspace. Edit Mode 63/63 với ZString. Play Mode 30/30 có ZString và 30/30 không có ZString. Không bỏ qua test. Đã kiểm tra define trong FrameWork.rsp.
- Data đọc PrefData trước Awake. DailyTask giữ nguyên JSON lỗi và từ chối khởi tạo, chặn manager trùng khóa. DailyLogin, Tasks và Wheel lưu giao dịch chờ, kiểm tra một bên cấp thưởng và chặn giao dịch tiếp theo khi còn Pending. Cần ví game đối soát trước khi Acknowledge. Chưa thử mất điện, SDK thật hay lỗi ghi đĩa.
- Pool ghi nhớ vị trí ứng viên thay vì stack để giữ ưu tiên slot thấp. Object active bị hủy ngoài pool có thể được phát hiện muộn khi còn slot rảnh. TryGet trả false nếu OnGet tự trả object. Feedback dùng chỉ số đọc, DailyTask gom ghi cuối frame, Indicator chỉ tái dùng LOS trong cùng lần cập nhật ổn định, Targeting đọc Rigidbody khi thiếu marker và component. Async dùng phần tử cuối thay chỗ trống trên backend Task. Camera giữ projection khi đầu vào không đổi.
- Bot chờ manager xuất hiện, Placement chặn parent inactive. Import chuẩn bị file tạm và thay manifest cuối cùng. Đã thử WhatIf, khóa manifest để buộc lỗi thay file, kiểm tra hoàn tác và nhập lại thành công.
- Benchmark Editor sau warm-up. Mỗi ô thời gian là tổng 20 đợt TryGet, IsActive và ReturnAll với ItemWheelLuckyView. So sánh PoolManager từ HEAD và bản sửa trên cùng project có ZString. Đây là số đo từng lượt, có dao động giữa các lần chạy.

| Object mỗi đợt | Trước (ms) | Sau (ms) | Managed trước và sau |
| --- | ---: | ---: | ---: |
| 32 | 0,883 | 0,833 | 0 B |
| 256 | 10,558 | 6,828 | 0 B |
| 1.000 | 90,391 | 25,715 | 0 B |

DailyTaskManager qua 1.000 lần AddProgress cùng frame sau warm-up với 0 B managed trong vòng lặp. Test xác nhận JSON cập nhật cuối frame và khi disable. Chi phí serialize nằm ngoài vòng đo. Chưa đo CPU riêng từng module còn lại. Windows chỉ có Mono, ADB không có thiết bị. Cần đo IL2CPP trên thiết bị đích.

## P1 — Bảo toàn dữ liệu và thưởng

| Điểm kiểm tra | Hậu quả và cách tái hiện | Sửa và xác minh |
| --- | --- | --- |
| Data/DataController.cs dòng 13–19, 108–118 | Trong phiên mới, trước Awake, cache tiền bằng 0. Nếu đã lưu 100, gọi UserMoney += 5 sẽ ghi 5. | Nạp cache trước lần đọc đầu, kiểm tra cả level và setting. Test phải giữ 105 sau khi tải lại. |
| Tasks/DailyTaskManager.cs dòng 74–83 | JSON làm FromJson ném ArgumentException sẽ bị thay bằng bảng mới ngay khi Save chạy. | Giữ bản gốc, thử bản dự phòng hợp lệ và chặn nhận thưởng khi chưa phục hồi. Kiểm tra sau hai lần mở lại. |
| DailyLogin/DailyLoginManager.cs dòng 62–64, 83 và Tasks/DailyTaskManager.cs dòng 101–103, 120–122, 139–140 | Trạng thái đổi trước khi giao thưởng. Listener Changed ném lỗi có thể chặn giao thưởng. Callback cấp thưởng lỗi sau Save có thể làm mất lượt nhận hoặc sao. | Tách thông báo UI khỏi cấp thưởng. Lưu trạng thái cùng giao dịch chờ, dùng ID để bên nhận bỏ qua giao dịch đã cấp. Thử lỗi trước và sau khi cộng tiền, tải lại và xác nhận chỉ cộng một lần. |
| UI/Wheel Lucky/PopupWheelLuckySimple.cs dòng 66, 227–229, 268–280 và LuckyWheelService.cs dòng 80–84 | Trừ lượt miễn phí trước animation. Không có handler vẫn quay được. Hai API cùng cấp tiền sẽ cộng hai lần. Dừng tiến trình trước khi giao thưởng có thể mất lượt. | Với vòng có thưởng, dùng một nơi cấp duy nhất. Kiểm tra trước khi trừ lượt và khi Ads trả kết quả. Lưu kết quả chờ để phục hồi. Thử 0/1/2 API và dừng giữa lượt. OnDisable đã gọi CompleteSpin nên cần thử riêng trường hợp dừng đột ngột. |

## P2 — Vòng đời và tích hợp

- HFSM/Unity/BotBrain.cs dòng 69–80 và BotTickManager.cs dòng 28–38. Nếu bot bật trước manager mặc định, bot chỉ cảnh báo và ngừng đăng ký. Thử load scene additive rồi kiểm tra OnThink. Cho bot đang chờ đăng ký khi Default xuất hiện.
- ObjectPlacement/PlacementController.cs dòng 108–110 và PlacementObject.cs dòng 21. Thử hủy parent inactive trước lần bật đầu của object rồi đặt lại cùng ô. Nếu reservation không được trả, chặn parent inactive hoặc cho grid quản lý việc thu hồi.
- Import-FrameWork.ps1 dòng 106–123. Manifest được ghi trước khi chép xong assets. Lỗi sao chép có thể để lại thư mục khiến lần sau bị chặn. Chuẩn bị bản sao tạm, khôi phục manifest và dọn đúng file vừa tạo nếu lỗi. Thử ngắt sao chép và chạy lại.

## Hiệu năng cần đo

Các số dưới đây tính từ vòng lặp, chưa thể quy đổi ra mili giây. Đo CPU và GC sau warm-up trên cùng thiết bị, cùng backend, so sánh trước và sau.

1. Pool/PoolManager.cs dòng 193–223. Lấy liên tiếp 1.000 object từ pool rảnh đủ chỗ cần xét 500.500 slot vì mỗi lần bắt đầu từ 0. Thử stack chỉ số rảnh với 32, 256 và 1.000 object. Giữ hành vi ReuseOldest, Destroy ngoài pool và trả object trong callback.
2. Tasks/DailyTaskService.cs dòng 165–173 và DailyTaskManager.cs dòng 137–147. Changed gọi ToJson và SetString. Đo cả manager khi tăng tiến độ liên tục. Phép đo service riêng không bao phủ bước này. Chỉ gom ghi nếu chấp nhận mất phần tiến độ chưa lưu, luôn lưu khi nhận thưởng hoặc pause.
3. Feedback/Feedback.cs dòng 90–91, 135–138. Với 100 entry cùng Delay, RemoveAt(0) dịch tổng cộng 4.950 tham chiếu. Dùng chỉ số đọc, kiểm tra PendingCount, thứ tự và Stop/Restart từ callback.
4. Indicator/Runtime/IndicatorManager.cs dòng 116, 269. Khi bật LOS, frame quét có thể kiểm tra cùng target hai lần. Đếm raycast trước khi tái dùng kết quả. Làm mới nếu callback thay đổi mục tiêu hoặc vật cản.
5. Targeting/TargetScanner.cs dòng 265–290. Chỉ đọc attachedRigidbody khi không có marker hoặc component thay thế. Đo 32 và 128 collider cả 2D và 3D, kiểm tra khi đầy buffer.
6. Async/AsyncWait.cs dòng 213–248. Backend không UNITASK dịch phần đuôi danh sách khi xóa yêu cầu đã xong. Thử nhiều yêu cầu ngắn xen kẽ yêu cầu dài trước khi đổi cấu trúc. CameraEffects/CameraAspectFitter.cs dòng 32, 65–70 tính và ghi projection mỗi frame. Chỉ bỏ qua khi đầu vào và projection hiện tại đều chưa đổi.

## Phần còn lại

Chưa có bằng chứng đủ mạnh để ưu tiên refactor các nhóm sau. Phạm vi chỉ gồm kiểm tra điểm vào, luồng liên quan hoặc cấu trúc, không bao phủ từng dòng.

- Bootstrap, Commands, Timing, Identity, Movement, Badges. Thử lỗi khi khởi tạo, hủy lệnh, callback tái nhập, đổi scene và vòng đời listener.
- Tweening, Localization, FloatingText, RewardFly, UI Setup và UI Tools. Đo TMP, Canvas và pool đầy khi đổi ngôn ngữ hoặc chạy nhiều hiệu ứng. Thử có và thiếu ZString.
- AudioManager, Haptics, Plugins và SpineAnimation. Cần thiết bị và runtime tương ứng để xác minh âm thanh, rung và callback khi đổi animation.
- Editor, ButtonEditor, Tools, SceneExample và Tests. Chạy lại Edit Mode và Play Mode trước phát hành. Đo cửa sổ Editor riêng nếu thao tác chậm.

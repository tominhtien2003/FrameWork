# Rà soát FrameWork ngày 17/12/2026

## Cập nhật sau sửa P1 và P2

Unity 6000.6.9f1 trên hai project import tạm, mỗi bản qua **65/65 Edit Mode và 105/105 Play Mode**, không bỏ qua test. Có 41 ca mới, gồm 23 ca kinh tế và hệ thống game, 17 ca gameplay và hiển thị, 1 ca Editor. Đã kiểm tra cấu hình compiler có và không có ZSTRING, đối chiếu SHA-256 của 251 file C#, asmdef, scene và prefab trên mỗi bản. Không thay đổi cấu hình project chính. Máy thiếu bản 6000.3.29f1 của repo. Bản thử bỏ module VR không còn có trên bản Unity đã cài. Chưa thử Player IL2CPP, SDK Ads, tải clip nền trên thiết bị hoặc ngắt tiến trình thật.

Các bảng bên dưới ghi nhận hiện trạng **trước sửa** tại `f9c5db9`. Số dòng trong bảng thuộc mốc này. Đã xử lý 7 mục P1 và 19 mục P2. Các mục P3 và Test còn là đề xuất riêng.

| Phạm vi | Thay đổi và cách kiểm tra |
|---|---|
| Pool | Chặn thuê khi ReturnAll, duyệt theo slot và lượt kích hoạt. Test callback thuê lại, trả hết và dùng lại slot. |
| Data, DailyLogin, Tasks | Đọc PrefData trực tiếp, từ chối save rỗng hoặc sai kiểu. Kiểm tra giá, số lượng, mã và catalog trước khi đổi sao. Test số dư sau Awake và dữ liệu gốc sau hai lần khởi tạo lỗi. |
| Rewards và Journal | Sửa hợp đồng callback trong XML và README. Chặn sử dụng ví đã Dispose, báo lỗi khi đọc giao dịch hỏng. Test khởi động lại ví giữa ghi biên nhận và xác nhận, Recover hai lần chỉ nhận một lần. |
| Badges, Wheel Lucky | Badge ẩn khi còn pending, cập nhật sau xác nhận, dùng key mặc định khớp catalog. Chỉ cho yêu cầu Ads khi có đúng một handler. |
| GameTime, Stats, Conditions | Cô lập sự kiện theo kỳ, phân biệt chuỗi 32 lượt đã dừng và vòng lặp thật, so sánh Stat theo độ chính xác float. |
| Indicator, HFSM, Movement | Gộp yêu cầu chọn trùng, quay về state cha khi Enter lỗi, kiểm tra phiên bản lệnh di chuyển. Test đổi đích và pause tại checkpoint. |
| ObjectPlacement | Chạy callback trước khi ghi board và history. Kiểm tra revision và parent, phục hồi instance khi hủy. Test parent tắt khi gỡ, di chuyển và Undo item ẩn. |
| Tweening, AudioManager, Feedback | Giữ baseline và dừng tween trước khi restore, dọn nguồn loop đã hủy, phân biệt clip đang tải với đã kết thúc. Test trạng thái audio mô phỏng, chưa đo tải clip nền trên thiết bị. |
| Localization, UI Setup, RewardFly | Cô lập lỗi listener, refresh label khi chọn lại, cập nhật CanvasScaler khi đổi kích thước và hủy chuyến bay tới Canvas ẩn. |
| Common, SceneDiagnostics, ReferenceFinder | Dùng chung bộ duyệt giới hạn theo managedReferenceId. Test đồ thị A–B–A và field đứng sau chu kỳ. Bổ sung tương thích EntityId cho Unity 6.6. |

Các test mới nằm trong [ReviewEconomyTests](My%20project/Assets/FrameWork/Tests/Runtime/ReviewEconomyTests.cs), [ReviewGameplayTests](My%20project/Assets/FrameWork/Tests/Runtime/ReviewGameplayTests.cs) và [ReferenceFinderTests](My%20project/Assets/FrameWork/Tools/ReferenceFinder/Tests/Editor/ReferenceFinderTests.cs).

## Báo cáo gốc

Mốc Git `f9c5db9`. Đọc tĩnh theo module và đối chiếu test hiện có. Chưa chạy Unity, SDK, thiết bị hoặc đo Player. Theo AGENTS.md, loại trừ EventBus, Base UI, Tick và TutorialConvert. Vẫn xét UI tính năng. Mỗi dòng ghi điểm bắt đầu kiểm tra, điều kiện kích hoạt và đề xuất sửa hoặc kiểm thử. Các ca dưới đây là đề xuất, chưa phải kết quả chạy.

**P1** có thể treo game, mất dữ liệu hoặc chặn thưởng. **P2** gây sai hành vi trong một luồng cụ thể. **P3** phụ thuộc cách tích hợp hoặc cần đo. **Test** là khoảng trống xác minh, chưa kết luận có lỗi.

## Ưu tiên trước phát hành

| Mức | Điểm kiểm tra | Tình huống và cách xử lý |
|---|---|---|
| P1 Pool | [PoolManager:471](My%20project/Assets/FrameWork/Pool/PoolManager.cs#L471) | ReturnAll lặp tới khi activeCount bằng 0. ReturnInternal bỏ item khỏi danh sách trước OnReturn ở dòng 420–429. Với hai slot, một item active và mỗi OnReturn gọi Get một lần, hai slot có thể thay nhau hoạt động vô hạn. Chặn Get trong khi dọn bằng cờ có finally. Test giới hạn số lần thuê lại để tránh treo runner. |
| P1 Pool | [PoolManager:639](My%20project/Assets/FrameWork/Pool/PoolManager.cs#L639) | ForEachActive duyệt theo số slot ban đầu. Với hai item, callback đầu gọi ReturnAll khiến activeIndices[0] bằng -1, lần sau đọc objects[-1]. Duyệt bản chụp index kèm activationOrders hoặc cấm rõ các thay đổi ngoài trả chính item. Test cả trả rồi thuê lại cùng slot. |
| P1 Tasks | [DailyTaskManager:151](My%20project/Assets/FrameWork/Tasks/DailyTaskManager.cs#L151) | ClaimReward trừ sao và lưu trước khi kiểm tra RewardKey và RewardAmount. Key rỗng hoặc amount bằng 0 khiến InventoryService.Grant từ chối, pending cũ vẫn sai sau khi sửa config. Kiểm tra cấu hình trước khi trừ, đối chiếu catalog khi bind. Test giữ nguyên sao, không sinh pending. Với pending đã lỗi, đối soát biên nhận trước khi bù. |
| P1 DailyLogin | [DailyLoginManager:49](My%20project/Assets/FrameWork/DailyLogin/DailyLoginManager.cs#L49) | Key đã tồn tại nhưng chuỗi rỗng đi qua nhánh tạo mới và Save ở dòng 62. Có thể mở lại lượt đã nhận. Chỉ khởi tạo mới khi HasKey trả false. Test lưu chuỗi rỗng, khởi tạo hai lần và xác nhận dữ liệu gốc còn nguyên. |
| P1 Tasks | [DailyTaskManager:87](My%20project/Assets/FrameWork/Tasks/DailyTaskManager.cs#L87) | Cùng lỗi với login. Chuỗi rỗng bỏ qua kiểm tra JSON và ngày, Save ở dòng 103 ghi bảng mới. Mở rộng MalformedTaskSaveSurvivesTwoLoadAttempts để kiểm tra cả chuỗi rỗng và key sai kiểu. |
| P1 Data | [DataController:15](My%20project/Assets/FrameWork/Data/DataController.cs#L15) | Sau Awake, controller đọc cache, PrefData.UserMoney ghi trực tiếp PlayerPrefs ở PrefData.cs dòng 79. Cache 100, ghi trực tiếp 200 rồi tăng qua controller cho ra 101. Dùng một đầu ghi hoặc đồng bộ cache. Test tương tự với level và cài đặt. |
| P1 Hợp đồng thưởng | [DailyLoginManager:33](My%20project/Assets/FrameWork/DailyLogin/DailyLoginManager.cs#L33) | XML yêu cầu callback không ném lỗi, DailyTaskManager dòng 50 cũng vậy. Nếu ví bắt lỗi và trả về bình thường, manager xóa pending ở dòng 78 dù ví chưa ghi. Sửa XML cho tất cả callback, quy định trả về khi ghi thành công, ném lỗi khi thất bại. Test tải lại sau lỗi ví. |

## Dữ liệu và hệ thống game

| Mức | Điểm kiểm tra | Tình huống và cách xử lý |
|---|---|---|
| P2 Rewards | [RewardService:27](My%20project/Assets/FrameWork/Rewards/RewardService.cs#L27) | Dispose chỉ gỡ binding ở dòng 87–91. Nếu callback trễ dùng service cũ A với nguồn mới B, Recover vẫn có thể ghi vào ví A và xác nhận B. Chặn Bind, Recover, TryGrant sau Dispose, kiểm tra profile nguồn khi chuyển tài khoản. Test hai ví có key khác nhau. |
| P2 Journal | [PendingReward:55](My%20project/Assets/FrameWork/Data/PendingReward.cs#L55) | Read lấy nội dung và sequence từ hai key. Thiếu sequence cho Id bằng 0, Inventory từ chối và HasPending tiếp tục khóa lượt. Kiểm tra schema, id và nội dung khi tải, báo lỗi có SaveKey. Thử mất riêng từng key và gián đoạn giữa ghi ví và Acknowledge. Tránh tự xóa hoặc cấp lại khi chưa đối soát. |
| P3 Inventory | [InventoryService:123](My%20project/Assets/FrameWork/Inventory/InventoryService.cs#L123) | Mỗi commit tạo snapshot toàn ví, serialize và Save. Đo thời gian frame và GC trên IL2CPP với 10, 100 và 1.000 mã vật phẩm. Chỉ gom các thay đổi thường khi chấp nhận trì hoãn lưu. Giữ số dư và biên nhận thưởng trong cùng snapshot. |
| P2 Wheel Lucky | [PopupWheelLuckySimple:154](My%20project/Assets/FrameWork/UI/Wheel%20Lucky/PopupWheelLuckySimple.cs#L154) | AdsAvailable chỉ kiểm tra khác null ở dòng 86. Hai handler AdRequested có thể cùng mở SDK với một id. Chỉ cho phép một handler và kiểm tra trước khi đặt waitingForAd. Test hai đăng ký, hủy và callback muộn. |
| P2 Badges | [DailyLoginBadge:57](My%20project/Assets/FrameWork/Badges/Integrations/DailyLoginBadge.cs#L57) | Badge dựa trên trạng thái service trong khi manager khóa nhận lúc còn pending. Kiểm tra cả DailyTaskBadge dòng 71. Expose HasPending không deserialize, refresh sau Acknowledge. Test túi đầy qua ngày rồi Recover. |
| P2 GameTime | [GameTimeController:67](My%20project/Assets/FrameWork/GameTime/GameTimeController.cs#L67) | observed đổi trước onNewDay. Nếu listener ném lỗi, tuần và tháng không phát lại. Cô lập từng nhóm sự kiện, log lỗi. Test chuyển từ Chủ nhật sang thứ Hai đầu tháng với listener ngày ném lỗi. |
| P2 Stats | [StatService:178](My%20project/Assets/FrameWork/Stats/StatService.cs#L178) | Publish ném lỗi sau đúng 32 lượt có thay đổi dù lượt cuối không tạo Dirty mới. Kiểm tra còn Dirty trước khi ném. Test listener cập nhật cùng stat đến 32 rồi dừng và một vòng lặp thật. |
| P2 Conditions | [ConditionSet:130](My%20project/Assets/FrameWork/Conditions/ConditionSet.cs#L130) | Equal so chính xác double. Stat 0.1f khi mở rộng thành double khác ngưỡng 0.1. Chuẩn hóa ngưỡng theo kiểu Stat, giữ so sánh nguyên cho số lượng. Test Equal, NotEqual và hai biên AtMost, AtLeast. |

## Vòng đời và gameplay

| Mức | Điểm kiểm tra | Tình huống và cách xử lý |
|---|---|---|
| P2 Indicator | [IndicatorManager:229](My%20project/Assets/FrameWork/Indicator/Runtime/IndicatorManager.cs#L229) | onSelected gọi Display cùng target đặt hasPendingSelection, bỏ qua Bind ở dòng 258. Lượt sau bỏ qua vì trùng currentTarget. Gộp yêu cầu trùng trước khi bind. Test Display(self) và chuyển sang target khác trong callback. |
| P2 HFSM | [Hfsm:209](My%20project/Assets/FrameWork/HFSM/Hfsm.cs#L209) | CurrentState được gán trước Enter. Nếu Enter ném lỗi, Update sau đó có thể chạy state khởi tạo dở. Quy định cách dừng và cleanup khi Enter thất bại. Test state con lỗi, kiểm tra state hiện tại và history. |
| P2 Movement | [RouteFollower:190](My%20project/Assets/FrameWork/Movement/Waypoints/RouteFollower.cs#L190) | Follower suy ra hoàn thành từ movement.Status. Một MoveTo khác trên cùng controller có thể phát WaypointReached cho checkpoint cũ. Gắn mã lệnh hoặc dành riêng controller cho route. Test đổi đích giữa đường. |
| P2 ObjectPlacement | [PlacementLayout:131](My%20project/Assets/FrameWork/ObjectPlacement/PlacementLayout.cs#L131) | Board và lịch sử commit trước Remove, SetParent, SetActive. Nếu OnDisable của item cũ tắt parent, Apply vẫn có thể trả true với item mới inactive. Kiểm tra lại sau callback và xác định rollback. Test đồng bộ ô, instance và undo. |
| P3 Bootstrap | [GameBootstrap:98](My%20project/Assets/FrameWork/Bootstrap/GameBootstrap.cs#L98) | Service MonoBehaviour đã hủy vẫn có thể bị gọi qua IGameService khi Start hoặc Release. Kiểm tra Unity null như TryGet, dọn các service còn sống. Test hủy giữa Initialize và StartServices. |
| P3 Commands | [CommandQueue:107](My%20project/Assets/FrameWork/Commands/CommandQueue.cs#L107) | Command đang chạy mà await WhenIdleAsync của chính queue sẽ chờ chính nó. Ghi rõ điều kiện sử dụng, thêm cảnh báo nếu phát hiện được. Test bằng timeout ngoài queue. |
| P3 Async | [AsyncWait:139](My%20project/Assets/FrameWork/Async/AsyncWait.cs#L139) | Seconds(float.MaxValue) vượt phạm vi TimeSpan ở nhánh UniTask, nhánh Task xử lý khác. Kiểm tra giới hạn ngay ở API chung và test với cả hai define. |
| P3 Targeting | [TargetScanner:108](My%20project/Assets/FrameWork/Targeting/TargetScanner.cs#L108) | HighestPriority đổi int sang float. 16.777.216 và 16.777.217 có thể hòa, mục tiêu gần hơn thắng sai. So int trực tiếp hoặc giới hạn miền. Test đặt target ưu tiên cao ở xa. |
| Test Timing | [TimerService:232](My%20project/Assets/FrameWork/Timing/TimerService.cs#L232) | Test callback hủy timer khác, tái sử dụng slot, tự reset và ném lỗi. Xác minh handle cũ không tác động timer mới và mỗi timer chạy đúng số lần. |
| Test Identity | [RuntimeId:7](My%20project/Assets/FrameWork/Identity/RuntimeId.cs#L7) | Create sinh chuỗi GUID mới. Kiểm tra entity giữ ID ổn định suốt vòng đời và quy định cấp ID khi tái thuê từ pool. Không dùng ID tạo mới mỗi lần đọc để nối save. |

## Hiển thị, âm thanh và thiết bị

| Mức | Điểm kiểm tra | Tình huống và cách xử lý |
|---|---|---|
| P2 Tweening | [TweenAnimator:147](My%20project/Assets/FrameWork/Tweening/TweenAnimator.cs#L147) | Prepare giữa lượt có thể ghi đè mốc gốc. Restore dòng 205 không tự dừng clock nên onComplete vẫn có thể phát. Bảo vệ Prepare khi đang chạy, dừng trước Restore. Test tại 50% thời lượng. |
| P2 AudioManager | [AudioManager:294](My%20project/Assets/FrameWork/AudioManager/AudioManager.cs#L294) | PlayLoop thoát khi dictionary còn key dù source đã bị destroy. Dọn mapping chết trước khi kiểm tra trùng. Thử hai source, hủy source thứ nhất rồi phát lại cùng clip. |
| P2 Feedback | [Feedback:289](My%20project/Assets/FrameWork/Feedback/Feedback.cs#L289) | AudioEffect coi IsPlaying bằng false là thất bại ngay sau Play. Nếu clip tải nền chưa phát, Release có thể Stop sớm. Test clip chưa sẵn sàng trên thiết bị, tách trạng thái chờ tải và kết thúc. |
| P2 Localization | [LocalizationManager:124](My%20project/Assets/FrameWork/Localization/LocalizationManager.cs#L124) | Một Refresh hoặc listener ném lỗi có thể bỏ qua phần còn lại. Chọn lại cùng ngôn ngữ trả sớm. Cô lập lỗi, cho phép refresh lại. Test listener đầu lỗi và kiểm tra label cuối. |
| P2 UI Setup | [CanvasScalerFitter:17](My%20project/Assets/FrameWork/UI/Setup/CanvasScalerFitter.cs#L17) | Start chỉ tính tỷ lệ một lần, khác MobileSafeArea có theo dõi kích thước. Xoay máy qua ngưỡng vẫn giữ matchWidthOrHeight cũ. Tính lại khi kích thước đổi và đọc Canvas.renderMode thực. Test dọc, ngang và cửa sổ co giãn. |
| P2 RewardFly | [RewardFlyManager:187](My%20project/Assets/FrameWork/UI/RewardFly/RewardFlyManager.cs#L187) | Kiểm tra Canvas gốc có thể bỏ sót Canvas con bị tắt. Test tắt component Canvas con giữa chuyến, xác định có báo đến đích khi icon ẩn hay không. Kiểm tra Canvas gần đích nếu yêu cầu đích hiển thị. |
| P3 FloatingText | [FloatingTextManager:97](My%20project/Assets/FrameWork/UI/FloatingText/FloatingTextManager.cs#L97) | Canvas bị disable có thể vẫn nhận ShowScreen và chiếm slot ẩn. Kiểm tra isActiveAndEnabled. Test disable riêng Canvas, theo dõi số slot đang dùng. |
| P3 CameraEffects | [CameraShake:218](My%20project/Assets/FrameWork/CameraEffects/CameraShake.cs#L218) | Dừng một handle sau LateUpdate có thể gỡ cả offset của handle khác cùng target tới tick kế. Test hai handle, dừng một trước render. Tính lại phần còn lại nếu thấy giật. |
| P3 SpineAnimation | [SpineAnimationBase:105](My%20project/Assets/FrameWork/SpineAnimation/SpineAnimationBase.cs#L105) | Gọi lặp cùng animation và callback trước khi xong có thể cộng dồn delegate. Chốt callback theo lần gọi hay lượt phát. Test ba lần gọi liên tiếp với Spine Runtime và FRAMEWORK_SPINE. |
| P3 Haptics và iOS | [HapticManager:45](My%20project/Assets/FrameWork/Haptics/HapticManager.cs#L45) | Android tạo wrapper JNI theo yêu cầu. Đo burst sau warm-up. Phân biệt gửi lệnh thành công với thiết bị thực sự rung. Test trên Android và iOS với rung bị tắt và khi app vào nền. |
| P3 UI Tools | [UIThemeBinding:14](My%20project/Assets/FrameWork/UI/Tools/UIThemeBinding.cs#L14) | ExecuteAlways áp dụng theme ở OnEnable, đổi theme khi object đang bật không tự gọi Apply. Thêm thao tác refresh có Undo nếu muốn cập nhật hàng loạt. Test prefab instance và lưu lại scene. |

## Công cụ, ví dụ và kiểm thử

| Mức | Điểm kiểm tra | Tình huống và cách xử lý |
|---|---|---|
| P2 Common và SceneDiagnostics | [ToolEditorUtility:72](My%20project/Assets/FrameWork/Tools/Common/Editor/ToolEditorUtility.cs#L72) | MissingReferences luôn gọi Next(true). Với đồ thị SerializeReference có chu kỳ, việc đi sâu không có tập ID đã thăm có nguy cơ lặp. Giới hạn theo managedReferenceId trên từng owner, thử A trỏ B rồi B trỏ A bằng bộ duyệt có giới hạn bước. |
| P2 ReferenceFinder | [ReferenceFinderWindow:315](My%20project/Assets/FrameWork/Tools/ReferenceFinder/Editor/ReferenceFinderWindow.cs#L315) | Cùng kiểu duyệt sâu như scanner. Dùng chung bộ duyệt có chống chu kỳ. Với tìm theo project ở dòng 218, kiểm tra hai sprite cùng texture vì so đường dẫn chỉ xác định được file. |
| P3 Animation | [BoneBinder:60](My%20project/Assets/FrameWork/Tools/Animation/Tools/BoneBinder.cs#L60) | Hai bone nguồn khác nhau trùng tên có thể cùng ánh xạ vào một transform đích. Kiểm tra trùng phía nguồn hoặc dùng đường dẫn tương đối. Test giữ nguyên renderer khi bind mơ hồ. Với TPoseResetter, kiểm tra Undo cả rig. |
| P3 AssetAndPivot | [PivotWrapperWindow:84](My%20project/Assets/FrameWork/Tools/AssetAndPivot/Editor/PivotWrapperWindow.cs#L84) | Bật includeInactive vẫn bỏ collider inactive ở bước dự phòng. Model chỉ có collider inactive có thể dùng vị trí gốc thay vì đáy. Nêu giới hạn trên UI hoặc tính bounds từ shape. Test thêm scale âm và Undo. |
| P3 Asset Size | [AssetSizeViewerWindow:127](My%20project/Assets/FrameWork/Tools/AssetAndPivot/Editor/AssetSizeViewerWindow.cs#L127) | Mỗi OnGUI tính lại hai tổng trên toàn bộ filtered. Cache khi đổi filter hoặc cập nhật số đo nếu cửa sổ chậm. Đo repaint khi có hàng chục nghìn asset. |
| P3 AllocationReport | [AllocationReportReader:87](My%20project/Assets/FrameWork/Tools/AllocationReport/Editor/AllocationReportReader.cs#L87) | Mỗi sample cấp phát dựng StringBuilder và chuỗi stack. Đo RAM Editor với capture dài trước khi tối ưu. Đối chiếu số byte, sample thiếu stack và frame trống với Profiler. |
| Test QuickActions | [QuickActionsWindow:122](My%20project/Assets/FrameWork/Tools/QuickActions/Editor/QuickActionsWindow.cs#L122) | Ngữ cảnh active scene dựa vào object chính, selection có thể trải qua nhiều scene. Test hai scene additive, đối chiếu đối tượng thật được chuyển sang Collider Viewer và Pivot. |
| Test ButtonEditor và Editor | [ButtonInspector:48](My%20project/Assets/FrameWork/Editor/ButtonInspector.cs#L48) | Undo mặc định ghi selectedTarget. Nếu hàm sửa object phụ, hàm phải tự đăng ký Undo cho object đó. Test multi-select, prefab override và phương thức ném lỗi. |
| Test Preview | [TweenAnimatorPreview:43](My%20project/Assets/FrameWork/Editor/TweenAnimatorPreview.cs#L43) | Sau StartAnimationMode cần bảo đảm End khi đăng ký transform hoặc Evaluate ném lỗi. Test đóng scene, lưu và đổi selection giữa preview, kiểm tra pose gốc. |
| Test SceneExample | [RewardPlayground:55](My%20project/Assets/FrameWork/SceneExample/RewardPlayground.cs#L55) | SaveKey được ghi trực tiếp vào config. Giữ config riêng trong scene, test không sửa asset dùng chung khi thay template. Thử restart giữa pending và Recover. GameSystemsPlayground cần thử unload additive khi game chính đang pause. |
| Test Runtime | [RewardSafetyTests:130](My%20project/Assets/FrameWork/Tests/Runtime/RewardSafetyTests.cs#L130) | Test JSON hỏng là điểm mở rộng cho key rỗng. Bổ sung ca trừ sao sai cấu hình, đổi profile và callback ví lỗi. Với Pool, mở rộng RuntimeAllocationTests dòng 135 cho callback sửa danh sách. |
| P3 Import | [Import-FrameWork:70](Import-FrameWork.ps1#L70) | Kiểm tra trùng assembly dựa trên asmdef trong Assets. Plugin cung cấp UniTask hoặc PrimeTween dạng DLL có thể bị cài thêm package. Cảnh báo khi gặp DLL trùng tên assembly. Thử project tạm có DLL, package nhúng và hai cấu hình ZString. |

## Thứ tự xác minh

1. Chạy test Pool với số lần thuê lại hữu hạn. Sau sửa, ReturnAll phải kết thúc và số active về 0. ForEachActive không gọi lại item đã trả.
2. Dùng từng profile thử riêng cho login, task, inventory và wheel. Chụp số dư, sao, pending và biên nhận trước và sau tải lại. Thử ngắt sau khi ví ghi nhưng trước xác nhận. Mỗi giao dịch chỉ được cộng một lần.
3. Chạy Edit Mode và Play Mode có và không có ZString. Thử callback lồng nhau, scene additive, đổi hướng màn hình và thay lệnh di chuyển.
4. Đo Player IL2CPP trên thiết bị đích sau warm-up. Tách thời gian ghi ví, GC, tải clip, TMP, VFX, JNI và SDK Ads khỏi số đo Editor.

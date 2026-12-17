# Kiểm tra lộ trình FrameWork

Unity 6000.6.9f1, Windows Editor. Mỗi giai đoạn dùng bản sao trong project thử riêng. Chạy toàn bộ Edit Mode rồi Play Mode. Bản thử cài PrimeTween, UniTask và ZString qua Import-FrameWork.ps1, thêm TMP Essential Resources từ project chính. Bỏ dependency VR đã ngừng cung cấp trên Editor thử. Giữ nguyên ProjectSettings và Packages của project chính 6000.3.29f1.

## Giai đoạn 1 — Ổn định và đo lường

Đạt 65/65 Edit Mode, 117/117 Play Mode. Stats.SetBase + Conditions.Evaluate 100.000 lần mất 117,554 ms. Mười lần ghi Inventory với 10, 100 và 1.000 mã lần lượt mất 0,75 ms, 6,19 ms và 26,87 ms. Đây là một lượt đo trong Editor. Bộ đếm GC không nhận diện mảng đối chứng 1 KB, nên không kết luận 0 byte từ kết quả này.

- Bootstrap bỏ qua service đã bị hủy khi dọn. AsyncWait giới hạn theo TimeSpan. Không chờ WhenIdleAsync hoặc lệnh ở sau từ trong command của cùng queue. Queue phát hiện được lời gọi trực tiếp trước khi delegate trả Task. Sau điểm await cần tuân thủ quy tắc này trong code gọi.
- TargetScanner so sánh int khi truyền trực tiếp HighestPriority. FloatingText kiểm tra Canvas, CameraShake giữ đóng góp của handle khác. Spine gộp callback trùng trong cùng entry. Haptics tái sử dụng delegate Android và vẫn lấy Activity hiện tại.
- Inventory tái sử dụng bộ đệm snapshot, giữ Save đồng bộ với biên nhận. Các bước sao chép dictionary, tạo JSON và PlayerPrefs vẫn có chi phí. Benchmark đo thay đổi số dư sau warm-up.
- Tools/FrameWork/Refresh Scene Themes áp dụng theme trên scene active có Undo. BoneBinder từ chối tên bone nguồn trùng. Pivot ghi rõ giới hạn collider inactive. Asset Size tính tổng khi dữ liệu đổi. Allocation Report tái sử dụng bộ dựng chuỗi và thông tin thread. Importer đã thử chế độ WhatIf với project sạch và project có UniTask.dll.
- Trên thiết bị, chạy lại RoadmapPhase1Tests từ Test Runner với backend IL2CPP. Đo riêng thời gian ghi ví, tải clip nền, rung Android/iOS và Spine có runtime. Số Editor chỉ dùng để so sánh trong cùng môi trường.

## Giai đoạn 2 — Foundation

Đạt 65/65 Edit Mode, 132/132 Play Mode. Xem [README Foundation](My%20project/Assets/FrameWork/Foundation/README.md). Scene mẫu nằm trong assembly mới để runtime gốc không phụ thuộc ngược. Kiểm tra backup, sai phiên bản, xung đột ghi, migration, PlayerPrefs, config, scene không tồn tại và lease Resources. Adapter Addressables chưa được biên dịch với package thật. Cần kiểm tra File.Replace trên nền tảng đích và tải scene thật trong Build Settings.

## Giai đoạn 3 — Gameplay và hiển thị

Đạt 65/65 Edit Mode và 143/143 Play Mode. Kiểm tra thu hồi pool, điều kiện HFSM, lưới 1.000 mục tiêu so với duyệt trực tiếp, 500 Indicator, giới hạn tia, chỉ số phụ thuộc, crafting, equipment, snap point, format và Dash.

- ComponentPool tự tạo đến Capacity. Gọi TrimInactive(keep) hoặc giữ IDisposable của TrimOnLowMemory(keep) và Dispose khi tháo pool. Count là giới hạn chỉ số slot đã tạo, có thể gồm lỗ trống sau trim.
- Đăng ký Hfsm.AddTransition sau AddState. Điều kiện đúng đầu tiên được xét trước Update của state. Dùng EnableHistory rồi Tools/FrameWork/HFSM Monitor để xem sơ đồ và lịch sử.
- MovementController.Dash và Knockback gửi đích theo hướng, dùng tốc độ backend. FollowTarget và Orbit nhận đích tức thời, gọi lại khi đích hoặc góc đổi. SpatialGrid dùng Upsert khi đổi vị trí và Remove khi despawn.
- StatService.DefineDerived nhận danh sách stat đã có và hàm thuần. Chỉ tham chiếu dependency đã khai báo. ItemInstance và Equipment quản lý đồ có độ bền trong phiên chơi. Game lưu ID, mã, độ bền và slot riêng. TryCraft kiểm tra nguyên liệu và dung lượng trước khi ghi ví một lần.
- AimSnap lấy pose của Transform. AimSurface dùng physics 3D. Cả hai vẫn chiếm footprint trên lưới. Indicator.RayBudget mặc định 0. Khi đặt giới hạn, các target luân phiên cập nhật và có thể dùng kết quả cũ giữa hai lần quét.
- FeedbackLibrary tra preset theo tên. Inspector FeedbackPreset có thanh xem trước thời điểm kích hoạt, độ dài audio và VFX ước lượng. AudioManager.Crossfade cần hai AudioSource nhạc riêng. PlayPriority ưu tiên giá trị nhỏ, chỉ thay nguồn có mức ưu tiên bằng hoặc thấp hơn.
- LocalizationManager.Format dùng mẫu string.Format. Plural chọn hậu tố .one hoặc .other và fallback theo bảng dịch. Đây là quy tắc hai dạng, chưa bao phủ ngôn ngữ có nhiều nhóm số đếm.
- Mở Gameplay Playground để xem lưới 1.000 mục tiêu và chỉ số phụ thuộc.

## Giai đoạn 4 — Features

Đạt 65/65 Edit Mode và 151/151 Play Mode. [Features](My%20project/Assets/FrameWork/Features/README.md) gồm buff/debuff, sinh object theo đợt, ví và thành tựu. Test cường độ, thời gian, giới hạn stack, quyền sở hữu lượt thuê, phát lại giao dịch sau reload và thử lại khi túi đầy.

## Giai đoạn 5 — Tích hợp

Đạt 65/65 Edit Mode và 160/160 Play Mode. [Integrations](My%20project/Assets/FrameWork/Integrations/README.md) có bridge Wheel Lucky, Ads, IAP, Analytics theo consent và Remote Config. Test dùng provider giả, gồm thử lại sau khi xác nhận thất bại và tải lại ví. Lịch sử hiển thị của ví giữ 100 giao dịch, biên nhận chống cấp trùng tồn tại lâu hơn và tăng theo số giao dịch. Game cần triển khai provider thật, xác minh và đối soát trên server.

## Giai đoạn 6 — Đóng gói

Đạt 70/70 Edit Mode và 160/160 Play Mode với cấu hình mặc định và riêng với -WithoutZString -EnableBackends. Kiểm tra bốn scene Playground có script hợp lệ và đồ thị assembly không có chu trình. Script Test-FrameWorkImport.ps1 kiểm tra xem trước, chọn module, cập nhật, giữ file sửa cục bộ, phát hiện trùng GUID và thêm define.

Trên Windows, đóng project đích. Mở Tools/FrameWork/Installer từ My project trong repo với pwsh.exe trong PATH hoặc chạy PowerShell 7 tại gốc repo.

```powershell
./Import-FrameWork.ps1 -ProjectPath 'D:\Game' -Modules 'Core,Foundation' -WhatIf
./Import-FrameWork.ps1 -ProjectPath 'D:\Game' -Modules 'Core,Foundation'
./Import-FrameWork.ps1 -ProjectPath 'D:\Game' -Update -Modules Integrations -WhatIf
./Test-FrameWorkImport.ps1
```

| Nhóm | Assembly và phụ thuộc |
| --- | --- |
| Core | FrameWork.Core gồm Bootstrap, Async, Commands, Identity, Timing, Pool. Cần UniTask |
| Gameplay | FrameWork.Gameplay gồm HFSM, Stats, Movement, Targeting. Cần PrimeTween |
| Foundation | FrameWork.Foundation độc lập. Addressables là adapter tùy chọn |
| Base | FrameWork gồm các phần còn lại như economy và UI, kéo Core và Gameplay |
| Features | FrameWork.Features kéo Base |
| Integrations | FrameWork.Integrations kéo Features và Foundation |
| Full | Mặc định, tất cả các nhóm và test |

Khi chuyển project cũ, thêm reference trực tiếp tới assembly chứa các kiểu đang dùng trong asmdef của game. Rà lại các tên kiểu có kèm assembly trong dữ liệu đã lưu. Giữ GUID script. Bản cài thủ công thiếu Assets/FrameWork/.framework-install.json cần được so sánh và chuyển thủ công. Script chỉ cập nhật bản có chỉ mục, kiểm tra hash trước khi ghi, lưu cây asset cũ dưới .framework-backup-* ở gốc project. Giữ bản sao manifest trong quản lý phiên bản. Bản cập nhật chép đè các nhóm chọn và phụ thuộc, giữ lại file ngoài danh sách, kể cả file đã bỏ ở nguồn. Giữ cùng tùy chọn backend khi cập nhật. -WithoutZString bỏ qua cài mới, không gỡ package đã có. -EnableBackends dùng versionDefines theo từng assembly.

Chưa thử trực tiếp thao tác cửa sổ Editor, build IL2CPP trên thiết bị, SDK thương mại, Spine hay đồng bộ cloud thật. Chạy lại trên Unity 6000.3.29f1 với package, scene và dữ liệu thật của game trước khi phát hành.

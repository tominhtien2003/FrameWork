# Phản hồi rung và âm thanh

## Rung toàn game

Không cần tạo GameObject hoặc thêm component. Gọi API trên luồng chính:

```csharp
HapticManager.Light();
HapticManager.Medium();
HapticManager.Heavy();

HapticManager.Enabled = false;
HapticManager.MinimumInterval = 0.05f;
```

`Enabled` dùng chung `FrameWork.DataController.Setting_Vibrate` và `PrefData.SettingVibrate`.
Đặt qua `HapticManager.Enabled` sẽ lưu PlayerPrefs ngay. Nếu chưa có DataController,
manager đọc trực tiếp giá trị đã lưu.

Giới hạn tần suất dùng thời gian thực, không phụ thuộc `Time.timeScale`.
Không gửi yêu cầu khi ứng dụng mất focus hoặc người chơi tắt rung.
Các hàm trả về `false` trong Editor và trên nền tảng chưa hỗ trợ.

Android dùng `View.performHapticFeedback` với CLOCK_TICK, KEYBOARD_TAP và LONG_PRESS.
Đây là ba kiểu phản hồi hệ thống, không phải ba mức biên độ chính xác.
Không cần quyền VIBRATE. Cài đặt hệ thống và phần cứng quyết định cảm giác thực tế.
Giá trị `true` nghĩa là đã gửi yêu cầu lên UI thread, không đảm bảo thiết bị đã rung.

iOS dùng UIImpactFeedbackGenerator với Light, Medium và Heavy qua plugin
`Plugins/iOS/FrameworkHaptics.mm`. Giữ plugin này khi sao chép module.

## Âm thanh ngẫu nhiên

Dùng AudioManager hiện có; cần gán Sound Sources trong Inspector:

```csharp
// Cách gọi cũ vẫn dùng được, pitch luôn là 1.
AudioManager.Instance.PlayShot(clip);

// Mặc định chọn pitch từ 0.9 đến 1.1.
AudioManager.Instance.PlayShotRandomized(clip);

// Tùy chỉnh khoảng pitch và âm lượng.
AudioManager.Instance.PlayShotRandomized(clip, minPitch: 0.95f, maxPitch: 1.05f, volume: 0.8f);

// Chọn clip và pitch ngẫu nhiên; bỏ qua phần tử null trong mảng.
AudioManager.Instance.PlayRandomShot(footstepClips);
```

Hai hàm mới trả về `false` nếu thiếu clip hợp lệ, thiếu nguồn phát hoặc pitch không hữu hạn.
Khoảng pitch được sắp xếp và giới hạn trong [0.01, 3]. Không thay đổi nhạc nền hoặc âm lặp.
Nguồn phát vẫn đi qua mixer và cài đặt tắt tiếng hiện có.

Pool ưu tiên nguồn rảnh. Khi tất cả nguồn đều bận, dừng nguồn cũ nhất trước khi dùng lại,
tránh đổi pitch của âm đang phát trên cùng nguồn. Tăng số Sound Sources nếu âm thường bị cắt.
Đổi pitch cũng đổi tốc độ phát âm thanh.

## Kiểm tra trên thiết bị

- Bật/tắt rung và khởi động lại game để kiểm tra lưu cài đặt.
- Gọi liên tục để kiểm tra giới hạn tần suất; thử cả khi `Time.timeScale = 0`.
- Kiểm tra ba kiểu rung trên Android và iPhone thật.
- Phát nhiều âm cùng lúc; kiểm tra nguồn chỉ bị dùng lại khi pool hết nguồn rảnh.
- Phát âm thường sau âm ngẫu nhiên để kiểm tra pitch trở về 1.
- Kiểm tra tắt SFX vẫn áp dụng cho các API mới.


## Feedback Preset và preview

Tạo asset qua Create > FrameWork > Feedback Preset. Gán Feedback.Preset để dùng chung Entries thay danh sách cục bộ. Xóa tham chiếu để dùng lại Entries cũ. Mỗi component giữ lịch chạy độc lập. Asset nên dùng clip hoặc prefab. Dùng Entries cục bộ cho tham chiếu scene. Inspector hiển thị mốc Delay, nút Preview Tween và preview asset audio hoặc prefab VFX khi Editor hỗ trợ. Không chạy UnityEvent hay rung trong Edit Mode.

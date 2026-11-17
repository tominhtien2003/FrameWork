# Hướng dẫn HapticManager: rung phản hồi trên điện thoại

## Cách gọi

Gọi trên luồng chính từ script gameplay. Không cần gắn component vào scene.

```csharp
using FrameWork;

// Chọn mức rung phù hợp với thao tác.
HapticManager.Light();
HapticManager.Medium();
HapticManager.Heavy();
```

Ví dụ gọi Light khi nhấn nút, Medium khi nhận sát thương, Heavy khi có va chạm mạnh.
Chỉ gọi mức cần dùng tại thời điểm xảy ra sự kiện, không gọi cả ba liên tiếp hoặc liên tục trong Update.
Mức rung thực tế phụ thuộc thiết bị và nền tảng.

## Ví dụ nối với Button

Tạo script HapticExample.cs, gắn vào một GameObject đang active:

```csharp
using FrameWork;
using UnityEngine;

public class HapticExample : MonoBehaviour
{
    public void OnButtonPressed()
    {
        HapticManager.Light();
    }
}
```

Trong Button → On Click(), kéo GameObject này vào ô object và chọn HapticExample → OnButtonPressed().
Cần build lên điện thoại để cảm nhận rung; Unity Editor không phát rung.

## Bật hoặc tắt rung

```csharp
HapticManager.Enabled = false; // Tắt rung.
HapticManager.Enabled = true;  // Bật rung.
bool enabled = HapticManager.Enabled;
```

Thuộc tính dùng chung cài đặt rung hiện có của DataController/PrefData và gọi PlayerPrefs.Save khi thay đổi.
Không gán lại Enabled mỗi frame; chỉ cập nhật khi người chơi đổi lựa chọn.

## Giới hạn tần suất

```csharp
HapticManager.MinimumInterval = 0.1f;
```

Hai yêu cầu phải cách nhau ít nhất 0.1 giây thực. Mặc định là 0.05 giây.
Giới hạn dùng chung cho mọi mức rung và không chịu ảnh hưởng của Time.timeScale.

Các hàm Light/Medium/Heavy trả bool:

```csharp
bool sent = HapticManager.Light();
```

True nghĩa là yêu cầu đã được gửi, không bảo đảm phần cứng đã rung.
False có thể do tắt cài đặt rung, ứng dụng mất focus, gọi quá sát nhau hoặc nền tảng không hỗ trợ.

## Nền tảng và các file liên quan

- Android: dùng phản hồi haptic của View; thiết bị hoặc cài đặt hệ thống có thể chặn rung.
- iOS: cần plugin native hiện có tại ../Plugins/iOS/FrameworkHaptics.mm cùng metadata.
- Unity Editor và các nền tảng khác: không phát rung, trả false.

HapticManager rung thiết bị, khác với CameraShake chỉ tạo hiệu ứng rung hình ảnh camera.

## Mang sang project khác

Giữ HapticManager.cs và .meta. Nếu build iOS, mang thêm plugin FrameworkHaptics.mm trong thư mục Plugins/iOS.
Bản hiện tại còn phụ thuộc DataController và PrefData của framework để đọc/lưu cài đặt rung.
Nếu không mang các hệ dữ liệu đó, cần thay phần thuộc tính Enabled bằng hệ cài đặt của project đích.
Không cần PrimeTween hoặc UniTask cho bản thân HapticManager.

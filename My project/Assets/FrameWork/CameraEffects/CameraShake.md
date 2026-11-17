# Hướng dẫn Camera Shake: rung camera

Gọi qua static trong Play Mode, trên luồng chính của Unity. Không cần gắn service vào scene,
không phụ thuộc PrimeTween hoặc UniTask. Thêm namespace vào script gameplay:

```csharp
using FrameWork;
using UnityEngine;
```

### Cách đơn giản

Camera cần đang hoạt động và có tag `MainCamera` khi không truyền camera cụ thể.

```csharp
CameraShake.Light();
CameraShake.Medium();
CameraShake.Heavy();
```

Chọn một lệnh phù hợp khi nhận sát thương, bắn súng hoặc xảy ra vụ nổ; không cần gọi liên tục trong Update.

## Tự chỉnh

```csharp
var shake = CameraShake.Play(
    duration: 0.3f,
    strength: 0.2f,
    frequency: 25f);
```

- `duration`: thời gian rung tính bằng giây.
- `strength`: biên độ rung vị trí theo X/Y của hệ tọa độ local; giá trị lớn hơn rung mạnh hơn.
- `frequency`: tốc độ biến thiên của rung; giá trị lớn hơn tạo rung nhanh hơn.
- `unscaledTime: true`: tiếp tục khi Time.timeScale = 0. Mặc định false.

Cường độ phù hợp phụ thuộc tỷ lệ scene và cách đặt camera. Có thể bắt đầu với 0.05 rồi tăng dần.

```csharp
// myCamera là biến Camera bạn đã gán hoặc lấy từ scene.
CameraShake.Play(duration: 0.3f, strength: 0.2f, camera: myCamera);

// Dừng riêng lượt rung đã lưu, các lượt khác vẫn hoạt động.
shake.Stop();

CameraShake.Stop();           // Dừng mọi lượt của Camera.main.
CameraShake.Stop(myCamera);   // Dừng mọi lượt của camera cụ thể.
CameraShake.StopAll();        // Dừng mọi lượt trên tất cả target.
```

Nhiều lần Play sẽ cộng các lượt rung. Nếu chỉ muốn một lượt mới thay thế lượt cũ,
gọi Stop cho camera đó trước khi Play. Hết thời gian, độ lệch rung được gỡ bỏ.

## Camera có script đi theo nhân vật hoặc hệ điều khiển khác

Nên tạo một Transform riêng cho phần rung:

```text
CameraRig          ← script di chuyển/theo dõi điều khiển object này
└── ShakePivot     ← rung object này
    └── MainCamera
```

Đặt ShakePivot ở local position (0,0,0), local rotation (0,0,0), scale (1,1,1).
Giữ vị trí và góc nhìn mong muốn trên camera/rig theo thiết kế scene của bạn.
Không để hệ khác cùng ghi vị trí hoặc góc xoay của ShakePivot.

```csharp
// shakePivot là Transform của object ShakePivot đã gán trong Inspector.
var pivotShake = CameraShake.Play(
    target: shakePivot,
    duration: 0.3f,
    positionAmplitude: new Vector3(0.1f, 0.1f, 0f),
    rotationAmplitude: new Vector3(0f, 0f, 1f));
```

Position Amplitude là biên độ từng trục vị trí; Rotation Amplitude là biên độ xoay từng trục theo độ.
Dừng bằng `pivotShake.Stop()`, `CameraShake.StopTarget(shakePivot)` hoặc `CameraShake.StopAll()`.
`CameraShake.Stop(myCamera)` chỉ dừng rung trực tiếp Transform camera, không dừng ShakePivot cha của nó.

## Cài đặt bật/tắt rung

```csharp
CameraShake.StrengthMultiplier = 0f;   // Tắt rung và dừng mọi lượt hiện tại.
CameraShake.StrengthMultiplier = 0.5f; // Rung bằng một nửa cường độ.
CameraShake.StrengthMultiplier = 1f;   // Cường độ bình thường.
```

Tiện ích không tự lưu lựa chọn người chơi; hãy lưu bằng hệ cài đặt của game rồi gán lại giá trị này.

## Mang sang project khác

Sao chép thư mục `CameraEffects` cùng `.meta`: `CameraShake.cs`, `CameraShakeHandle.cs`,
`CameraShakeRunner.cs` và `CameraShakeLateRunner.cs`.
Hai file Runner là phần vận hành cần thiết, không phải file test và không nên xóa.
Không cần mang theo Timing hoặc toàn bộ framework nếu chỉ dùng Camera Shake.
Nếu project dùng asmdef riêng, bảo đảm assembly gameplay tham chiếu được assembly chứa tiện ích.

## Khi gọi mà chưa thấy tác dụng

| Hiện tượng | Kiểm tra |
|---|---|
| Không thấy camera rung | Kiểm tra Camera.main/tag MainCamera, StrengthMultiplier, cường độ và Time.timeScale |
| Game pause làm rung đứng lại | Dùng Play với `unscaledTime: true` |
| Camera rung bị hệ khác ghi đè | Dùng ShakePivot riêng và kiểm tra script điều khiển camera có dùng đúng rig |
| Stop(camera) không dừng rung pivot | Gọi StopTarget(shakePivot) hoặc dừng bằng handle của lượt rung pivot |

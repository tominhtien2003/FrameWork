# AsyncWait

Tiện ích chờ thời gian, frame hoặc điều kiện trong Unity. Module độc lập với UI và CommandQueue.
Gọi trên main thread trong Play Mode; không cần tự tạo GameObject hoặc gắn component.

## Chọn Task hoặc UniTask

### Cài UniTask bằng Git URL

1. Trong Unity, mở **Window → Package Manager**.
2. Nhấn **+ → Add package from git URL…**.
3. Dán URL dưới đây, nhấn **Add** và chờ Unity import xong:

```text
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask
```

Máy cần cài Git và Unity cần tìm thấy lệnh `git`. Nếu vừa cài Git, khởi động lại Unity Hub và Editor.
Nếu Unity báo không tìm thấy Git, kiểm tra Git đã nằm trong biến môi trường `PATH`.

Sau khi cài, chọn `FrameWork.asmdef` trong Project, thêm **UniTask** vào
**Assembly Definition References** rồi nhấn **Apply** nếu reference này chưa có.
Tiếp theo, bật define `UNITASK` theo phần cấu hình bên dưới.

Có thể thêm package trực tiếp trong mục `dependencies` của `Packages/manifest.json`:

```json
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask"
```

Đây là một mục trong object `dependencies`, không phải toàn bộ nội dung file.
Giữ dấu phẩy giữa các mục và không cài trùng bằng cả Git package lẫn `.unitypackage`.

Khi cần cố định phiên bản, thêm `#<tag>` vào cuối Git URL, thay `<tag>` bằng release tag thực tế.
Xem [hướng dẫn chính thức](https://github.com/Cysharp/UniTask#install-via-git-url)
và [các bản phát hành](https://github.com/Cysharp/UniTask/releases).

### Cấu hình backend

| Cấu hình | Kiểu trả về | Cách thực hiện |
| --- | --- | --- |
| Có define `UNITASK` | `Cysharp.Threading.Tasks.UniTask` | Dùng PlayerLoop của UniTask, không tạo runner |
| Không có define `UNITASK` | `System.Threading.Tasks.Task` | Tự tạo runner ẩn, tồn tại qua scene |

Trong **Project Settings → Player → Other Settings → Scripting Define Symbols**, thêm hoặc bỏ
`UNITASK` cho từng nền tảng. Giữ các define khác, ví dụ `PRIME_TWEEN;UNITASK`.
Android của project hiện đã bật define này.

Khi bật `UNITASK`, cần cài package UniTask và thêm reference `UniTask` trong `FrameWork.asmdef`.
Project hiện đã có cả hai. Nếu gỡ package để chỉ dùng Task, bỏ define và reference `UniTask`
khỏi `FrameWork.asmdef`. Chỉ bỏ define không tự xóa reference assembly.

Nếu code sử dụng module nằm trong assembly riêng, thêm reference tới `FrameWork`.
Khi bật `UNITASK`, assembly gọi API cũng cần reference tới `UniTask`.

## Các lệnh chờ

Đặt các lệnh sau trong một hàm `async`:

```csharp
using FrameWork;

// Chờ 1 giây theo thời gian game; bị ảnh hưởng bởi Time.timeScale.
await AsyncWait.Seconds(1f);

// Chờ 1 giây kể cả khi Time.timeScale = 0.
await AsyncWait.Seconds(1f, unscaledTime: true);

await AsyncWait.NextFrame();
await AsyncWait.Frames(3);

// Điều kiện được kiểm tra trên main thread từ frame tiếp theo.
await AsyncWait.Until(() => isReady);

// Timeout luôn tính bằng giây thực, không phụ thuộc Time.timeScale.
await AsyncWait.Until(() => isReady, timeout: 5f);
```

`isReady` là trạng thái do gameplay của bạn cung cấp. Thời gian/frame bằng 0 hoàn tất ngay
nếu token chưa bị hủy. Giá trị âm, NaN hoặc vô cực không hợp lệ.
`Until` không có timeout sẽ chờ cho đến khi điều kiện đúng hoặc tác vụ bị hủy.
Nếu điều kiện đúng tại lần kiểm tra timeout, điều kiện được ưu tiên hoàn tất thành công.

## Hủy theo vòng đời object và xử lý lỗi

Ví dụ cho Unity 2022.3, chạy được với cả hai cấu hình:

```csharp
using System;
using FrameWork;
using UnityEngine;

public sealed class WaitExample : MonoBehaviour
{
    [SerializeField] private bool isReady;

    private async void Start()
    {
        var token = destroyCancellationToken;
        try
        {
            await AsyncWait.Seconds(0.5f, token);
            await AsyncWait.Until(() => isReady, token, timeout: 5f);
            token.ThrowIfCancellationRequested();
            Debug.Log("Đã sẵn sàng", this);
        }
        catch (OperationCanceledException)
        {
            // Object đã bị hủy hoặc bên gọi yêu cầu dừng.
        }
        catch (TimeoutException)
        {
            Debug.LogWarning("Chờ quá lâu, cần xử lý lại trạng thái.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}
```

`async void` ở đây chỉ dùng cho callback `Start` của Unity và đã xử lý lỗi.
Với hàm nghiệp vụ, trả về Task hoặc UniTask để bên gọi có thể `await`:

```csharp
#if UNITASK
using AsyncTask = Cysharp.Threading.Tasks.UniTask;
#else
using AsyncTask = System.Threading.Tasks.Task;
#endif

private async AsyncTask WaitForReadyAsync(CancellationToken token)
{
    await AsyncWait.Until(() => isReady, token, timeout: 5f);
}
```

Ví dụ cuối cần thêm `using System.Threading;`, `using FrameWork;` và biến `isReady` trong lớp của bạn.

## Vòng đời và giới hạn

- Chuyển scene không tự hủy yêu cầu. Truyền token của object hoặc token quản lý scene để hủy đúng lúc.
- Có thể dùng `CancellationTokenSource`, truyền `.Token`, gọi `.Cancel()` rồi `.Dispose()` khi không còn dùng.
- Dừng Play hoặc thoát ứng dụng sẽ hủy các yêu cầu đang chờ.
- Hủy được kiểm tra theo vòng lặp Unity; không đảm bảo phản hồi ngay tại thời điểm gọi `Cancel()`.
- Chờ được cập nhật theo frame, không phải bộ định thời có độ chính xác tuyệt đối.
- Lỗi trong hàm điều kiện được đưa về bên `await`; module không tự log hoặc nuốt lỗi.
- Không gọi API từ `Task.Run`, không dùng `.Wait()` hoặc `.Result` để chặn main thread.
- Với nhánh UniTask, không lưu rồi `await` nhiều lần cùng một kết quả chờ; tạo yêu cầu mới khi cần.
- Nhánh UniTask dùng trực tiếp token thoát ứng dụng nếu không truyền token riêng; chỉ tạo CTS liên kết khi cần kết hợp hai token.

Xem thêm [CommandQueue](../Commands/README.md) để ghép nhiều hành động thành một chuỗi tuần tự.

# CommandQueue

Hàng đợi FIFO cho hành động đồng bộ hoặc bất đồng bộ. Module tự chạy khi có command;
command sau chỉ bắt đầu khi command trước kết thúc. Không cần gắn component hoặc gọi `Update`.
Module không thay đổi queue popup của `UIManager` và không tự chuyển event thành command.

## Cấu hình

```csharp
using FrameWork;
```

Tạo và điều khiển queue trên main thread của Unity. Mỗi `new CommandQueue()` là một hàng đợi độc lập.
Muốn nhiều hệ thống cùng xếp hàng, hãy chia sẻ cùng một instance.

- Bật `UNITASK`: command nhận `Func<CancellationToken, UniTask>`, các API chờ trả về UniTask.
- Không bật: command nhận `Func<CancellationToken, Task>`, các API chờ trả về Task.
- Action đồng bộ dùng overload `Enqueue(Action)` trong cả hai cấu hình.

Việc cài package, reference assembly và bật define được mô tả trong [AsyncWait](../Async/README.md).
Xem [cách cài UniTask bằng Git URL](../Async/README.md#cài-unitask-bằng-git-url).
Khi đổi define, cập nhật các hàm command đã khai báo rõ kiểu Task/UniTask cho đồng nhất.
Ví dụ bên dưới dùng alias để chạy được với cả hai cấu hình.

## Ví dụ hoàn chỉnh

```csharp
using System;
using FrameWork;
using UnityEngine;
#if UNITASK
using AsyncTask = Cysharp.Threading.Tasks.UniTask;
#else
using AsyncTask = System.Threading.Tasks.Task;
#endif

public sealed class CommandQueueExample : MonoBehaviour
{
    private CommandQueue queue;

    private void Awake()
    {
        queue = new CommandQueue();
    }

    private async void Start()
    {
        try
        {
            // Thêm cả hai command trước khi chờ để chúng cùng nằm trong queue.
            var first = queue.Enqueue(async token =>
            {
                Debug.Log("Bắt đầu bước 1");
                await AsyncWait.Seconds(1f, token, unscaledTime: true);
                Debug.Log("Kết thúc bước 1");
            }, destroyCancellationToken);

            var second = queue.Enqueue(() =>
            {
                Debug.Log("Bước 2 chỉ chạy sau bước 1");
            }, destroyCancellationToken);

            // Nhận lỗi của cả hai command. WhenAll không làm chúng chạy song song:
            // thứ tự thực thi vẫn do queue quyết định.
            await AsyncTask.WhenAll(first, second);
        }
        catch (OperationCanceledException)
        {
            // Chủ sở hữu đã bị hủy hoặc queue nhận yêu cầu hủy.
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private void OnDestroy()
    {
        queue?.Dispose();
    }
}
```

Ví dụ dùng thời gian chờ để minh họa. Với popup hoặc quảng cáo thật, command phải chờ
tín hiệu đóng popup hoặc kết thúc quảng cáo; việc gọi hàm hiển thị không có nghĩa là đã hoàn tất.
Không truyền `async () => ...` vào overload Action: lambda đó thành `async void`, queue không chờ được.
Luôn dùng `async token => ...` cho công việc bất đồng bộ và truyền token xuống các hàm chờ.

## Điều khiển hàng đợi

| API | Ý nghĩa |
| --- | --- |
| `Enqueue(action, cancellationToken)` | Thêm việc; trả kết quả chờ của riêng command đó |
| `WhenIdleAsync()` | Chờ queue hết việc, bao gồm command đang chạy |
| `PendingCount` | Số command chưa bắt đầu, không tính command đang chạy |
| `IsRunning` | Queue đang xử lý hoặc chuẩn bị xử lý công việc |
| `MaxCommandsPerFrame` | Số command tối đa bắt đầu trong một frame; mặc định 32, tối thiểu 1 |
| `ClearPending()` | Hủy các command đang chờ, giữ command hiện tại |
| `CancelAll()` | Hủy việc đang chờ và gửi yêu cầu hủy command hiện tại |
| `Dispose()` | Hủy việc còn lại, đóng queue và không nhận command mới |

`WhenIdleAsync()` trả về ngay nếu queue đang rảnh. Nó không chờ công việc được thêm sau thời điểm đó.
Khi queue đang chạy, nó chờ tới khi queue hết việc, kể cả công việc được thêm trong lúc đang chạy.
Không gọi và chờ `WhenIdleAsync()` từ chính command đang chạy: queue đang chờ command đó hoàn tất.

Nếu có nhiều command hoàn tất ngay, queue nhường sang frame tiếp theo khi đạt giới hạn:

```csharp
var queue = new CommandQueue { MaxCommandsPerFrame = 16 };
```

Giới hạn này đếm số command bắt đầu, không giới hạn thời gian chạy của từng command.
Một action đồng bộ quá nặng vẫn có thể làm khựng frame.

## Quy tắc hủy và xử lý lỗi

- Queue tự tiếp tục sau command lỗi hoặc bị hủy. Xử lý lỗi qua kết quả trả về từ `Enqueue`.
- `WhenIdleAsync()` chỉ báo hết việc; nó không tổng hợp hoặc ném lỗi của từng command.
- Token đã hủy trước `Enqueue` khiến command không được thêm vào queue.
- Nếu token bị hủy khi command còn chờ, command sẽ bị bỏ qua khi đến lượt; dùng `ClearPending()` để xóa toàn bộ việc chờ ngay.
- `CancelAll()` không đóng queue; có thể thêm việc mới sau đó.
- `ClearPending()` và `CancelAll()` tách danh sách việc cũ trước khi phát tín hiệu hủy. Việc mới được thêm từ callback không bị lệnh hủy cũ xóa nhầm.
- Queue dọn trạng thái command trước khi phát tín hiệu hoàn tất để callback có thể gọi lại API an toàn.
- Với UniTask, queue chuyển về main thread trước khi báo kết quả hoặc chạy command kế tiếp, kể cả khi command vừa chạy trên worker thread.
- Nếu command bỏ qua token hủy, queue vẫn chờ nó kết thúc trước khi chạy việc mới, tránh chạy chồng.
- Hủy command không tự hủy tác vụ bên ngoài như tải scene hoặc quảng cáo đã bắt đầu.
- Queue không tự hủy khi chuyển scene. Chủ sở hữu cần gọi `Dispose()` hoặc quản lý token theo vòng đời.
- Nếu command không bao giờ kết thúc, queue sẽ kẹt ở command đó. Dùng timeout cho các điều kiện có thể chờ vô hạn.
- Không chờ command mới được thêm vào cùng queue từ bên trong command hiện tại: command mới đang chờ command hiện tại kết thúc.
- Không gọi API từ worker thread hoặc dùng `.Wait()`/`.Result` để chặn main thread.

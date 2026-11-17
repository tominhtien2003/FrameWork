# Hướng dẫn TimerService: đợi rồi thực hiện

Gọi qua static trong Play Mode, trên luồng chính của Unity. Không cần gắn service vào scene,
không phụ thuộc PrimeTween hoặc UniTask. Thêm namespace vào script gameplay:

```csharp
using FrameWork;
using UnityEngine;
```

Ví dụ trong một hàm của MonoBehaviour:

```csharp
TimerService.Start(
    2f,
    () => Debug.Log("Đã chờ đủ 2 giây"),
    owner: this);
```

- `2f`: số giây cần đợi.
- `() => ...`: công việc thực hiện khi hết thời gian, còn gọi là callback.
- `owner: this`: gắn vòng đời timer với script gọi.

Trong lúc đợi, game vẫn chạy bình thường. Thời gian `0f` cũng chờ ít nhất frame tiếp theo.
Không đặt Start trong Update nếu bạn chỉ muốn tạo một timer: mỗi lần gọi sẽ tạo thêm một lượt.

## Lưu handle để điều khiển

Handle là biến giữ quyền điều khiển một lượt timer. Đây là script hoàn chỉnh có thể dùng thử:

```csharp
using FrameWork;
using UnityEngine;

public class TimerExample : MonoBehaviour
{
    private TimerHandle timer;

    public void Begin()
    {
        // Hủy lượt cũ nếu có, tránh bấm nhiều lần tạo nhiều timer cùng chạy.
        timer.Cancel();

        timer = TimerService.Start(
            3f,
            () => Debug.Log("Hết 3 giây"),
            owner: this);
    }

    public void Pause() => timer.Pause();
    public void Resume() => timer.Resume();
    public void ResetTimer() => timer.Reset();
    public void Cancel() => timer.Cancel();

    private void OnDisable()
    {
        // Hủy ngay khi script bị tắt, kể cả trường hợp tắt rồi bật lại trong cùng frame.
        timer.Cancel();
    }
}
```

Cách thử bằng Button:

1. Tạo script `TimerExample.cs` bằng nội dung trên.
2. Gắn script vào một GameObject đang active.
3. Trong Button → On Click(), kéo GameObject này vào ô object.
4. Chọn `TimerExample → Begin()` để bắt đầu. Các nút khác có thể nối Pause, Resume, ResetTimer và Cancel.
5. Bấm Play, mở Console để xem kết quả.

| Lệnh | Tác dụng |
|---|---|
| `timer.Pause()` | Tạm dừng, giữ số giây còn lại |
| `timer.Resume()` | Tiếp tục phần thời gian còn lại |
| `timer.Reset()` | Đếm lại đủ thời gian ban đầu; nếu đang Pause thì vẫn Pause |
| `timer.Cancel()` | Hủy, không gọi callback |
| `timer.Remaining` | Số giây còn lại đến lần gọi tiếp theo |
| `timer.Progress` | Tiến độ chu kỳ từ 0 đến 1 |
| `timer.IsActive` | Timer còn tồn tại, gồm cả trạng thái Pause |
| `timer.IsRunning` | Timer còn tồn tại và không Pause |

Sau khi timer hoàn tất hoặc bị hủy, handle cũ không thể Resume/Reset để chạy lại.
Muốn chạy lại hãy gọi Start và lưu handle mới. Cancel một handle chưa gán hoặc đã hủy vẫn an toàn.
Handle không còn hiệu lực có Remaining = 0, Progress = 1; dùng IsActive để biết nó còn hoạt động hay không.

## Timer lặp

```csharp
// Mỗi 1 giây gọi một lần, tổng cộng 5 lần. Lần đầu sau 1 giây.
var repeatingTimer = TimerService.Repeat(
    1f,
    () => Debug.Log("Một nhịp"),
    repeatCount: 5,
    owner: this);
```

`repeatCount: -1` để lặp vô hạn, khi đó cần hủy bằng handle hoặc owner.
Interval phải lớn hơn 0. Khi lag, hệ thống không dồn nhiều callback của cùng timer vào một frame.
Reset timer lặp sẽ đặt lại cả thời gian chu kỳ và số lần lặp ban đầu.

## Pause game và vòng đời object

```csharp
// Vẫn đếm khi Time.timeScale = 0.
TimerService.Start(2f, () => Debug.Log("Hết giờ thực"),
    unscaledTime: true, owner: this);

// Owner bị disable vẫn tiếp tục, nhưng bị destroy thì hủy.
TimerService.Start(2f, () => Debug.Log("Hoàn tất"),
    owner: this, cancelOnDisable: false);
```

Mặc định `unscaledTime = false`: thời gian chịu ảnh hưởng của Time.timeScale.
Owner được kiểm tra mỗi Update. Nếu cần hủy ngay trong OnDisable, hãy gọi handle.Cancel() như script mẫu.
Không truyền owner thì timer có thể tiếp tục qua scene; chỉ dùng khi công việc đó thật sự có vòng đời toàn game.
Callback bị lỗi sẽ được ghi vào Console; timer lặp bị lỗi sẽ bị hủy.
`TimerService.CancelAll()` hủy mọi timer và cooldown trong game, không chỉ của một object.

## Mang sang project khác

Sao chép thư mục `Timing` cùng các file `.meta`. TimerService cần `TimerHandle.cs` và `TimerServiceRunner.cs`.
`Cooldown.cs` dùng chung hệ TimerService; giữ nguyên thư mục là cách đơn giản nhất.
Runner là phần vận hành cần thiết, không phải file test và không nên xóa.
Nếu project dùng asmdef riêng, bảo đảm assembly gameplay tham chiếu được assembly chứa tiện ích.

## Khi gọi mà chưa thấy tác dụng

| Hiện tượng | Kiểm tra |
|---|---|
| Timer không chạy khi pause | Thêm `unscaledTime: true` nếu muốn dùng thời gian không chịu ảnh hưởng của timeScale |
| Timer biến mất khi đóng UI | Owner đang bị disable; chọn cancelOnDisable phù hợp hoặc chuyển owner |
| Reset không chạy lại timer | Timer đã hoàn tất/bị hủy; gọi Start để tạo lượt mới |

Xem thêm [hướng dẫn Cooldown](Cooldown.md) nếu muốn giới hạn tần suất dùng kỹ năng.

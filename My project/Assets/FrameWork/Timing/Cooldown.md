# Hướng dẫn Cooldown: hồi chiêu theo khóa

Gọi qua static trong Play Mode, trên luồng chính của Unity. Không cần gắn service vào scene,
không phụ thuộc PrimeTween hoặc UniTask. Thêm namespace vào script gameplay:

```csharp
using FrameWork;
using UnityEngine;
```

Timer thực hiện công việc sau khi chờ. Cooldown cho thực hiện ngay, rồi khóa những lần gọi tiếp theo.

```csharp
using FrameWork;
using UnityEngine;

public class AttackExample : MonoBehaviour
{
    // Khóa riêng của nhân vật này. Mỗi kỹ năng khác cần một khóa khác.
    private readonly object attackKey = new object();

    public void TryAttack()
    {
        if (!Cooldown.TryStart(attackKey, 1f, owner: this))
            return;

        // Đặt phần tạo đạn, gây sát thương hoặc chạy animation tại đây.
        Debug.Log("Thực hiện đòn đánh");
    }

    private void OnDisable()
    {
        Cooldown.Clear(attackKey);
    }
}
```

Gắn script vào nhân vật. Gọi TryAttack khi người chơi nhấn đánh hoặc nối vào Button.onClick.
Lần đầu thực hiện ngay; những lần gọi trong 1 giây tiếp theo bị bỏ qua.

```csharp
bool ready = Cooldown.IsReady(attackKey);
float secondsLeft = Cooldown.Remaining(attackKey);
float progress = Cooldown.Progress(attackKey);

Cooldown.Clear(attackKey);             // Sẵn sàng dùng ngay; không gọi onReady.
Cooldown.GetHandle(attackKey).Pause();  // Tạm dừng hồi chiêu đang chạy.
Cooldown.GetHandle(attackKey).Resume();
Cooldown.GetHandle(attackKey).Reset();  // Đếm lại đủ thời gian hồi chiêu ban đầu.
```

Nếu muốn nhận thông báo khi hết hồi chiêu:

```csharp
if (Cooldown.TryStart(attackKey, 1f,
    onReady: () => Debug.Log("Đã sẵn sàng đánh tiếp"), owner: this))
{
    Debug.Log("Thực hiện đòn đánh");
}
```

Không tạo `new object()` ngay trong mỗi lần TryStart: mỗi object mới sẽ thành một khóa khác và không chặn được thao tác.
Khóa chuỗi như `"Attack"` dùng chung toàn game; hai nhân vật dùng cùng chuỗi sẽ dùng chung hồi chiêu.
Giữ một khóa object riêng như ví dụ khi muốn hồi chiêu độc lập cho từng nhân vật.

## Thời gian và vòng đời

Mặc định hồi chiêu chịu ảnh hưởng của `Time.timeScale`. Đặt `unscaledTime: true` để vẫn đếm khi game pause.
`owner: this` gắn hồi chiêu với script gọi; mặc định hủy khi script bị disable hoặc object bị destroy.
Owner được kiểm tra mỗi Update. Muốn hủy ngay khi tắt, gọi Clear trong OnDisable như ví dụ.

```csharp
// Vẫn đếm khi game pause; owner bị disable vẫn đếm, bị destroy thì hủy.
Cooldown.TryStart(attackKey, 1f, unscaledTime: true,
    owner: this, cancelOnDisable: false);
```

Không truyền owner thì hồi chiêu có thể tiếp tục qua scene.
Thời gian 0 vẫn giữ khóa đến lần xử lý ở frame tiếp theo; onReady không được gọi ngay trong TryStart.
`Remaining` bằng 0 và `Progress` bằng 1 khi không có hồi chiêu; dùng IsReady để xác định có thể dùng kỹ năng hay chưa.
Handle chỉ Pause/Resume/Reset được khi hồi chiêu còn hoạt động. Sau khi kết thúc hoặc Clear, gọi TryStart để tạo lượt mới.
Các lệnh Clear, Pause, Resume và Reset trong ví dụ là những thao tác riêng; chọn thao tác phù hợp thay vì gọi tất cả liên tiếp.
`TimerService.CancelAll()` cũng hủy toàn bộ cooldown; Clear(key) chỉ hủy khóa được chỉ định.

## Mang sang project khác

Sao chép thư mục `Timing` cùng `.meta`: `Cooldown.cs`, `TimerService.cs`, `TimerHandle.cs` và `TimerServiceRunner.cs`.
Cooldown dùng chung bộ chạy với TimerService, không hoạt động nếu chỉ sao chép riêng Cooldown.cs.
Nếu project dùng asmdef riêng, bảo đảm assembly gameplay tham chiếu được assembly chứa tiện ích.

## Khi gọi mà chưa thấy tác dụng

| Hiện tượng | Kiểm tra |
|---|---|
| Hồi chiêu không chặn được | Giữ nguyên khóa giữa các lần gọi, không tạo khóa mới mỗi lần |
| Nhân vật khác cũng bị hồi chiêu | Đang dùng chung khóa chuỗi; đổi sang khóa object riêng từng nhân vật |
| Hồi chiêu không đếm khi pause | Thêm `unscaledTime: true` |
| Đóng UI làm mất hồi chiêu | Owner bị disable và cancelOnDisable đang true |

Xem [hướng dẫn TimerService](TimerService.md) để hiểu chi tiết handle, Pause/Resume và Reset.

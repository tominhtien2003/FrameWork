# Daily Login

Module trong namespace `FrameWork.DailyLogin`, không có singleton Instance. Dùng lại `FrameWork.Tasks.TaskReward` để mỗi ngày có nhiều phần thưởng.

## Quy tắc

- Lần đầu được nhận ngày 1. Chỉ tiến mốc khi người chơi nhận thưởng thành công.
- Mỗi ngày lịch nhận tối đa một mốc, không yêu cầu chờ đủ 24 giờ.
- Bỏ lỡ bao nhiêu ngày cũng giữ nguyên mốc, không reset và không nhận bù.
- Nhận xong ngày cuối thì ngày kế tiếp được nhận lại ngày 1.
- Sau khi nhận ngày cuối, UI giữ toàn bộ lịch ở trạng thái đã nhận đến ngày tiếp theo.
- Mặc định theo giờ local của máy. Lùi đồng hồ về ngày đã nhận hoặc trước đó không được nhận thêm; đổi giờ tới tương lai vẫn có thể gian lận. Game cần nguồn ngày server nếu yêu cầu chống gian lận.

## Cấu hình

1. Create > FrameWork > Daily Login > Config.
2. Đặt SaveKey riêng, ví dụ `diy.daily_login.v1`. Không dùng chung khóa với daily task/online task hoặc lịch login khác.
3. Thêm các phần tử Days theo thứ tự muốn nhận. Không bắt buộc 7 ngày, có thể 3/7/14 ngày.
4. Mỗi ngày có Title, Icon và danh sách Rewards. Ví dụ ngày 1: `money` = 200 và `gem` = 5. Ngày 2: `keycap` = 1.
5. Thêm DailyLoginManager vào GameObject, kéo config vào Inspector.
6. Game tự quản lý lifetime của GameObject. Chỉ một manager được ghi mỗi SaveKey; nhiều lịch dùng nhiều config với khóa riêng.

## Nối nơi cấp thưởng

```csharp
using System.Collections.Generic;
using FrameWork.DailyLogin;
using FrameWork.Tasks;
using UnityEngine;

public class LoginRewardBridge : MonoBehaviour
{
    [SerializeField] private DailyLoginManager manager;

    private void OnEnable() => manager.RewardsClaimed += GrantRewards;
    private void OnDisable() => manager.RewardsClaimed -= GrantRewards;

    private void GrantRewards(int dayIndex, IReadOnlyList<TaskReward> rewards)
    {
        foreach (var reward in rewards)
        {
            // Thay bằng API wallet/inventory thật của game theo reward.Key và reward.Amount.
            // Ví dụ keycap/skin ngẫu nhiên: game tự chọn item chưa có, xử lý khi đã sở hữu hết.
        }
        // Lưu wallet/inventory của game sau khi cấp thưởng.
    }
}
```

Phải viết phần cấp thưởng thật trong callback. Chỉ đăng ký một nơi thực sự cấp thưởng; thiếu callback thì manager.Claim trả false và giữ nguyên mốc.

## Nối UI

- Số ô: `manager.Service.DayCount`.
- Dữ liệu ô: `manager.Service.GetDay(index)` (Title, Icon, Rewards).
- Trạng thái: `manager.Service.GetStatus(index)` trả `Locked`, `Claimable` hoặc `Claimed`.
- Mốc tiếp theo: `manager.Service.NextDayIndex`.
- Có thể nhận hôm nay: `manager.Service.CanClaim`.
- Nhận thưởng: `manager.Claim(index)`; index bắt đầu từ 0, ngày hiển thị là index + 1.
- Đăng ký `manager.Changed` khi mở UI và hủy đăng ký khi đóng; refresh một lần khi mở.

```csharp
var service = manager.Service;
int shownIndex = service.NextDayIndex;
bool canReceive = service.GetStatus(shownIndex) == DailyLoginDayStatus.Claimable;
// Nút nhận thưởng: manager.Claim(shownIndex).
```

Sau khi nhận ngày cuối, NextDayIndex đã về 0 nhưng CanClaim vẫn false đến ngày mới; UI phải đọc GetStatus thay vì suy đoán chỉ từ NextDayIndex.
UI đăng ký Changed chỉ nên cập nhật hiển thị; việc cấp thưởng nằm trong RewardsClaimed.

## Lưu dữ liệu và cập nhật lịch

Manager lưu bằng PlayerPrefs/JsonUtility, flush sau khi nhận và khi pause/quit/destroy. Trạng thái nhận được lưu trước callback cấp thưởng.
Callback phải đồng bộ và không ném exception. Save login và wallet không phải giao dịch atomic: crash giữa hai thao tác có thể mất thưởng; game có yêu cầu giao dịch chặt chẽ cần backend hoặc cơ chế transaction riêng.
Save lỗi hoặc phiên bản không hỗ trợ bị từ chối, không tự xóa lịch sử nhận.
Thứ tự Days là định danh mốc: giữ ổn định trong bản cập nhật. Nếu thay cấu trúc/thứ tự/số ngày cho người chơi cũ, cần migration riêng hoặc chủ động đổi SaveKey để bắt đầu lịch mới.

Core dùng riêng: `new DailyLoginService(days, savedState, todayProvider)`; lưu bằng CaptureState, gọi RefreshDay từ vòng lặp để UI cập nhật. Truyền nguồn ngày UTC/server nếu game có sẵn.

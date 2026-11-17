# Daily Tasks

Module doc lap trong namespace `FrameWork.Tasks`. Khong phu thuoc KM, wallet, ads SDK hay UI. Khong thay the hoac thay doi `KM_TaskManager`.

## Dung trong Unity

1. Create > FrameWork > Tasks > Daily Task Config.
2. Dat SaveKey rieng cho moi game/task board (chi mot manager duoc ghi vao moi key).
3. Them task: Id duy nhat, ProgressKey on dinh (vd `enemy.kill`), Target > 0, RewardStars >= 0. Title dung cho UI; icon/localization do game map theo Id.
4. Them DailyTaskManager vao GameObject va gan config. Game tu quan ly lifetime, co the giu GameObject qua scene neu can.
5. Dang ky Changed de refresh UI, RewardClaimed de cong thuong vao wallet. Huy dang ky khi UI/game adapter bi disable.

```csharp
using FrameWork.Tasks;

// manager la reference DailyTaskManager duoc inject/SerializeField trong game.
manager.Service.AddProgress("enemy.kill", 1);

var task = manager.Service.GetTask(slot);
if (task != null && manager.Service.CanClaim(slot, task.Id))
    manager.ClaimTask(slot, task.Id);

// Dang ky mot lan trong game adapter:
manager.RewardClaimed += GrantReward; // void GrantReward(string key, int amount)
manager.ClaimReward(); // Tru sao theo config; chi thanh cong khi du sao va co handler.
```

## Bảng daily và bảng thưởng online

`DailyTaskConfig.Mode` chọn cách hiển thị và nhận nhiệm vụ:

- `Rotating` (mặc định): giới hạn bằng SlotCount, mỗi ProgressKey có một task chưa nhận, nhận xong thay task tiếp theo.
- `FixedMilestones`: hiện toàn bộ Tasks theo thứ tự cấu hình, bỏ qua SlotCount. Nhiều task được dùng chung ProgressKey; nhận một mốc không thay hoặc xóa mốc đó. UI dùng IsClaimed(id) để hiện trạng thái đã nhận.

Để chạy cả hai bảng, tạo hai config và hai component DailyTaskManager với SaveKey khác nhau:

- Daily: SaveKey = `game.daily.v1`, Mode = `Rotating`.
- Online: SaveKey = `game.online.v1`, Mode = `FixedMilestones`.

Trong config online, tạo 6 task với Id riêng, cùng ProgressKey = `online.seconds`, Target lần lượt 300, 600, 900, 1800, 2700, 3600. Thứ tự danh sách là thứ tự hiển thị.
Game chỉ cần báo số giây thực sự chơi vào manager online:

```csharp
onlineManager.Service.AddProgress("online.seconds", elapsedSeconds);
```

Module không tự đếm thời gian; script của game cần đếm khi app hoạt động, không tính lúc chạy nền và không cộng lại toàn bộ tổng thời gian mỗi lần báo.
Online 12 phút thì mốc 5 và 10 phút đều đủ điều kiện, mốc 15 phút có 720/900. Có thể nhận các mốc theo thứ tự bất kỳ, mỗi mốc một lần trong ngày.
Ads vẫn riêng theo Id: điểm ads cho mốc 5 phút không tăng tiến độ mốc 10 phút. Đặt AllowAds = false nếu chỉ muốn tính thời gian online thật.
Cả hai chế độ vẫn reset mỗi ngày theo giờ máy, gồm cả sao chưa tiêu. Thưởng đã cấp vào wallet không bị reset.
Giữ reference tới từng DailyTaskManager qua SerializeField hoặc truyền từ bên ngoài; manager không dùng singleton Instance.
Đổi Mode hoặc thứ tự config sẽ áp dụng khi khởi tạo service lần tới. Khi chuyển sang FixedMilestones, danh sách được dựng từ cấu hình, tiến độ và lịch sử nhận cùng ngày vẫn được giữ.

## Cấu hình phần thưởng từng nhiệm vụ

Mỗi task có `Rewards` trong Inspector. Ví dụ cùng một task có thể nhận:

- `currency.money`: 100
- `currency.gem`: 5
- `item.ticket`: 1

`RewardStars` vẫn là sao dùng cho mốc đổi thưởng, độc lập với danh sách trên. Đặt bằng 0 nếu task chỉ thưởng tiền/vật phẩm.

Đăng ký nơi cấp thưởng trước khi gọi `manager.ClaimTask(slot, task.Id)`:

```csharp
void OnEnable() => manager.TaskRewardsClaimed += GrantTaskRewards;
void OnDisable() => manager.TaskRewardsClaimed -= GrantTaskRewards;

void GrantTaskRewards(string taskId, IReadOnlyList<TaskReward> rewards)
{
    foreach (var reward in rewards)
    {
        // Ánh xạ reward.Key vào wallet/inventory của game rồi cộng reward.Amount.
    }
}
```

Ví dụ cần `using System.Collections.Generic;` và `using FrameWork.Tasks;`.
Nếu task có Rewards nhưng chưa có callback cấp thưởng, `ClaimTask` trả false và không đánh dấu đã nhận.
Chỉ đăng ký một nơi thực sự cấp thưởng; các callback khác chỉ dùng để hiển thị nếu cần.

Nếu dùng core trực tiếp, gọi `service.Claim(slot, id, out var rewards)`, lưu trạng thái rồi cấp danh sách thưởng khi kết quả là true.
Danh sách được sao chép khi đọc cấu hình và khi trả thưởng, nên UI/game không sửa được cấu hình nội bộ.
Task đã nhận ở save cũ không được cấp lại Rewards sau khi cập nhật cấu hình.
Callback cấp thưởng phải đồng bộ, không ném exception; việc lưu task và wallet vẫn là hai thao tác riêng như phần lưu ý bên dưới.

## Kết hợp gameplay và quảng cáo

Bật `AllowAds` ở task, đặt `ProgressPerAd` và `MaxAdsPerTask`. Ví dụ Target = 10, ProgressPerAd = 3, MaxAdsPerTask = 2: tự làm 4 điểm + xem 2 ads = 10 điểm, đủ điều kiện nhận thưởng.

Gameplay tiếp tục gọi `Service.AddProgress(task.ProgressKey, amount)` như cũ. Tiến độ ads được lưu riêng theo Id, không cộng sang task khác cùng ProgressKey và không truyền sang tier tiếp theo. Số lượt và điểm ads được lưu/load, reset khi đổi ngày. Điểm đã cộng giữ nguyên nếu cấu hình ProgressPerAd thay đổi.

Trước khi mở quảng cáo, chụp dữ liệu của lượt xem:

```csharp
var service = manager.Service;
var task = service.GetTask(slot);
if (task == null || !service.CanWatchAd(slot, task.Id)) return;

int capturedSlot = slot;
string capturedId = task.Id;
string capturedDay = service.DayKey;

// Trong callback SDK xác nhận xem thành công, chạy trên luồng chính:
// Chỉ gọi một lần cho mỗi lượt quảng cáo thành công.
bool applied = service.AddAdProgress(capturedSlot, capturedId, capturedDay);
```

Chỉ chạy dòng AddAdProgress trong callback thành công, không gọi ngay lúc bấm nút.
Callback sai task/ngày, hết lượt, task đủ tiến độ hoặc đã nhận thưởng sẽ bị từ chối.
SDK adapter của game phải bảo đảm mỗi lượt thành công chỉ báo một lần và tránh mở nhiều quảng cáo đồng thời.
`CanWatchAd(slot, id)` dùng để bật/tắt nút ads; `GetAdsWatched(id)` dùng hiển thị số lượt đã xem.
`GetProgress(id)` trả tổng gameplay + ads, giới hạn bằng Target. Đủ tiến độ thì gọi `manager.ClaimTask(slot, id)` để nhận thưởng như thường lệ.
`CompleteTask` chỉ dành cho luật hoàn thành trực tiếp của game, bỏ qua giới hạn ads; không dùng cho quảng cáo bù tiến độ.

## Quy tac

- Rotating: mot slot cho moi ProgressKey. Uu tien tier Target thap nhat; thu tu config quyet dinh key nao duoc len slot truoc.
- Progress cong don cho ca ngay, ke ca task chua hien thi. Tier sau ke thua progress cung key.
- Rotating: claim doi slot ngay lap tuc, uu tien tier tiep theo cung key; UI tu giu data cu neu can animation. Het task thi slot giu task da claim. FixedMilestones giu nguyen tat ca moc sau khi claim.
- Sao la so du luu rieng, khong tinh lai tu reward cua config. Reward lon co the claim lap lai khi du sao.
- Reset toan bo progress, claim va sao vao ngay moi theo gio local. Unity host kiem tra moi giay bang unscaled time va khi resume; API cung tu kiem tra ngay. Day khong phai co che chong gian lan dong ho.
- Giu nguyen y nghia Id/ProgressKey qua cac ban cap nhat. Save version khong ho tro se bi tu choi; JSON loi duoc canh bao va khoi tao lai. Doi schema can migration rieng.
- Save dung PlayerPrefs/JsonUtility, flush khi nhan reward, pause, quit va destroy. Co the mat thay doi gan nhat neu process bi kill truoc flush; goi Save() + PlayerPrefs.Save() o checkpoint cua game neu can.
- RewardClaimed la callback dong bo, can dung mot adapter cap thuong khong throw. Save task va wallet la hai thao tac rieng, khong dam bao giao dich atomic neu crash giua chung. Game co kinh te server/yeu cau exactly-once can xu ly transaction tai game/backend.

## Dung core khong co MonoBehaviour

Tao `DailyTaskService(tasks, slotCount, savedState, todayProvider)`. Nhan snapshot qua `CaptureState()` de luu vao he thong save cua game. Goi `RefreshDay()` tu game loop de UI reset du khong co thao tac. `todayProvider` cho phep game cap ngay theo UTC/server thay vi local.


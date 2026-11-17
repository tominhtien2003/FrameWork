# Notification Badge System

Module `FrameWork.Badges` quản lý chấm đỏ và số lượng thông báo theo cây. Logic game xác định điều kiện nhận thưởng; `BadgeService` quản lý số đếm và thông báo thay đổi; `BadgeView` hiển thị UI.

## Setup nhanh

1. Mở **Tools > FrameWork > Badges > Setup Catalog**. Project đã có catalog mẫu tại `Assets/FrameWork/Badges/Resources/BadgeCatalog.asset`; menu sẽ chọn asset đó.
2. Chọn button hoặc object có `RectTransform`, chạy **GameObject > UI > FrameWork > Add Badge**.
3. Trên `BadgeView`, chọn **Key** trong dropdown, ví dụ `Task`. Menu tạo sẵn `Image` chấm đỏ ở góc trên bên phải; bạn có thể đổi vị trí, kích thước, màu hoặc sprite.
4. Logic game gọi `Badge.Service.SetCount(BadgeKeys.TaskDaily, count)` khi dữ liệu thay đổi.

Không cần đặt Manager badge vào scene. Service mặc định khởi tạo khi được sử dụng lần đầu.

```csharp
using FrameWork.Badges;

// Task hoàn thành và chưa nhận thưởng.
Badge.Service.SetCount(BadgeKeys.TaskDaily, claimableTaskCount);

// Quà miễn phí trong Shop có thể nhận.
Badge.Service.Set(BadgeKeys.ShopFreeGift, canClaimFreeGift);

// Lớp tiện dụng này chuyển tiếp tới cùng Badge.Service.
Badge.Set(BadgeKeys.ShopFreeGift, canClaimFreeGift);
```

Catalog mặc định có `Task/Daily`, `Task/Weekly`, `Shop/FreeGift`, `Mail` và `OnlineReward`. Node cha được tạo tự động. Khi `Task/Daily` hoặc `Task/Weekly` có số đếm lớn hơn 0, `Task` cũng sáng. Khi cả hai bằng 0, `Task` tắt.

## Khi nào cập nhật

Cập nhật sau khi tải dữ liệu, khi nhiệm vụ hoàn thành, sau khi nhận thưởng thành công, hoặc khi trạng thái quà thay đổi. UI mở sau vẫn nhận ngay trạng thái hiện tại. `BadgeView` đăng ký trong `OnEnable` và hủy đăng ký trong `OnDisable`; không kiểm tra mỗi frame.

Mỗi key lá nên có **một nguồn chịu trách nhiệm ghi**. Nếu nhiều tính năng cùng ảnh hưởng một badge, tạo các key con riêng và để cha tổng hợp. Gọi `SetCount` với số lượng tuyệt đối; không cần cộng hoặc trừ thủ công. Gọi lại cùng giá trị không phát thông báo thừa.

`SelfCount` là số đếm trực tiếp của node. `TotalCount` gồm `SelfCount` và tổng các node con; số hiển thị giới hạn ở `int.MaxValue`. Trong cách dùng thông thường, chỉ ghi vào node lá để tránh đếm trùng. Service chạy trên luồng chính của Unity.

## Nối DailyTaskManager có sẵn

Component tùy chọn `DailyTaskBadge` giúp nối bảng nhiệm vụ hiện có mà không cần viết updater riêng:

1. Gắn **FrameWork > Badges > Daily Task Badge** lên object gameplay luôn hoạt động.
2. Gán **Manager** là `FrameWork.Tasks.DailyTaskManager`. Nếu ở cùng object, component tự tìm manager.
3. Chọn **Key**, mặc định `Task/Daily`. `BadgeView` trên button Task có thể chọn key cha `Task`.

Adapter nghe `DailyTaskManager.Changed`, đếm các slot hiện có mà `CanClaim(slot, task.Id)` trả về `true`, rồi cập nhật service. Khi bật component, adapter khởi tạo service của manager nếu cần và đồng bộ ngay. Bảng Daily hoặc bảng online dùng `DailyTaskManager` đều có thể chọn key phù hợp.

Adapter chỉ đếm thưởng nhận được từ các nhiệm vụ đang hiển thị. Nó không tính thưởng đổi sao của bảng. `BadgeService` cũng không tự biết điều kiện thưởng Shop, Mail hoặc thời gian online; mỗi tính năng cần cập nhật key tương ứng.

Giữ adapter hoạt động cùng manager, không gắn vào panel thường xuyên đóng. Tắt adapter chỉ dừng theo dõi, không xóa badge toàn cục. Có thể gọi `DailyTaskBadge.Refresh()` sau khi chủ động nạp lại dữ liệu.

## Đổi key và sinh code

Sửa danh sách **Paths** trong catalog rồi bấm **Generate Keys**. Ví dụ `Task/Daily` sinh `BadgeKeys.TaskDaily`; các key cha cũng được sinh. File kết quả nằm tại `Assets/FrameWork/Badges/Generated/BadgeKeys.cs`.

Path dùng các đoạn identifier ASCII, phân cách bằng `/`; ví dụ `Shop/FreeGift`. Không dùng dấu cách, dấu gạch ngang, đoạn rỗng hoặc đoạn bắt đầu bằng chữ số. Công cụ báo lỗi nếu path trùng hoặc nhiều path sinh cùng tên hằng số.

Đổi hoặc xóa key không tự di chuyển dữ liệu hay sửa tham chiếu cũ. Inspector của `BadgeView` hiển thị **Missing** để bạn chọn lại. Cập nhật code dùng hằng số cũ, kiểm tra prefab và scene, rồi sinh lại keys. `DailyTaskBadge` dùng path mẫu `Task/Daily` làm giá trị Inspector ban đầu, không phụ thuộc hằng số sinh tự động; nếu bỏ path này khỏi catalog, chọn lại **Key** trên adapter.

API tiện dụng, dropdown và debugger dùng asset có resource path `BadgeCatalog`. Chỉ giữ một catalog mặc định tại resource path này. Catalog khác có thể tạo service độc lập.

## Hiển thị số lượng

Trong `BadgeView`, chọn **Number** hoặc **Dot And Number**, rồi gán **Count Label** là `TMP_Text` nằm bên trong **Visual Root**. Tạo label TextMeshPro như UI thông thường; nhập TMP Essentials nếu project chưa có.

`Max Count` mặc định là 99; số lớn hơn hiển thị `99+`. Chế độ **Dot** ẩn label và hiện background. **Number** hiện label, đồng thời tắt component `Image` trên **Visual Root** để chỉ hiện số. **Dot And Number** hiện cả background và label. Bạn có thể chỉnh sprite, kích thước và label trong prefab theo giao diện game.

`BadgeView` phải nằm trên button hoặc object cha. **Visual Root** phải là object con riêng biệt, không phải object chứa `BadgeView`, để tắt chấm đỏ không tắt luôn nơi lắng nghe thay đổi.

## Dot và pool

Dot là `Image` tạo sẵn trong prefab. Runtime chỉ bật/tắt visual, không tạo dot mới và không cần pool riêng.

Nếu list Task đã dùng pool, dot đi cùng mỗi item. Khi tái sử dụng item, gọi `view.Bind(key, service)` để đổi key. `OnDisable` hủy đăng ký tự động. Nếu trả item vào pool mà vẫn giữ object hoạt động, gọi `view.Unbind()`.

## Dùng service độc lập

Code có thể giữ hoặc nhận `BadgeService` qua constructor thay vì phụ thuộc API static:

```csharp
using System;
using FrameWork.Badges;

var service = new BadgeService(new[] { "Task/Daily", "Task/Weekly" });
IDisposable subscription = service.Subscribe("Task", state =>
{
    UnityEngine.Debug.Log(state.TotalCount);
});

service.SetCount("Task/Daily", 3);
view.Bind("Task", service);

// Khi đối tượng theo dõi không còn được sử dụng.
subscription.Dispose();

// Chủ sở hữu dispose service sau khi các consumer kết thúc sử dụng.
service.Dispose();
```

`Subscribe` gửi trạng thái ngay khi đăng ký; truyền `notifyImmediately: false` nếu không cần. `BadgeView.Bind(key)` dùng service mặc định; `BadgeView.Bind(key, service)` dùng service được truyền vào. Service độc lập không chia sẻ dữ liệu với `Badge.Service`.

Không gọi `Dispose()` trên `Badge.Service` dùng chung; dùng `Badge.Reset()` để xóa trạng thái. Chỉ chủ sở hữu service độc lập mới gọi `Dispose()`.

## Logout và Play Mode

Gọi `Badge.Reset()` hoặc `Badge.Service.Reset()` khi logout để xóa số đếm nhưng giữ các subscription đang hoạt động. Sau đó tải dữ liệu tài khoản mới và để các nguồn cập nhật lại badge. Dừng nguồn dữ liệu của tài khoản cũ trước khi reset để tránh ghi lại trạng thái cũ.

Badge không tự lưu dữ liệu. Trạng thái suy ra được từ Task, Shop hoặc Mail nên tính lại từ dữ liệu gốc. Trạng thái “đã xem” cần lưu riêng trong tính năng tương ứng.

Khi bắt đầu Play Mode, service static cũ được dispose và xóa. Với service mặc định, `BadgeView` hoạt động tự bind lại sau khi scene tải, kể cả khi tắt cả **Domain Reload** và **Scene Reload**. `DailyTaskBadge` hoạt động cũng tự kết nối và gửi lại số đếm. Các updater tự viết phải gửi lại trạng thái khi bắt đầu phiên Play mới; service độc lập do code game tạo và quản lý vòng đời.

## Debug

Mở **Tools > FrameWork > Badges > Debugger** trong Play Mode để xem `SelfCount`, `TotalCount` và trạng thái từng key. Key không tồn tại, catalog sai hoặc cấu hình visual thiếu được báo rõ trong Console/Inspector. Module không tự sửa điều kiện nhận thưởng của tính năng game.

## Nối DailyLoginManager

1. Gắn **FrameWork > Badges > Daily Login Badge** lên object luôn hoạt động, tốt nhất cùng object với `DailyLoginManager`.
2. Gán **Manager**; nếu cùng object, component tự tìm manager khi để trống.
3. Chọn **Key** là `Task/DailyLogin`, đã có trong catalog hiện tại. Với catalog khác, thêm đường dẫn này hoặc chọn một key lá có sẵn.
4. Trên button đăng nhập, gắn `BadgeView` và chọn `Task/DailyLogin`. Button Task tổng có thể chọn key cha `Task`.

`DailyLoginBadge` đọc `DailyLoginManager.Service.CanClaim` khi bật component và mỗi lần manager phát `Changed`. Có thưởng đăng nhập để nhận thì số đếm là 1; nhận xong là 0. Sang ngày mới, manager hiện có kiểm tra ngày và phát sự kiện để badge sáng lại. Adapter không thêm vòng lặp kiểm tra mỗi frame.

Adapter không cấp thưởng hoặc tự gọi `Claim`. Game vẫn phải nối `DailyLoginManager.RewardsClaimed` với nơi cấp thưởng như trước. Tắt adapter chỉ ngừng theo dõi, không xóa badge; bật lại sẽ đồng bộ trạng thái hiện tại. Khi tắt cả Domain Reload và Scene Reload, adapter đang hoạt động tự kết nối lại vào phiên Play mới.

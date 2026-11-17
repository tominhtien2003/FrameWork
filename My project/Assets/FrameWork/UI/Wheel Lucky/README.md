# Lucky Wheel Simple

`PopupWheelLuckySimple` kế thừa `UIPopup`. Không phụ thuộc SDK quảng cáo hoặc wallet cụ thể.

## Cấu hình

1. Create > FrameWork > Lucky Wheel > Config. Đặt SaveKey riêng cho mỗi vòng quay.
2. Trong Inspector mặc định, đặt Size của danh sách Slots bằng số ô muốn có: các ô chia đều 360°. Slots chứa Title, Icon, Weight và Rewards (`TaskReward`). Weight = 0 loại ô khỏi kết quả; đặt 1 cho mọi ô để cơ hội bằng nhau.
3. Góc tính theo chiều kim đồng hồ, 0° ở phía trên của hình vòng quay. Mỗi ô rộng 360° / Slots.Count. Khoảng góc của ô i là [AngleOffset + i × SlotAngle, AngleOffset + (i + 1) × SlotAngle). AngleOffset căn ranh giới ô đầu tiên với hình nền. Không cần custom Editor.
4. FreeSpins là số lượt miễn phí. ResetFreeSpinsDaily mặc định tắt (cấp một lần); bật để reset mỗi ngày lịch theo giờ máy. HasAds cho phép xem quảng cáo sau khi hết free.
5. Gán Config, WheelRoot (hình vòng quay), PointerRoot (mốc đầu kim cố định), SpinButton. SpinLabel không bắt buộc. SlotPrefab tùy chọn để tự tạo icon/tên từng ô; scene mẫu dùng Item.prefab hiện có. Prefab có pivot dưới ở tâm vòng quay, nội dung kéo dài lên trên. Khi đổi config lúc runtime, gọi RebuildSlots khi không quay.

WheelRoot phải có pivot ở tâm, không chứa kim hoặc nút quay. PointerRoot phải nằm ngoài tâm. Không thay đổi vị trí kim, bố cục hoặc config trong lúc quay. Hình nền phải có số ô tương ứng config; module chia góc logic, không vẽ lại sprite. SlotPrefab là `ItemWheelLuckyView : PoolItem`; kéo Image vào `icon`, TextMeshProUGUI vào `txtItem`. `Bind` gán Icon/Title từ config; Icon trống thì ẩn Image. Popup dùng `ComponentPool<ItemWheelLuckyView>` để tái sử dụng các ô khi RebuildSlots, chỉ tạo lại pool khi tăng sức chứa hoặc đổi prefab/root.

Scene ví dụ đã nối Main làm WheelRoot, Arrow làm PointerRoot, Btn Gacha và config 8 ô. Phần thưởng mẫu cần đổi theo game. Popup dùng Show()/UIManager theo framework hiện có.

## Cấp thưởng và Ads

Game đăng ký trước khi mở popup, gọi RefreshUI sau khi thay adapter:

```csharp
private void OnEnable()
{
    wheel.RewardsClaimed += GrantRewards;
    wheel.RefreshUI();
}

private void OnDisable()
{
    wheel.RewardsClaimed -= GrantRewards;
}

private void GrantRewards(int slotIndex, IReadOnlyList<TaskReward> rewards)
{
    foreach (var reward in rewards)
    {
        // Gọi API wallet/inventory thật theo reward.Key và reward.Amount.
    }
    // Lưu wallet/inventory của game.
}

```

Ví dụ cần `using System;`, `using System.Collections.Generic;`, `using FrameWork.Tasks;` và trường `PopupWheelLuckySimple wheel`.

Chỉ đăng ký một adapter cấp thưởng đồng bộ, không ném exception. Không có adapter vẫn quay nhưng không cộng vào wallet. Lượt Ads hiện quay ngay; chỉ log Watch Ads Wheel Lucky trong UNITY_EDITOR. Không có tích hợp hoặc xác nhận quảng cáo thật, kể cả trong bản build.

Khi bắt đầu quay, kết quả được chọn theo Weight và lượt free được lưu bằng PlayerPrefs. Vòng quay giảm tốc bằng unscaled time và dừng giữa ô đã chọn. `GetCurrentSlotIndex()` đọc ô theo vị trí kim; `RewardsClaimed` dùng để cấp thưởng và chạy hiệu ứng/hiện kết quả khi quay xong.

Đang quay sẽ chặn nút quay và RequestClose. Nếu game chủ động Hide, disable hoặc destroy popup, vòng quay chốt về góc đích và gọi adapter đã chụp lúc bắt đầu đúng một lần trong phiên. Giữ adapter/wallet sống đến khi lượt quay hoàn tất.

PlayerPrefs và wallet không phải transaction: tắt ứng dụng/crash giữa lưu lượt và cấp thưởng có thể mất lượt. Module này không cung cấp chống gian lận hay khôi phục lượt đang quay sau crash. Daily reset dùng giờ máy, không phải giờ server. Chỉ dùng một popup hoạt động cho mỗi SaveKey.

## API thường dùng

- `Spin()`: gọi từ nút hoặc code, tự dùng free trước rồi Ads.
- `CanStartSpin`: kiểm tra hiện tại có được bắt đầu quay không.
- `RemainingFreeSpins`: số lượt miễn phí còn lại.
- `RequiresAds`: hết free và HasAds được bật; dùng để hiển thị icon Ads.
- `IsBusy`: đang quay.
- `LastResultIndex`: ô kết quả được chọn, ban đầu -1.
- `GetCurrentSlotIndex()`: ô đang nằm dưới kim.
- `RewardsClaimed`: nơi game cộng thưởng thật khi quay hoàn tất.
- `RefreshUI()`: cập nhật nút, text và icon Ads.
- `RebuildSlots()`: dựng lại các item từ pool sau khi đổi config, khi không quay.

Gán `iconAdsButtonGacha` là Image riêng của icon Ads, không phải Image nền nút. Popup tự tìm TMP_Text dưới SpinButton một lần nếu SpinLabel chưa gán. Khi popup bật, nút và text được khởi tạo dù không dùng UIManager. Animation không tạo allocation mỗi frame; snapshot phần thưởng và cập nhật text/lưu lượt vẫn có allocation khi bắt đầu/kết thúc lượt.
Cấu hình và reference bắt buộc được kiểm tra khi khởi tạo hoặc gọi RebuildSlots. Tổng trọng số và khóa PlayerPrefs được lưu lại, không duyệt Slots khi RefreshUI/kiểm tra lượt quay. Nếu sửa Slots, Weight, Rewards, SaveKey hoặc reference lúc runtime, gọi RebuildSlots rồi RefreshUI khi không quay. Không thay đổi config hoặc hủy WheelRoot/PointerRoot trong lúc đang quay.

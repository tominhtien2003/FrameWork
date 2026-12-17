# Inventory

Dùng một InventoryService cho mỗi profile, trên main thread. Khóa lưu phải khác khóa manager và mọi hậu tố của nguồn thưởng. Khóa item phân biệt chữ hoa và chữ thường.

```csharp
var limits = new Dictionary<string, int> { ["coin"] = int.MaxValue, ["gem"] = 99 };
var inventory = new InventoryService("player.1.inventory", 20, limits);
if (inventory.TryAdd("gem", 100))
    Debug.Log(inventory.UsedSlots); // 2 nếu kho ban đầu trống
if (inventory.TrySpend("gem", 2))
    Debug.Log(inventory.GetAmount("gem"));
```

- Số slot của từng loại bằng số lượng chia giới hạn stack, làm tròn lên. Hết item thì trả slot. Gọi GetAmount để đọc mà không thay đổi kho.
- Thêm và tiêu từ chối số không dương, item lạ, vượt giới hạn int, thiếu số dư, thiếu slot và bản ghi đã bị instance khác cập nhật. Tải lại bằng constructor sau khi thay profile. Changed phát sau khi lưu. Không gọi ghi lồng trong Changed.
- Snapshot JSON version 1 lưu số lượng và biên nhận cùng một khóa PlayerPrefs. Ghi có cấp phát và gọi Save. Dùng cho giao dịch, tránh ghi mỗi frame. Không ghi thêm vào DataController.UserMoney nếu coin đã thuộc Inventory.
- Giữ catalog tương thích khi cập nhật game. JSON hỏng, thiếu item trong catalog hoặc đổi giới hạn khiến kho cũ vượt capacity sẽ báo InvalidOperationException và giữ dữ liệu cũ. Sao lưu và chuyển đổi profile trước khi thay schema.
- Xem [Reward System](../Rewards/README.md) để cấp nhiều item cùng giao dịch.
TryExchange ghi số dư và đơn cùng snapshot. Dành fw.exchange/ cho giao dịch. Mỗi nguồn giữ kỳ gần nhất và ID tăng liên tiếp từ 1. Kỳ cũ hoặc ID lặp trả false. Không dùng bản cũ ghi lại snapshot có kỳ vì bản cũ không giữ trường period.

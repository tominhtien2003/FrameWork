# Stat System

Thêm **FrameWork > Stat Block** vào nhân vật. Mặc định có speed bằng 10. Trong Definitions, dùng mã duy nhất, phân biệt chữ hoa và chữ thường. Min và Max giới hạn kết quả cuối.

```csharp
var stats = GetComponent<FrameWork.StatBlock>().Stats;
int shoes = stats.AddFlat("speed", 5, "shoes");
stats.AddPercent("speed", 20, "boost", seconds: 15);
Debug.Log(stats.Get("speed")); // 18
// Khi tháo giày
stats.Remove(shoes);
```

Cộng giá trị cố định vào chỉ số gốc, nhân với (1 + tổng phần trăm / 100), rồi nhân từng hệ số Multiply. Dùng ClearSource để gỡ cả nhóm. Thời hạn 0 giữ hiệu ứng đến khi gỡ. Stat Block tự đếm thời gian. Bật Unscaled Time nếu buff vẫn hết hạn khi tạm dừng. Khi tự tạo StatService, gọi Define trước khi dùng và Tick mỗi khung hình.

Gán Movement để điều chỉnh tốc độ theo tỷ lệ speed / Reference Speed. Để Targeting đọc tỷ lệ máu, thêm hp trong Definitions, đặt Max và Max Health phù hợp rồi gán ScanTarget. Thử trong **SceneExample/Game Systems Playground.unity**.

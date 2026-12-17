# Framework 2.3 — kiểm tra từng giai đoạn ngày 17/12/2026

Unity 6000.3.29f1 trên Windows, bản sao Assets của My project, ZString bật. Kiểm thử lại sau khi sửa lỗi, chỉ chuyển giai đoạn khi bộ test của giai đoạn đó đã đạt. Dấu gạch chỉ bộ không chạy ở mốc đó.

| Mốc | Edit Mode | Play Mode | Phạm vi |
| --- | ---: | ---: | --- |
| 1.4 | 119/119 | 163/163 | SaveKey, nhập dữ liệu, sửa API Unity 6.3 và chạy test importer |
| 1.5 | 131/131 | — | Bảng dữ liệu, kiểm tra trước build, roundtrip, sinh ID và diff |
| 1.6 | — | 169/169 | Sát thương, hồi sinh, mana, hồi chiêu và tương tác lồng nhau |
| 1.7 | — | 174/174 | XP, pity, nâng cấp, mua bán, đơn cũ và kỳ cũ sau reload |
| 1.8 | — | 180/180 | Nhánh nhiệm vụ, giới hạn thưởng, chế tạo, khôi phục hàng đợi |
| 1.9 | 132/132 | 188/188 | 10.000 trận, Wheel, random state, importer |
| 2.0 | 140/140 | — | Sinh DemoRunner, chạy test sinh ra, kiểm tra thay module qua PowerShell |
| 2.1 | 148/148 | — | Phân công, ngữ cảnh, marker và sinh test chưa xác minh |
| 2.2 | 155/155 | 199/199 | Sinh 7 bộ mẫu, chạy prefab, thử thắng và thua |
| 2.3 | 157/157 | 202/202 | Release Check, percentile, đọc CSV có nháy, chống nhận liên tục khi online |

Tổng cuối bao gồm 8 test Edit Mode từ game sinh tạm và 1 test Play Mode tạm khởi tạo bảy prefab. Các lượt chạy lặp lại test cũ. Không cộng các hàng để suy ra số test riêng biệt.

## Phạm vi sử dụng

- Các mẫu là vòng chơi ngắn, dùng IMGUI và dữ liệu demo. Tạo bằng Tools/FrameWork/Game Generator khi cài Features. Cần tích hợp giao diện, nội dung và backend của từng game.
- Dùng thử migration trên bản sao dữ liệu. Chưa có bộ dữ liệu người chơi thật. ImportLegacy là thao tác chủ động, không chuyển mọi PlayerPrefs sang SaveService.
- Không có thiết bị Android kết nối trong lần kiểm tra ADB. Chưa đo Player trên máy thật, chưa thử provider Ads và IAP thật, chưa thử tắt tiến trình trên thiết bị. Chưa xác minh toàn bộ thao tác giao diện thủ công hay mọi tổ hợp UPM và Unity khác.

## Android

Đã build Development APK ARM64 IL2CPP trên bản sao với Target SDK 36, bảy scene mẫu và DeviceBenchmark ở scene đầu. AndroidProbe.Run trả Succeeded, tệp 54.007.062 byte. Đã kiểm tra lib/arm64-v8a/libil2cpp.so, libunity.so và apksigner verify xác nhận chữ ký v2. Báo cáo sau build khớp kích thước tệp thực. Đây là chữ ký thử.

Unity 6.3 chặn build vì URP đang bật chế độ tương thích. Đã thêm URP_COMPATIBILITY_MODE vào define Android trong My project, giữ nguyên các define khác. ARM64, IL2CPP, application ID thử, target SDK và danh sách scene thử chỉ đặt trên bản sao. Không đổi cấu hình ký project chính. Dùng Release Check trước khi chọn cấu hình game phát hành.
Chạy lại Editor với Android là build target sau sửa báo cáo. Edit Mode 157/157, Play Mode 202/202. Đối chiếu SHA-256 khớp 339 file C#, asmdef, asmref và JSON của framework. Đã dọn project và đầu ra tạm.

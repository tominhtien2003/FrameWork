# Đo context Unity ngày 23/12/2026

## Cập nhật sau rà soát 33 câu

Đây là lần đo sau hai đợt tối ưu bên dưới. Chạy lại Test-Context.ps1 -Levels trên cùng project trước và sau khi sửa bộ tra cứu. Không sửa bộ câu, đáp án hay cách chấm. Bộ 100 câu đã được dùng để tìm lỗi nên từ đây là bộ hồi quy. SHA256 của Test-ContextHoldout.json là BB9947A1FFB2C0D19E1FB797734239D5A3A800436C2F1881134CC5798EC273A1.

| Chỉ số | Trước | Sau |
|---|---:|---:|
| Khớp chính xác 120 câu cũ | 120 | 120 |
| Khớp chính xác 100 câu mới | 67 | 100 |
| Lượt module trong 220 câu | 291 | 268 |
| Token Compact, 120 câu cũ | 5.736 | 5.706 |
| Token Compact, 100 câu mới | 5.689 | 4.923 |
| Token Compact, tổng | 11.425 | 10.629 |
| Token Summary, tổng | 6.338 | 6.125 |

Đếm bằng tiktoken 0.14.0, o200k_base. Từng câu giữ nguyên mức kiểm tra và WAIT. Kiểm tra đường dẫn API, Agent 50/50, UnitySkills 34/34, Context 16/16 và Edit Mode 35/35 trên bản sao Installer Unity 6000.6.9f1 đều đạt. Trên 10 câu thăm dò khác sau khi rà thêm cách diễn đạt, module đầu đúng 10/10, khớp chính xác 7/10. Ba câu còn dư GameTime, Movement hoặc Features. Kết quả hồi quy không đại diện cho mọi câu mới.

Trong KnowledgeHints.txt và Capabilities.txt, `~` đánh dấu từ bối cảnh, kể cả khi từ đó trùng tên module. `A & B` cần cả hai cụm trong cùng đoạn, không quy định thứ tự. Dấu chấm, chấm hỏi, chấm than, chấm phẩy, xuống dòng và dấu gạch chéo ngăn đoạn. Ví dụ, giờ đi cùng ngoại tuyến gợi ý GameClock. Không đọc đề hoặc đáp án từ mã định tuyến.

Hai bộ có nhãn khác nhau cho mũi tên ngoài camera. Câu cũ về đồng đội ra ngoài khung hình vẫn tra Indicator theo cụm mô tả hiển thị. Câu đặt mũi tên tra ArrowIndicator. Khi triển khai phải kiểm tra hành vi thật. IndicatorManager ẩn nút ngoài khung hình, còn ArrowIndicator.Track và Untrack quản lý mũi tên chỉ hướng.

## Mốc trước rà soát

## Phạm vi

Hai đợt thay đổi công cụ AI. Không thay runtime, prefab, scene, chính sách Production hay số agent. Chưa phát hành ZIP. Dùng số phiên bản 2.11.0 trong bản sao thử để kích hoạt nhánh nâng cấp của Setup. ZIP 2.10.1 giữ nguyên.

## Số đo

Dùng tiktoken 0.14.0, bảng mã o200k_base, encode_ordinary trên từng mẫu rồi cộng. Đây là token của văn bản đo, không gồm tin nhắn hệ thống, lời gọi công cụ, dữ liệu cache phía dịch vụ, suy luận hay chi phí thanh toán. Không cộng các hàng vì chúng mô tả các cách dùng khác nhau.

| Mẫu | Trước | Đợt 1 | Đợt 2 | Giảm cuối |
|---|---:|---:|---:|---:|
| Khởi động, AGENTS.md và tài liệu bắt buộc | 20.823 | 2.394 | 2.528 | 87,9% |
| Assist mặc định, 120 câu cũ | 8.680 | 5.736 | 5.736 | 33,9% |
| Assist mặc định, 100 câu độc lập | 8.844 | 5.689 | 5.689 | 35,7% |
| Assist mặc định, cả 220 câu | 17.524 | 11.425 | 11.425 | 34,8% |
| Chỉ định tuyến 220 câu, Summary | 17.524 | — | 6.338 | 63,8% |
| Đọc 8 API, từ toàn tệp sang đoạn liên quan | 20.980 | — | 8.986 | 57,2% |

Khởi động dùng START thay cho tổng quan có cả lịch sử. Đợt 2 tăng nhẹ vì thêm hướng dẫn bàn giao. Khi cần tài liệu chi tiết, người dùng vẫn phải tính phần đọc thêm. Hai trong tám tệp C# có chỉ thị biên dịch nên công cụ trả toàn văn. Mẫu API gồm cả tiêu đề, hash và dòng liên quan, không tính thêm nơi gọi hay lần mở rộng. Chưa đo mức tiết kiệm của phiên phát triển trọn vẹn. Cache chỉ tránh phân tích lại cấu trúc tệp. Không tính cache là token tiết kiệm.

## Kiểm thử

- 220 kế hoạch JSON trước, sau đợt 1 và sau đợt 2 giống từng byte. SHA256 của plans.json là 5434B862673D13FD988B4C1B89EDC84087631E403257F2776D03461952A53612. Full giống đầu ra gốc trên 220 câu. 46 câu Production giữ nguyên ở cả ba chế độ. Cảnh báo CONFLICT và unresolved vẫn hiển thị.
- Bộ cũ khớp đúng 120/120. Bộ mới do QA soạn độc lập gồm 75 câu đơn, 25 câu đa ý. Cả ba lần đều khớp đúng 67/100, đủ module 88/100. Còn 21 câu đủ nhưng thừa và 12 câu thiếu ít nhất một module. Không chỉnh từ khóa theo bộ mới.
- 16 kiểm tra Context và Report, 34 kiểm tra UnitySkills, Test-FrameWorkImport và Test-AISetup đạt. Unity 6000.6.9f1 Edit Mode trên bản sao Installer đạt 33/33 thuộc KnowledgeTests, AgentTests và WorkflowTests. Không mở hoặc nâng phiên bản project gốc 6000.3.29f1. Đã thử thêm truy vấn MovementController.MoveTo và đọc đoạn source khi cài UPM nhúng. Chưa chạy Play Mode hay build thiết bị.
- Đối chiếu 954 tệp nguồn FrameWork ngoài Tools/Installer với bản chụp trước thay đổi, hash không đổi. Nâng cấp từ 2.10.1 và cài lại trên project mẫu giữ 765 tệp ngoài Installer và chỉ mục cài đặt, cùng ghi chú AGENTS, bộ nhớ PROJECT, cấu hình skills. Định tuyến sau nâng cấp 120/120, Agent 50/50.

## Dùng công cụ từ gốc Unity

```powershell
$t = 'Assets/FrameWork/Tools/Installer'
& "$t/Assist.ps1" 'tìm mục tiêu gần nhất' -Detail Summary
& "$t/Assist.ps1" 'tìm mục tiêu gần nhất' -Detail Full
& "$t/Context.ps1" -Source Movement/MovementController.cs -Member MoveTo
& "$t/Report.ps1" -LogPath Logs/Editor.log
```

Chọn một mức Assist phù hợp, không gọi tuần tự cả ba. Compact là mặc định. Summary chỉ chọn module và API. Full khôi phục dạng văn bản trước tối ưu. JSON, Map và quy trình kiểm chứng giữ nguyên. Đọc đầy đủ diff trước bàn giao, dùng Report cho log lặp hoặc patch đã lưu. Report không thay thế kết quả NUnit. Thêm -Full để đọc log gốc.

Context nhận đường dẫn tương đối trong FrameWork hoặc bắt đầu bằng Assets/ hay Packages/. Tên Member phân biệt hoa thường. Roslyn trả các khai báo cùng tên trong tệp và số dòng liên quan, không phân tích luồng gọi xuyên tệp. Dùng -Full để đọc toàn văn. Kiểm tra thêm dependency, lifecycle, nơi gọi, partial và test. Khi thiếu parser, có lỗi cú pháp, chỉ thị điều kiện hoặc không tìm thấy member, công cụ tự mở toàn tệp.

Bàn giao giữa agent gồm kết luận, đường dẫn, member, SHA256 và test đã chạy. Truyền lại -ExpectedHash kèm mã nhận được. WAIT khi nội dung thay đổi. Hash tính trên văn bản đọc được của một tệp, không thay thế việc xác minh các dependency. Cache dùng chung trong Library/FrameWorkContext chỉ lưu vị trí và tên khai báo, xác thực nội dung, phiên bản script và PowerShell mỗi lần đọc. Dùng -NoCache để bỏ qua. Không chia sẻ cache qua mạng.

## Tái đo từ gốc repo

Dùng PowerShell 7 mới cho mỗi phiên bản. Chạy trên bản sao, dùng đường dẫn đầu ra chưa tồn tại ngoài Assets. Kết quả chứa đường dẫn và mã nguồn cục bộ. Không commit dữ liệu mẫu sinh ra.

```powershell
pwsh -NoProfile -File Test-Context.ps1 -ProjectPath 'My project' -Output "$env:TEMP/fw-context-after" -Levels
python Measure-Context.py "$env:TEMP/fw-context-after"
pwsh -NoProfile -File 'My project/Assets/FrameWork/Tools/Installer/Tests/ContextTests.ps1'
```

Cài tiktoken 0.14.0 trong môi trường Python riêng khi cần đo. Để đo bản cũ, trỏ ProjectPath và Docs đến bản chụp Unity và gốc repo tương ứng, bỏ -Levels. So sánh plans.json bằng Get-FileHash. Test-Context.ps1 đồng bộ Knowledge như Assist. Dùng cùng mã nguồn, cấu hình skill và bộ câu hỏi cho các lần đo.

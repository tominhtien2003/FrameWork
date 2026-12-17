# Framework Hub 2.3.0

## Kiểm tra dữ liệu thưởng

Tools/FrameWork/Health Check quét cả object inactive trong các scene đang tải, kể cả template. DailyLogin, DailyTask và Wheel cần config và SaveKey riêng. Kiểm tra cả hậu tố .pending, .sequence và riêng Wheel có .used, .day. Báo cáo chỉ đọc. Xác nhận các instance thực sự chạy cùng lúc trước khi đổi khóa và lập kế hoạch chuyển dữ liệu cũ.

## AI Agents

1. Trong project Unity đích, mở **Tools → FrameWork → Framework Hub → AI Agents**. Chọn MobileGame (15 vai trò), Core (4 vai trò gốc), Gameplay, Release hoặc Custom. Lead vẫn là người điều phối, không phải vai trò thứ 16 cần cài.
2. Bấm **Validate** hoặc **Preview** trước khi **Install / Update**. Hub ghi vào thư mục Unity có Assets và ProjectSettings: các vai trò ở .codex/agents, dấu vết quản lý ở ProjectSettings/FrameWorkAgents.txt. Với repo này, phiên Codex ở thư mục cha đã có sẵn 15 vai trò; không cần cài trùng vào My project để dùng phiên đó.
3. Có thể bật cập nhật bảng phân công trong vùng FRAMEWORK_AGENTS của AGENTS.md. Hub không đụng phần ngoài vùng đó và từ chối nếu marker trùng, không hợp lệ hoặc chồng vùng Coding Rules. Tắt tùy chọn để không ghi AGENTS.md. Preset chỉ chọn file cập nhật, không gỡ file hoặc vai trò đã cài khỏi bảng phân công. Nếu xóa file vai trò bằng tay, lần cập nhật bảng tiếp theo sẽ không liệt kê vai trò đã mất.
4. Bốn bản agent gốc của repo được nhận diện và giữ nguyên nội dung. File tự chỉnh, trùng tên trong thư mục agent hoặc thay đổi từ lúc Preview sẽ chặn thao tác thay vì bị ghi đè. File quản lý được thay thế có bản sao ở .ai/AgentBackup-*. Xem Preview lại sau khi xử lý xung đột.
5. Mở phiên Codex mới ở đúng workspace vừa cài. Bảng giúp Lead chọn vai trò để tự phân công nếu host hỗ trợ agent; không chạy model hoặc tự tạo agent từ Unity. Lead vẫn duyệt kết quả, quản lý file và chạy kiểm thử.

### Kiểm thử AI Agents ngày 17/12/2026

Windows Unity 6000.6.9f1. Ba mốc trước đạt 100/100, 104/104 và 107/107 Edit Mode; cả ba đều đạt 163/163 Play Mode. Bản cuối qua **112/112 Edit Mode, 163/163 Play Mode** (Assets) và **43/43 Edit Mode (42 test Hub và 1 test tích hợp cài từ bốn agent gốc)** (UPM nhúng bỏ ZString). PowerShell Installer đã qua hồi quy. Đã phân tích TOML của đủ 15 vai trò trong repo và 15 template Hub. Codex CLI đọc được cấu hình workspace, nhưng giao diện đọc cấu hình không liệt kê danh mục vai trò, nên chưa xác nhận gọi từng vai trò trong phiên thật. Chưa thử giao diện bằng tay hoặc Unity 6000.3.29f1.

## Coding Rules

1. Mở Tools → FrameWork → Framework Hub → Coding Rules. Chọn Default, Mobile, Hyper Casual, Casual, Survival, RPG hoặc Custom. Preset gợi ý trọng tâm review, giữ prefix, namespace và nội dung riêng. Chọn preset chuẩn sẽ bật lại các nhóm, đặt lại quy tắc field và region.
2. Chỉnh prefix class, namespace, region, cách đặt tên field, ngôn ngữ comment và tooltip. Nhập quy tắc riêng dưới dạng văn bản. Validate kiểm tra cấu hình. Preview JSON xem bản đang chỉnh. Apply lưu ProjectSettings/FrameWorkCoding.json. Import đọc JSON vào bản nháp, cần Apply để lưu. Export ghi JSON dùng lại ở game khác. Cấu hình lỗi sẽ khóa Apply cho tới khi import bản hợp lệ. Khi ghi đè có bản sao .bak cạnh file.
3. Chọn AI Documentation sau khi Apply để xuất 12 tài liệu trong .ai/Framework/CodingRules. Kiểm tra hai vùng FRAMEWORK_RULES của AGENTS.md và FRAMEWORK_STYLE của .editorconfig. Các section có sẵn của game tiếp tục được ưu tiên. Phạm vi định dạng là Assets/0_Game/**/*.cs. IDE không phân biệt được SerializeField nên chỉ xuất quy tắc private field khi hai cách đặt tên trùng nhau. Văn bản riêng hướng dẫn AI, không tự chuyển thành mã analyzer.
4. Script Template dùng bản đang chỉnh. Chọn Component, Config, Service hoặc Plain, nhập tên chưa có prefix, xem trước rồi tạo trong Assets/0_Game/Scripts. Service cần Core và phải đăng ký vào GameBootstrap nếu muốn Bootstrap quản lý. Trình tạo dùng tên ASCII và không ghi đè script cũ.
5. Scan / Refresh dùng bản đang chỉnh. Bấm kết quả để mở file ở dòng cảnh báo, lọc theo từ khóa và Export Report để lưu TXT. Menu Tools → FrameWork → Code Validator dùng bản đã lưu và ghi Console. Nếu game dùng thư mục khác, cần điều chỉnh phạm vi scan và EditorConfig.

Roslyn chạy theo yêu cầu, build trong Library/FrameWorkCoding bằng .NET SDK 8 của Editor hoặc dotnet trong PATH, sử dụng DLL Roslyn của SDK. Không thêm dependency vào runtime. Lần đầu build có thể khiến Editor chờ. Không cần tải NuGet. FW001 gợi ý kiểm tra thao tác trong Update, LateUpdate và FixedUpdate. FW002 đánh dấu async void. FW003 kiểm tra tiền tố và chữ cái đầu field. FW004 kiểm tra prefix class. FW005 cảnh báo lời gọi Wait. Đây là phân tích cú pháp, có thể gặp API trùng tên hoặc bỏ sót code trong nhánh tiền xử lý. Cần review thủ công vòng đời pool, tính đúng của giao dịch và đo GC thực tế.

### Kiểm thử Coding Rules ngày 17/12/2026

Mỗi mốc chạy Test-FrameWorkImport.ps1, toàn bộ Edit Mode và Play Mode trên project Assets tạm có ZString, Windows Unity 6000.6.9f1. Mọi mốc đều qua 163/163 Play Mode.

| Mốc | Edit Mode |
|---|---:|
| 1 Tiêu chuẩn | 89/89 |
| 2 Cấu hình | 90/90 |
| 3 Preset | 91/91 |
| 4 Tab Hub | 92/92 |
| 5 Tài liệu AI | 93/93 |
| 6 AGENTS và EditorConfig | 94/94 |
| 7 Template | 95/95 |
| 8 Roslyn | 96/96 |
| 9 Báo cáo và hồi quy | 98/98 |

UPM nhúng không ZString qua 28/28 test Hub trước và sau khi sinh bốn script Br_TestComponent, Br_TestConfig, Br_TestPlain, Br_TestService trong Game.Probe và biên dịch lại. Chưa chạy Play Mode trên UPM, kiểm tra nút Editor bằng tay hoặc chạy Unity 6000.3.29f1.

## Mang sang game

Đóng Unity của project đích. Trong My project mở Tools → FrameWork → Installer trên Windows có PowerShell 7 trong PATH. Chọn project, nhóm cần dùng, xem trước và áp dụng. Hoặc chạy tại repo nguồn.

```powershell
./Import-FrameWork.ps1 -ProjectPath 'D:\Game' -Modules Integrations -EmbeddedPackage -WhatIf
./Import-FrameWork.ps1 -ProjectPath 'D:\Game' -Modules Integrations -EmbeddedPackage
./Import-FrameWork.ps1 -ProjectPath 'D:\Game' -Modules Integrations -EmbeddedPackage -Update -WhatIf
./Test-FrameWorkImport.ps1
```

- Bỏ -EmbeddedPackage để cài ở Assets/FrameWork. Full trong Assets kèm test. UPM nhúng ở Packages/com.framework.game bỏ test. Không trộn hai kiểu. Installer thêm dependency vào manifest của game, vì vậy cần mang cả manifest và LocalPackages đi cùng. Chưa phát hành lên registry.
- Modules.json mô tả sáu nhóm. Integrations kéo Features và Foundation, Features kéo Base, Base kéo Core và Gameplay. Hub có trong mọi bản cài. Nhóm Base gồm cả các thư mục chưa được nhóm khác nhận.
- Giữ cùng tùy chọn backend khi cập nhật. -Update kiểm tra hash, lưu cây cũ trong .framework-backup-* và giữ file ngoài danh mục. Sao lưu manifest và project bằng Git. Bản chép tay thiếu chỉ mục cần đối chiếu thủ công. Installer giữ package khác phiên bản và cảnh báo, chưa xác nhận tương thích từng phiên bản.

## Thiết lập trong project đích

1. Đợi Unity resolve package. Mở scene gameplay. Hub tự mở lần đầu ngoài batch mode, có thể mở lại trong Tools → FrameWork → Framework Hub. Quét lại sau khi đổi scene.
2. Xem Reuse, Conflict, Missing và các mục có thể tạo. Bộ quét xét cả object inactive trong scene đang mở. Nhiều camera hoặc Canvas có thể hợp lệ, cần chọn thủ công. Tên trùng chưa đủ để xác nhận type.
3. Chọn mục cần tạo và bấm Auto Setup. Hub ưu tiên prefab game có component gốc phù hợp, sau đó dùng prefab AudioManager hoặc IndicatorSystem của framework. Bootstrap và MT_PoolManager tạo bằng component. Config trống nằm ở Assets/FrameWork.Generated. Kiểm tra giá trị, camera, observer, mixer, save key và reference trước khi lưu. Dùng Undo cho object scene. Không tự cài SDK.
4. Health Check liệt kê xung đột, dependency và reference hỏng. Repair References đề xuất camera duy nhất đang hoạt động cùng scene cho Indicator và config duy nhất của DailyTask hoặc DailyLogin. Không tự thay reference hỏng, không tự chọn giữa nhiều ứng viên.
5. AI Documentation hiển thị danh sách file trước khi ghi. Kiểm tra .ai/Framework/INDEX.md, PROJECT_SNAPSHOT.json và vùng FRAMEWORK_RULES của AGENTS.md. File hiện có được sao lưu ở .ai/FrameworkBackup-*. Sinh lại sau khi nâng cấp hoặc đổi module. Snapshot có tên object, đường dẫn và define của project, hãy kiểm tra trước khi chia sẻ.

## Service

GameBootstrap.Get vẫn phục vụ concrete type IGameService. Context hỗ trợ cả interface và object C# do game cung cấp. Đăng ký sau khi khởi tạo, tạo scope con khi đổi profile, scene hay entity.

```csharp
using var scope = bootstrap.Context.CreateChild();
scope.Register<InventoryService>(inventory);
var current = scope.Get<InventoryService>();
```

Service cùng type chỉ đăng ký một lần trong mỗi scope. Scope con có thể thay thế service cha. Chủ sở hữu chịu trách nhiệm Dispose service. Bootstrap.Release vô hiệu hóa scope cũ. Không giữ scope của phiên đã đóng. Tài liệu sinh từ assembly đã nạp và API public, không tự gắn mọi singleton vào Context.

## Kết quả ngày 17/12/2026

Unity 6000.6.9f1 Windows, project import tạm có ZString, TMP Essential Resources, bỏ module VR. Chạy Test-FrameWorkImport.ps1 và toàn bộ Edit Mode, Play Mode ở từng mốc. Các số sau là số qua trên tổng sau khi sửa lỗi.

| Giai đoạn | Edit Mode | Play Mode |
|---|---:|---:|
| 1 Catalog | 72/72 | 160/160 |
| 2 Manifest | 74/74 | 160/160 |
| 3 Scanner | 75/75 | 160/160 |
| 4 Reuse | 82/82 | 160/160 |
| 5 Dependency | 83/83 | 160/160 |
| 6 Bootstrap | 83/83 | 163/163 |
| 7 Setup | 84/84 | 163/163 |
| 8 AI Documentation | 85/85 | 163/163 |
| 9 Recipes | 86/86 | 163/163 |
| 10 Health và Repair | 87/87 | 163/163 |
| 11 UPM | 87/87 | 163/163 |
| 12 Hồi quy | 88/88 | 163/163 |

Giai đoạn 7 sửa hai lỗi thiết lập scene test chưa lưu. Giai đoạn 10 sửa lỗi biên dịch API reference cũ. Giai đoạn 12 so khớp SHA-256 của 313 file nguồn, assembly, JSON, scene và prefab. Project UPM riêng không ZString dùng bộ test Hub chép sang Assets, đạt 17/17 lúc cài và 18/18 sau cập nhật. Chưa chạy toàn bộ Play Mode trên UPM, Unity 6000.3.29f1, thiết bị, SDK thật, kiểm tra trực tiếp mọi nút Editor hay mô phỏng lỗi ổ đĩa giữa quá trình ghi.

## Bảng dữ liệu

Mở Game Data Editor từ Hub. Dùng cột đầu id, ví dụ Knight_1. Tên GameIds được dành cho lớp sinh mã. Cột num_ dùng số hữu hạn với dấu chấm thập phân. Cột ref_ trỏ tới id cùng bảng hoặc để trống. Xem trước tăng trưởng theo giá trị đầu nhân hệ số lũy thừa số thứ tự từ 0. Xuất một lớp GameIds cho mỗi assembly để tránh trùng tên. Bản sao khi ghi đè nằm trong Library/FrameWorkDataBackups.

Để bật kiểm tra tự động trước build, lưu bảng dưới Assets với đuôi .table.csv hoặc .table.json. Config Validator chạy cùng quy tắc theo yêu cầu.

## Hub 2.0

Module Dashboard hiển thị phụ thuộc và service trong Play Mode. Chọn các nhóm muốn giữ và mở Installer từ repo nguồn. Bật Cập nhật và Thay bộ module để gỡ các nhóm còn lại. Chạy Xem trước rồi kiểm tra code, prefab và scene của game. Lệnh tương ứng dùng -Update -ReplaceModules -Modules kèm tên nhóm. Chỉ hỗ trợ cây file có chỉ mục nguyên vẹn. Installer sao lưu thư mục cũ. Package dùng chung vẫn được giữ.

Game Generator tạo khung mới tại Assets/0_Game theo preset. Tên bắt đầu bằng chữ ASCII hoặc dấu gạch dưới. Trình tạo giữ nguyên thư mục đã tồn tại. Mỗi khung có scene, prefab, config, lớp feature, tài liệu và test riêng.

## AI Development

Chọn asset trong Project, nhập nhiệm vụ rồi tạo bản xem trước. Quan hệ phụ thuộc dựa trên AssetDatabase, không suy ra mọi lời gọi C#. Không gửi dữ liệu tới dịch vụ ngoài. Kiểm tra nội dung trước khi đồng bộ .ai/FRAMEWORK_CONTEXT.md. Test sinh ra trả Inconclusive cho tới khi thay bằng kiểm chứng thực tế.

CI có thể dùng -batchmode -quit -executeMethod FrameWork.Installer.Hub.ReviewGame để rà soát Coding Rules và bảng dữ liệu. Mọi phát hiện đều làm lệnh thất bại, kể cả mức Info. Báo cáo nằm trong Library/FrameWorkReview.txt. Trên 6.3 cần .NET SDK 8 trong PATH.

## Template chơi thử

Khi đã cài Features, Game Generator gắn TemplatePlayground và config CSV vào prefab. Chọn một trong bảy preset và chạy Scenes/Main.unity. Xem Features/README.md cho cách chơi. Nếu thiếu Features, chỉ sinh khung. Không tự động đổi Build Settings.

## Kiểm tra phát hành

Tools/FrameWork/Release Check ghi Library/FrameWorkRelease.txt. Kiểm tra scene, cấu hình bảng, Android ARM64 IL2CPP và dấu hiệu provider giả. Dò theo tên file chỉ là cảnh báo, vẫn cần thử SDK thật. Khi build, Library/FrameWorkBuild.txt ghi kích thước đầu ra và danh sách phụ thuộc từ scene đã bật.

Gắn DeviceBenchmark vào scene thử của Development Build. Sau 60 frame làm nóng, bộ đo thu 300 frame, xuất JSON FrameWorkBenchmark-*.json ở Application.persistentDataPath. Giá trị -1 nghĩa là bộ đếm không khả dụng hoặc không đủ mẫu. Kiểm tra lại trên thiết bị mục tiêu. Không bật benchmark trong bản phát hành.

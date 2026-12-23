# Framework Hub 2.10.1

## AI Skills và tra cứu module

ZIP 2.10.1 giữ runtime của bản 2.8.0 và cập nhật Tools/Installer. Bộ kiểm tra gồm 120 yêu cầu tiếng Việt. Khớp chính xác khi tập module trả về bằng tập mong đợi, không thiếu hoặc thừa. Bộ 120 câu dùng 140 lượt module. Bản văn bản dùng đường dẫn tương đối từ gốc Unity, lọc đường dẫn lặp và hiện tối đa một test mới cho mỗi module. Dùng -Json khi cần danh sách đầy đủ hơn.

Trong KnowledgeHints.txt và Capabilities.txt, dấu ~ đánh dấu từ chỉ bối cảnh. Find chỉ tra nhóm này khi không có hành động, module hoặc kiểu rõ ràng. Mẫu có n đại diện cho số lượng, ví dụ “chờ n giây”. Tên kiểu và phương thức đã biết được đọc liền nhau để tránh tách nhầm thành ý định khác. Nếu cần chỉ định API, dùng Assist.ps1 -Intent với tên kiểu đã cài.

Mở Tools/FrameWork/Framework Hub, chọn AI Skills. Di chuột lên tên để đọc hướng dẫn. Chọn các mục cần dùng rồi bấm Áp dụng cho project. Input System và Tilemap mặc định tắt. Bật chúng khi project có đúng package và cấu hình. Hub hiển thị phiên bản Editor cùng từ khóa chung. Hai hướng dẫn cùng từ khóa vẫn có thể phục vụ hai mục đích khác nhau.

Danh mục đi theo Tools/Installer khi nhập FrameWork từ mã nguồn. Chuyển tùy chọn riêng bằng Xuất cấu hình, Nhập để xem trước và Áp dụng. Hồ sơ chỉ chứa ID và trạng thái. Lưu trong ProjectSettings/FrameWorkSkills.txt để chia sẻ với nhóm. Hồ sơ sai phiên bản, ID lạ hoặc trùng bị từ chối. Đọc lại để bỏ thay đổi chưa lưu.

Knowledge.ps1 giữ đầu ra đường dẫn cho script và gửi gợi ý qua luồng Information. Assist.ps1 -Json trả thêm mảng skills. Cả hai xếp hạng theo FrameworkKnowledge.Match, trả 0–3 gợi ý. Không chạy cả hai cho cùng yêu cầu. Đọc source để xác minh API.

### Kiểm soát cập nhật

Đã đối chiếu 9 mục Unity và 9 mục disciplines tại [bản nguồn Apache 2.0](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/tree/2edd54a2af7234030770e862b155057df79988be/skills). Editor/UnitySkills.txt chứa ghi chú viết riêng. Khi nâng phiên bản, rà diff upstream theo ID, kiểm API trên Unity đích, cập nhật ghi chú và mã commit, chạy Tests/UnitySkills.ps1 cùng WorkflowTests. Chọn Đọc lại trong Hub sau khi duyệt. Không tải hoặc thực thi script từ upstream.

### Game Loop do agent điều phối

Chốt hành vi và ca lỗi, tra cứu một lần, sửa và rà diff. Với gameplay chạy Verify.ps1 bằng Editor đúng phiên bản. Ví dụ từ gốc Unity để thử định tuyến trong Edit Mode

```powershell
$tools = 'Assets/FrameWork/Tools/Installer'
& "$tools/Verify.ps1" -Unity $unityPath -Task 'test Unity skills' -Mode EditMode -LoopRound 1 -RequiredTests 'FrameWork.Installer.Tests.WorkflowTests.SkillCatalogUsesKnownAgentsAndUniqueHints'
```

Test đạt vẫn WAIT nếu thiếu bằng chứng Acceptance và Review. Với nhiều báo cáo, dùng Workflow.ps1 cùng TestResults, StartedUtc và RequiredTests đủ tên test. Thêm Risk và Regression cho Production. Ghi phép đo sau warm-up khi thay đổi hiệu năng. Khi FAIL, agent đọc lỗi đầu, sửa và chạy vòng tiếp theo. Tối đa ba vòng. Không lặp khi chưa thay đổi. WAIT cần bổ sung bằng chứng. Ghi ca còn chờ vào .ai/TASKS.md. Script không tự sửa code hoặc tự khẳng định trải nghiệm gameplay.

## Cài FrameWork và AI một lần trên Windows

Gói 2.10.1 cài skill Unity vào `.agents/skills/unity-game-uiux/` trong game qua Install.cmd hoặc Setup.ps1. Giữ thư mục Skills cạnh Setup.ps1 khi giải nén. Cài lại bổ sung tệp thiếu và giữ tệp đã có. Bộ nhớ .ai/UIUX được tạo khi cần theo từng game. Import-FrameWork.ps1 riêng chỉ cài framework.

Giải nén ZIP ra ngoài game. Đóng Unity của project đích, chạy **Install.cmd** và nhập thư mục chứa Assets, Packages, ProjectSettings. Cần PowerShell 7 trong PATH. Mở lại Unity và phiên Codex mới tại gốc game. Không cần vào Hub để cài AI lần nữa.

- Project mới nhận sáu nhóm module không kèm test, 15 vai trò Codex, quy trình Quick/Standard/Production và Quality Gate. Bộ cài sinh Knowledge Base, 12 tài liệu Coding Rules theo preset Default, .editorconfig, AGENTS.md và tám file bộ nhớ riêng của game. Không sao chép lịch sử repo nguồn.
- Lần sau chỉ bổ sung phần AI còn thiếu. Giữ file bộ nhớ, .codex/config.toml, agent tùy chỉnh, .editorconfig và cấu hình coding. Nếu trùng vai trò hoặc tên file, ưu tiên bản có sẵn. AGENTS.md chỉ nối vùng thiếu. Chỉ mục agent chỉ bổ sung hash cho vai trò mới. Trang Knowledge do máy sinh có thể cập nhật khi hash xác nhận chưa sửa tay.
- Với bản do importer quản lý, nhận diện Assets/UPM và giữ nhóm đang cài. Nếu cần nâng cấp, importer kiểm tra hash và sao lưu bản cũ. Không tự hạ cấp hay ghi đè bản chép tay. Cấu hình sai phiên bản hoặc marker hỏng làm dừng cài đặt. Nếu lỗi ghi AI sau bước cài framework, phần AI được hoàn tác theo khả năng và có thể chạy lại.
- Xem trước bằng `pwsh -NoProfile -File ./Setup.ps1 -ProjectPath "D:\GameUnity\MyGame" -WhatIf`. Chỉ dùng Import-FrameWork.ps1 khi muốn tự chọn module và tự cài AI. Các mục dưới đây dành cho tùy chỉnh sau cài đặt.

## Indicator và ArrowIndicator 2.8.0

Hai module nằm trong Base. Indicator hỗ trợ Hold Events, Hold Repeat và Cooldown theo từng action. Xem Indicator/README.md. Để chỉ đường, kéo ArrowIndicator/Prefabs/ArrowIndicatorHUD.prefab vào scene, gán Styled Targets hoặc gọi Track và SetStyle. Mở ArrowIndicator/Examples/ArrowIndicator Playground.unity để thử.

Trong bản Full có test, chọn nhóm IndicatorPerformance trong Play Mode. Test đo lượt quét và cập nhật HUD riêng trên main thread, không tính dựng Canvas hay GPU. Đo lại bằng Profiler trên điện thoại trước khi chọn ngân sách CPU cho game.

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

## Framework Knowledge Base

Unity tạo `.ai/Framework/Knowledge/` tại gốc project có Assets và ProjectSettings. Mỗi lần nạp lại assembly hoặc import, di chuyển, xóa file trong FrameWork, Editor gom sự kiện và quét lại cây nguồn. Chỉ trang đổi nội dung được ghi lại. Có thể gọi **Tools/FrameWork/Rebuild Knowledge Base** để đồng bộ thủ công.

Khi Unity đóng, agent chạy PowerShell 7 trước khi tra cứu. Ví dụ từ gốc Unity

```powershell
pwsh -NoProfile -File "Assets/FrameWork/Tools/Installer/Knowledge.ps1" "enemy đuổi theo người chơi"
```

Với UPM nhúng, thay `Assets/FrameWork` bằng `Packages/com.framework.game`. Bỏ đối số cuối để chỉ cập nhật. Trong repo phát triển, project nằm trong `My project`. Không cần tiến trình nền hoặc API mạng.

- Tra theo cụm từ Việt, Anh hoặc tên kiểu public. Lệnh trả đường dẫn tối đa bốn trang. AI Development hiển thị các đường dẫn này và lọc mục không khớp ở phần API, prefab, script. Nếu chưa khớp, tìm theo tên file trong source hoặc tìm từ khóa trong INDEX.md. Không cần đưa cả thư mục vào ngữ cảnh.
- Mỗi trang liệt kê đường dẫn tương đối từ FrameWork, tên kiểu và phương thức public nhận diện bằng mẫu văn bản, mã băm nguồn và test có nhắc kiểu. Đây là đầu mối tra cứu. Kiểm tra chữ ký, define, trạng thái runtime và test trong source. Chỉ mục có thể bỏ sót khai báo đặc biệt hoặc liệt kê code chưa bật.
- Từ khóa và hướng dẫn tích hợp do người phát triển hoặc agent bảo trì tại `Tools/Installer/Editor/KnowledgeHints.txt`. Mỗi dòng gồm tên nhóm, từ khóa cách nhau bằng dấu phẩy và hướng dẫn, phân cách ba trường bằng dấu |. Thư mục mới tự có trang theo quy tắc nhóm dù chưa có gợi ý.
- Lưu ghi chú riêng ngoài các trang sinh tự động. Nếu trang đã sửa tay trùng tên với trang cần ghi, bộ sinh dừng và báo đường dẫn. Chuyển nội dung cần giữ sang file riêng rồi đưa trang về bản sinh ban đầu trước khi chạy lại.

## Quy trình AI và Quality Gate 2.4

Trong chat, Lead tự chọn mức theo yêu cầu và phạm vi thực tế. Với project đích, chọn cập nhật bảng phân công trong AI Agents khi cài hoặc nâng cấp. Không cần đổi model, thêm agent hay tạo file kế hoạch cho từng việc. Khi có việc dang dở, ghi một dòng trạng thái, bằng chứng và việc còn chờ vào .ai/TASKS.md.

| Mức | Phạm vi | Kiểm tra |
| --- | --- | --- |
| Quick | Hỏi API, tài liệu, sửa nhỏ an toàn | Lead kiểm tra nguồn hoặc diff. Hub chỉ dẫn tối đa một trang, bỏ quét API, asset và phụ thuộc. |
| Standard | Tính năng, lỗi thông thường, yêu cầu chưa rõ | Tiêu chí nghiệm thu, rà thay đổi, kiểm thử liên quan. |
| Production | Save, giao dịch, thưởng, callback, phát hành | Thêm review và QA, ca lỗi rủi ro cao và hồi quy. Phát hành cần bằng chứng từ build và thiết bị. |

Trong AI Development, nhập nhiệm vụ và tiêu chí nếu có rồi xem trước. Hub dùng từ khóa, tiêu chí và đường dẫn asset được chọn. Mục Quality Gate ban đầu là WAIT. Đây là kế hoạch, không tự chạy model hoặc test. Lead đánh giá lại khi diff thay đổi. Nếu thiếu vai trò, Lead đảm nhiệm phần còn lại.

Để tổng hợp kết quả, agent có thể gọi PowerShell 7 tại gốc Unity. Ví dụ dưới dùng tên file kết quả minh họa, cần thay bằng báo cáo của đúng lượt chạy.

```powershell
$tool = 'Assets/FrameWork/Tools/Installer/Workflow.ps1'
& $tool -Task 'Thêm enemy' -TestResults 'Logs/EditMode.xml' -Evidence @{
    Acceptance = 'PASS: EnemyTests.Chase kiểm tra khoảng cách'
    Review = 'PASS: đã rà nhánh mất mục tiêu trong Enemy.cs'
}
```

Dùng `-Paths` cho danh sách file, `-Production` để nâng mức. Có thể truyền nhiều XML NUnit. Test thất bại ưu tiên FAIL, thiếu bằng chứng hoặc bất kỳ ca nào bị bỏ qua hay chưa kết luận thì WAIT. PASS chỉ có giá trị trong phạm vi đã kiểm tra. Script tổng hợp bằng chứng do agent cung cấp, không xác thực nội dung nhận xét, độ mới của XML hay thay cho phê duyệt phát hành. Không dùng mã thoát của lệnh để quyết định phát hành.

## AI Development

Chọn asset trong Project, nhập nhiệm vụ rồi tạo bản xem trước. Quan hệ phụ thuộc dựa trên AssetDatabase, không suy ra mọi lời gọi C#. Không gửi dữ liệu tới dịch vụ ngoài. Kiểm tra nội dung trước khi đồng bộ .ai/FRAMEWORK_CONTEXT.md. Test sinh ra trả Inconclusive cho tới khi thay bằng kiểm chứng thực tế.

CI có thể dùng -batchmode -quit -executeMethod FrameWork.Installer.Hub.ReviewGame để rà soát Coding Rules và bảng dữ liệu. Mọi phát hiện đều làm lệnh thất bại, kể cả mức Info. Báo cáo nằm trong Library/FrameWorkReview.txt. Trên 6.3 cần .NET SDK 8 trong PATH.

## Template chơi thử

Khi đã cài Features, Game Generator gắn TemplatePlayground và config CSV vào prefab. Chọn một trong bảy preset và chạy Scenes/Main.unity. Xem Features/README.md cho cách chơi. Nếu thiếu Features, chỉ sinh khung. Không tự động đổi Build Settings.

## Kiểm tra phát hành

Tools/FrameWork/Release Check ghi Library/FrameWorkRelease.txt. Kiểm tra scene, cấu hình bảng, Android ARM64 IL2CPP và dấu hiệu provider giả. Dò theo tên file chỉ là cảnh báo, vẫn cần thử SDK thật. Khi build, Library/FrameWorkBuild.txt ghi kích thước đầu ra và danh sách phụ thuộc từ scene đã bật.

Gắn DeviceBenchmark vào scene thử của Development Build. Sau 60 frame làm nóng, bộ đo thu 300 frame, xuất JSON FrameWorkBenchmark-*.json ở Application.persistentDataPath. Giá trị -1 nghĩa là bộ đếm không khả dụng hoặc không đủ mẫu. Kiểm tra lại trên thiết bị mục tiêu. Không bật benchmark trong bản phát hành.

## Dependency Graph và Impact Analysis trong mã nguồn

Mở **Tools/FrameWork/Module Dashboard**. Bỏ chọn mọi nhóm để xem toàn bộ cạnh. Chọn nhóm để phân tích assembly chính, hoặc chọn script trong Project và bấm **Phân tích script trong Project**. Bấm **Quét module** sau khi thay đổi asmdef hoặc asmref. Có thể sao chép báo cáo.

Chạy từ gốc Unity bằng PowerShell 7. Với UPM nhúng, dùng Packages/com.framework.game thay cho Assets/FrameWork.

```powershell
$tools = 'Assets/FrameWork/Tools/Installer'
& "$tools/Impact.ps1"
& "$tools/Impact.ps1" -Paths 'FrameWork.Core','FrameWork.Gameplay'
& "$tools/Workflow.ps1" -Task 'Sửa Pool' -Paths 'Assets/FrameWork/Pool/FrameWork.Core.asmref'
```

`A -> B` nghĩa là A tham chiếu B. Khi sửa B, `B <- A <- C` chỉ ra đường ngắn nhất đến C. Với nhiều nguồn, mỗi assembly xuất hiện một lần theo nguồn gần nhất. Requires liệt kê tham chiếu trực tiếp. Unmapped cần kiểm tra đầu vào. Unresolved báo tham chiếu FrameWork hoặc GUID chưa tìm thấy.

Đây là dự báo tĩnh trong thư mục framework, gồm mọi nền tảng và define. Chỉ gợi ý test có TestAssemblies đã cài. Kiểm tra riêng mã game ngoài thư mục, tài nguyên, dữ liệu lưu và liên kết lúc chạy. Workflow giữ nguyên yêu cầu bằng chứng. Báo cáo không tự chạy test.

## Prefab Factory 3D

Với nhóm Features, mở **Tools/FrameWork/Prefab Factory**. Tạo Player tên Hero và Melee tên Guard. Đặt hai prefab cách nhau 4 đơn vị rồi bấm Play. Để thử Turret, đặt tầm đánh 6 và bán kính quét 10. Chọn tên riêng cho mỗi mẫu. Factory lưu tại `Assets/0_Game/Prefabs/<Tên>/`. Cài Unity Test Framework trước khi bật tùy chọn sinh test. Xem hướng dẫn chi tiết tại Features/README.md trong FrameWork.

## AI-Native 2.7

Install.cmd khởi tạo AGENTS.md và thêm hướng dẫn FRAMEWORK_NATIVE nếu thiếu. GEMINI.md mới trỏ đến AGENTS.md, file đã có được giữ nguyên. Host khác có thể mở AGENTS.md trực tiếp. Cấu hình tùy chỉnh và marker có sẵn giữ nguyên. Cần PowerShell 7. Chạy từ thư mục gốc Unity. Với UPM nhúng đổi Assets/FrameWork thành Packages/com.framework.game.

```powershell
$tools = 'Assets/FrameWork/Tools/Installer'
& "$tools/Assist.ps1" 'Địch tìm người chơi rồi chạy theo' -ProposedType EnemyDetectionManager
& "$tools/Assist.ps1" 'Nâng cấp trang bị' -Paths 'Assets/FrameWork/Inventory/InventoryService.cs' -Json
& "$tools/Assist.ps1" -Map
```

- Assist cập nhật Knowledge, lập bản đồ trong bộ nhớ cho lần chạy và trả tối đa bốn trang, Quick một trang. Dùng -Task với mảng câu hỏi để quét một lần, -Json trả mỗi dòng một kết quả. -Map liệt kê kiểu, tài nguyên, script, scene và service suy từ tên. Quét văn bản có thể gặp comment, không thay thế kiểm tra prefab, đăng ký dịch vụ và liên kết động trong Hub.
- Kiểm tra ứng viên game trước. CONFLICT báo trùng tên hoặc tham chiếu cần xem xét. UNMAPPED cần tra thêm mã. Gợi ý API dựa trên kiểu khai báo, chưa chắc được biên dịch với define hiện tại. Xem trường requires. Đọc nguồn trước khi sử dụng. Xem ví dụ NUnit trong NativeExamples.cs.txt. Thêm từ khóa theo module trong Editor/KnowledgeHints.txt hoặc dòng Kiểu|cụm từ cách nhau bằng dấu phẩy|ràng buộc trong Editor/Capabilities.txt. Chỉ kiểu có trong bản cài mới vào registry.
- Với test Unity không tham số, đóng Editor của game và chạy lệnh dưới sau khi thay đường dẫn Unity và tên test bằng ca thật. Verify lưu XML và log mới trong Logs/Framework-*. Không truyền Test thủ công cho Workflow. XML ngoài thiếu -RequiredTests hoặc -StartedUtc chỉ cho WAIT hoặc FAIL. Chưa có chứng cứ review hay tiêu chí nghiệm thu vẫn WAIT. Với Quick dùng Check trong Workflow. Không dùng kết quả cũ sau khi đổi mã.
- Nếu lỗi CS0246 hoặc CS0012, kiểm tra nhóm module, asmdef và define. Khi thiếu test, kiểm tra com.unity.test-framework và assembly test. Bản cài mặc định loại Tests. Nếu NUnit báo lỗi, chạy lại ca lỗi sau khi sửa và kiểm tra phạm vi ảnh hưởng. Không sửa ghi chú do người dùng sở hữu khi Knowledge báo xung đột.

```powershell
& "$tools/Verify.ps1" -Unity 'C:/Unity/Editor/Unity.exe' -Task 'Kiểm thử gameplay' -Mode PlayMode -RequiredTests 'Game.Tests.EnemyTests.ReturnsToPool'
```

### Chọn API theo hành vi

Đọc INDEX.md, suy ra tối đa ba kiểu thật phù hợp với hành vi rồi gọi `& "$tools/Assist.ps1" -Task 'Chọn con mồi và chạy tới' -Intent TargetScanner,MovementController`. Chỉ kiểu khớp đúng một module đã cài mới được ưu tiên. Tên lạ nằm trong unresolved. Khi xử lý một mảng yêu cầu, truyền -IntentByTask với bảng ánh xạ từ nguyên văn yêu cầu sang mảng tên kiểu. Assist không tự gọi dịch vụ AI. Agent đang thực hiện nhiệm vụ chịu trách nhiệm suy luận và đánh giá mức phù hợp trước khi sửa.

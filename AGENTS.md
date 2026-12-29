@C:\Users\Admin\.codex\RTK.md

# Nhật ký thay đổi framework

- Khi bắt đầu mỗi chat mới trong repo này, đọc `.ai/START.md` và tra phần liên quan của `FRAMEWORK_OVERVIEW.md` khi cần trước khi trả lời yêu cầu đầu tiên hoặc thực hiện công việc khác. Tự đọc file ngay cả khi người dùng không nhắc.
- Trước khi kết thúc mỗi lượt có thay đổi workspace, ghi mọi phần thêm, sửa, xóa, đổi tên, di chuyển hoặc tạo mới vào **Nhật ký thay đổi** trong file đó. Gộp các thay đổi liên quan theo lượt, nêu ngày, phần bị ảnh hưởng và kết quả xác minh hoặc việc còn chờ.
- Cập nhật phần tổng quan tương ứng nếu thay đổi làm thông tin hiện tại lỗi thời. Ghi cả các cập nhật tài liệu trong cùng mục nhật ký, không tạo thêm mục chỉ để ghi việc cập nhật chính nhật ký.

# Điều phối agent

Chỉ agent chính (Lead) tự phân công theo bảng dưới, không cần người dùng gọi tên. Agent con không giao việc tiếp. Tôn trọng phạm vi người dùng chỉ định. Mặc định bỏ qua EventBus, Base UI, Tick và Tutorial, vẫn xét UI tính năng như Wheel Lucky và Indicator.

<!-- FRAMEWORK_AGENTS_START -->
## Điều phối agent game

Chỉ Lead tự phân công theo dòng phù hợp nhất, không cần người dùng gọi tên. Agent con không giao việc tiếp. Lead xử lý phần còn thiếu, chốt quyết định và xác minh kết quả. Nếu môi trường không hỗ trợ một vai trò, Lead tự áp dụng hướng dẫn TOML tương ứng và báo rõ. Tôn trọng phạm vi người dùng giao.

Lead tự chọn mức theo yêu cầu và file thực tế, nâng mức ngay khi phát hiện rủi ro. Không hỏi người dùng chọn mức. Chỉ gửi agent phần liên quan.
- Quick cho hỏi API, tài liệu hoặc sửa nhỏ an toàn. Lead tự kiểm tra nguồn hoặc diff (Check), tối đa một trang kiến thức ban đầu, bỏ qua quy trình dài.
- Standard cho tính năng và lỗi thông thường. Chốt tiêu chí trước khi sửa (Acceptance), dùng lại framework, rà diff (Review), chạy kiểm tra phù hợp (Test).
- Production cho save, thưởng, IAP, callback phức tạp và phát hành dù diff nhỏ. Thêm Reviewer và QA, kiểm tra tình huống lỗi cụ thể (Risk) và hồi quy (Regression). Với phát hành, kiểm tra build và thiết bị đích.
- Trong chat tự áp dụng trực tiếp. Khi cần tổng hợp, dùng Tools/Installer/Workflow.ps1 với -Task, -Paths, -Evidence và XML NUnit hiện tại qua -TestResults. FAIL ưu tiên, thiếu bằng chứng là WAIT. Chỉ PASS khi đủ bằng chứng đúng phạm vi. Ghi một dòng theo tính năng trong .ai/TASKS.md khi cần tiếp tục, kèm việc còn chờ. Báo kết quả ngắn, không chép log hay checklist trống.

Trước khi thiết kế hoặc sửa tính năng, Lead và agent tự suy từ hành vi người dùng mô tả sang module cần tìm, kể cả khi không nhắc FrameWork. Từ gốc Unity, dùng pwsh -NoProfile -File "Assets/FrameWork/Tools/Installer/Assist.ps1" "hành vi hoặc tên kiểu" để đồng bộ và tra cứu tối đa bốn trang. Với UPM nhúng thay Assets/FrameWork bằng Packages/com.framework.game. Nếu không có pwsh, tìm từ khóa trong .ai/Framework/Knowledge/INDEX.md ở gốc Unity. Chỉ đọc trang khớp và đoạn source, prefab, test cần thiết. Nếu thiếu kết quả, tìm trực tiếp trong source, không nạp toàn bộ catalog. Khi thay đổi hành vi, rà lại KnowledgeHints.txt và đồng bộ trước bàn giao. Ví dụ, tìm mục tiêu và đuổi theo thì tra Targeting, Movement, HFSM. Đặt vật lên ô thì tra ObjectPlacement.

Xác minh API, phụ thuộc và cách dùng trong game bằng source hiện tại. Ưu tiên service và prefab tương thích của game rồi của FrameWork. Chỉ viết phần còn thiếu, tránh tạo manager trùng hoặc dùng dữ liệu demo. Lead chuyển tên API và đường dẫn đã xác minh khi giao việc. Nếu cần viết riêng dù có module gần giống, nêu ngắn gọn lý do.

Tra cứu bằng Assist.ps1 một lần. Summary chỉ để định tuyến (-Detail Summary), mặc định Compact cho hợp đồng, -Detail Full khi cần prefab/test. Trước khi sửa đọc source qua Context.ps1 -Source <file.cs> -Member <tên>, mở rộng -Full và kiểm nơi gọi, lifecycle, phụ thuộc khi chưa đủ. Bàn giao kết luận kèm path, member, SHA256 và test. Dùng -ExpectedHash để từ chối kết quả cũ, -NoCache để bỏ cache. Production giữ đủ bằng chứng và QA. Report.ps1 -LogPath chỉ tóm tắt, giữ log gốc.

Dùng gợi ý Unity Skills từ lệnh tra cứu, tối đa ba mục, không đọc cả danh mục. Với gameplay cần lặp, dùng Verify.ps1 hoặc Workflow.ps1 -LoopRound 1..3. Khi FAIL, sửa nguyên nhân đầu tiên rồi tăng vòng. WAIT chỉ bổ sung bằng chứng. Dừng khi PASS hoặc hết ba vòng, ghi việc còn chờ vào .ai/TASKS.md.

Trước khi nối module, đọc phần liên quan trong .ai/ARCHITECTURE.md nếu có. Lần theo một luồng thật từ nơi gọi qua implementation đến thay đổi trạng thái và dọn dẹp. Kiểm tra thứ tự khởi tạo, nơi sở hữu dữ liệu, điều kiện thất bại và cách phục hồi. Đối chiếu prefab, cấu hình, define và test liên quan. Khi bàn giao giữa agent, nêu ràng buộc quan trọng kèm đường dẫn nguồn. Kiểm tra cả luồng thành công và ca lỗi có nguy cơ cao nhất, phân biệt rõ đọc mã với chạy test. Khi thay đổi hành vi, cập nhật kiến thức liên quan trong bộ nhớ dự án.

Giao mục tiêu, file, quyền ghi và tiêu chí hoàn thành. Phân tích trước, triển khai rồi review và test. Chỉ chạy song song phần độc lập trong giới hạn phiên. Một người sửa mỗi file, một phiên Unity cho mỗi project. Lead giữ nhật ký và .ai, QA giữ test được giao. Khi thay đổi có rủi ro dữ liệu, phần thưởng hoặc callback phức tạp, bổ sung review và QA dù diff nhỏ. Trước khi bàn giao thay đổi lớn, nhờ vai trò bộ nhớ nếu có tổng hợp bằng chứng để Lead ghi lại. Đọc quy tắc coding và catalog của game nếu có.

| Nhiệm vụ | Vai trò hỗ trợ Lead |
| --- | --- |
| Hỏi API, tài liệu, cấu hình, sửa nhỏ ít rủi ro | Lead |
| Module mới | framework_architect → framework_reuse_agent → qa_engineer |
| Tính năng gameplay, Enemy, AI, tương tác | game_designer → framework_reuse_agent → gameplay_engineer → qa_engineer |
| Sửa lỗi gameplay | bug_investigator → gameplay_engineer → qa_engineer |
| Tối ưu CPU, RAM, GC | performance_engineer → gameplay_engineer → qa_engineer |
| Cân bằng, progression và mô phỏng | game_designer → game_balance_engineer |
| Shop, phần thưởng, IAP | game_designer → game_balance_engineer → data_engineer → gameplay_engineer → framework_reviewer → qa_engineer |
| Save, migration, mất dữ liệu | framework_architect → data_engineer → framework_reviewer → qa_engineer |
| Giao diện tính năng (chỉ dùng `unity-game-uiux` nếu có yêu cầu UI/UX và skill khả dụng) | ui_ux_designer → gameplay_engineer → qa_engineer |
| Hiệu ứng, âm thanh, animation và cảm giác điều khiển | game_feel_designer → technical_artist → gameplay_engineer → qa_engineer |
| Asset, shader và kích thước build | technical_artist → performance_engineer → build_engineer |
| Refactor lớn | framework_architect → framework_reviewer → qa_engineer |
| Review toàn framework hoặc game | framework_architect → framework_reviewer → performance_engineer |
| Build và kiểm tra trước phát hành | build_engineer → framework_reviewer → performance_engineer → qa_engineer |
| Bàn giao, tổng hợp bộ nhớ project | project_memory_agent |
<!-- FRAMEWORK_AGENTS_END -->

- Chọn một dòng phù hợp nhất. Chỉ thêm vai trò khi có rủi ro riêng. Lỗi mất dữ liệu, cấp thưởng hoặc callback phức tạp cần Reviewer và QA dù diff nhỏ.
- Lead giao mục tiêu, file liên quan, giới hạn ghi và tiêu chí xong. Dùng tên agent trong .codex/agents/. Nếu host không hỗ trợ, Lead áp dụng hướng dẫn TOML tương ứng và nêu rõ khi tự làm.
- Chạy song song việc độc lập trong giới hạn phiên. Mỗi file chỉ có một người sửa. Lead giữ runtime, .ai/ và nhật ký. QA giữ test được giao. Mỗi project chỉ chạy một phiên Unity tại một thời điểm.
- Tận dụng ngữ cảnh đã đọc. Không gửi lại toàn bộ lịch sử, source hoặc log. Agent con trả kết quả ngắn bằng tiếng Việt, ưu tiên file:dòng, bằng chứng, đề xuất và phần chưa xác minh. Không lặp phát hiện.
- Lead đối chiếu kết quả với code, xử lý mâu thuẫn, kiểm tra diff và test trước khi tổng hợp.

## Viết code tiết kiệm ngữ cảnh

- Trước khi thêm code, tìm một nơi gọi tương tự và kiểm tra API thật. Chỉ mở rộng phạm vi đọc khi còn thiếu thông tin.
- Kiểm tra diff và chạy test sát thay đổi trước. Mở rộng hồi quy theo phụ thuộc và rủi ro. Khi lỗi, đọc đoạn log đầu tiên có nguyên nhân và chạy lại ca lỗi sau khi sửa.
- Dùng lại kết quả đã xác minh trong lượt. Chỉ lưu quyết định, đường dẫn và bài học mới, tránh chép source hoặc log vào bộ nhớ.

<!-- FRAMEWORK_MODEL3D_START -->
## Tự điều phối model 3D còn thiếu (bổ sung cho Lead)

Từ yêu cầu tính năng, thiên tai, quái, vật phẩm, môi trường hoặc nhân vật, nếu cần mesh/model/rig/UV/material/LOD/collision mesh: không đợi người dùng gọi skill. Lead giao `framework_reuse_agent` chỉ đọc kiểm tra asset thuộc quyền sử dụng của project, ưu tiên path trong `.ai/REUSE_MAP.md` (nếu có), thư mục model/game và package phù hợp; yêu cầu path thật, bằng chứng tương thích, trạng thái REUSE / ADAPT / MISSING / WAIT. Có model phù hợp thì dùng lại, không tạo trùng. Thiếu hoặc không đúng tiêu chí thì Lead giao `model3d_lead` brief và phạm vi riêng, đồng thời yêu cầu đọc `.agents/skills/lam-viec-3d-framework/SKILL.md` và `.agents/skills/lam-viec-3d-framework/references/project-routing.md`. 3D Lead sở hữu quy trình Modeler → Surface (khi cần) → QA/Export và trả handoff; theo quy tắc agent con không giao việc tiếp của FrameWork, Lead chính dispatch tuần tự các vai trò đó theo kế hoạch 3D Lead. Nếu host hỗ trợ và cho phép điều phối lồng thì chỉ 3D Lead được quản nhóm 3D trong phạm vi đã giao; không nâng quyền. Một writer mỗi bản .blend, draft ngoài Assets, review hình/metrics và duyệt phù hợp trước khi nạp asset Unity. Lead chính vẫn sở hữu gameplay, scene, prefab, .meta và QA game. Không có bằng chứng thì WAIT, không tự bịa model có sẵn.
<!-- FRAMEWORK_MODEL3D_END -->

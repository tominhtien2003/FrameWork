@C:\Users\Admin\.codex\RTK.md

# Nhật ký thay đổi framework

- Khi bắt đầu mỗi chat mới trong repo này, đọc toàn bộ `FRAMEWORK_OVERVIEW.md` ở gốc repo trước khi trả lời yêu cầu đầu tiên hoặc thực hiện công việc khác. Tự đọc file ngay cả khi người dùng không nhắc.
- Trước khi kết thúc mỗi lượt có thay đổi workspace, ghi mọi phần thêm, sửa, xóa, đổi tên, di chuyển hoặc tạo mới vào **Nhật ký thay đổi** trong file đó. Gộp các thay đổi liên quan theo lượt, nêu ngày, phần bị ảnh hưởng và kết quả xác minh hoặc việc còn chờ.
- Cập nhật phần tổng quan tương ứng nếu thay đổi làm thông tin hiện tại lỗi thời. Ghi cả các cập nhật tài liệu trong cùng mục nhật ký, không tạo thêm mục chỉ để ghi việc cập nhật chính nhật ký.

# Điều phối agent

Chỉ agent chính (Lead) tự phân công theo bảng dưới, không cần người dùng gọi tên. Agent con không giao việc tiếp. Tôn trọng phạm vi người dùng chỉ định. Mặc định bỏ qua EventBus, Base UI, Tick và Tutorial, vẫn xét UI tính năng như Wheel Lucky và Indicator.

| Task | Agent hỗ trợ Lead |
| --- | --- |
| Hỏi API, tài liệu, cấu hình, sửa nhỏ ít rủi ro | Lead tự làm |
| Module mới | framework_architect trước khi code, qa_engineer kiểm thử |
| Tối ưu CPU, RAM, GC | performance_engineer đo và phân tích, qa_engineer kiểm tra hồi quy |
| Refactor lớn | framework_architect trước, framework_reviewer và qa_engineer sau |
| Review toàn framework | framework_architect, framework_reviewer, performance_engineer |
| Kiểm tra trước phát hành | framework_reviewer, performance_engineer, qa_engineer |

- Chọn một dòng phù hợp nhất. Chỉ thêm vai trò khi có rủi ro riêng. Lỗi mất dữ liệu, cấp thưởng hoặc callback phức tạp cần Reviewer và QA dù diff nhỏ.
- Lead giao mục tiêu, file liên quan, giới hạn ghi và tiêu chí xong. Dùng tên agent trong .codex/agents/. Nếu host không hỗ trợ, Lead áp dụng hướng dẫn TOML tương ứng và nêu rõ khi tự làm.
- Chạy song song việc độc lập trong giới hạn phiên. Mỗi file chỉ có một người sửa. Lead giữ runtime, .ai/ và nhật ký. QA giữ test được giao. Mỗi project chỉ chạy một phiên Unity tại một thời điểm.
- Tận dụng ngữ cảnh đã đọc. Không gửi lại toàn bộ lịch sử, source hoặc log. Agent con trả kết quả ngắn bằng tiếng Việt, ưu tiên file:dòng, bằng chứng, đề xuất và phần chưa xác minh. Không lặp phát hiện.
- Lead đối chiếu kết quả với code, xử lý mâu thuẫn, kiểm tra diff và test trước khi tổng hợp.

# Allocation Callsite Report

Mở `Tools > FrameWork > Allocation Callsite Report`. Tool chỉ nằm trong assembly Editor, không thêm runtime script vào scene hay bản build.

## Cách dùng

1. Bấm **Open Profiler** để mở Unity Profiler. Chọn nguồn dữ liệu cần đo, như Play Mode hoặc Development Player đã kết nối.
2. Bật **Call Stacks > GC.Alloc** trước khi Record. Với Editor/local, có thể dùng **Enable Local Call Stacks**; nút này không tự cấu hình Player từ xa và không tự bật Record. Không bắt buộc Deep Profile.
3. Ghi một lượt gameplay ngắn rồi **dừng Record**. Bật call stack có chi phí đo, nên không dùng kết quả thời gian như khi tắt profiling.
4. Trở lại tool, bấm **Analyze Latest 120 Frames** để phân tích nhanh. Mở **Advanced** nếu cần chỉnh **Latest Frames**, **Use Latest Frames** hoặc **First Index/Last Index**. Đây là index từ API, số hiển thị trong cửa sổ Profiler có thể lệch 1.
5. Bật **All Threads** để đọc mọi thread trong frame. Nếu tắt, chỉ đọc thread index 0, thường là Main Thread.
6. Bấm **Analyze Range**. Tool đọc dữ liệu theo từng đợt, có thể **Cancel**. Không phân tích khi Profiler còn Record để tránh đo cả allocation do chính tool tạo ra.
7. Lọc theo tên hàm, thread hoặc nội dung stack; **Project Code Only** chỉ hiện nhóm có source trong Assets.
8. Chọn một dòng để xem stack, **Open Code** mở file khi source còn tồn tại, **Copy Stack** sao chép stack, **Copy CSV** sao chép các dòng đang lọc.

Cũng có thể Load capture bằng cửa sổ Unity Profiler rồi phân tích bằng tool. Tool không tự đổi nguồn kết nối, xóa capture hay bật Deep Profile.

## Cách đọc số liệu

- Mỗi nhóm là một call stack đầy đủ trên một thread; cùng tên hàm nhưng khác đường gọi vẫn tách nhóm.
- **Total Bytes**: tổng byte từ metadata của từng sample `GC.Alloc`, không cộng lặp các sample parent.
- **Calls**: số sample cấp phát, không phải số lần hàm gameplay được gọi.
- **Bytes/Frame, Calls/Frame**: chia cho tổng số frame đã đọc hợp lệ, gồm cả frame mà nhóm không cấp phát.
- **Active Frames**: số frame có allocation của nhóm. **Peak/frame**: lượng byte lớn nhất của nhóm trong một frame.
- Capture không có call stack hiển thị **No Call Stack**, gom theo đường dẫn sample của Profiler. Đây chỉ là ngữ cảnh, không phải bằng chứng về dòng code chính xác.
- Metadata thiếu kích thước vẫn được tính vào Calls nhưng không cộng vào Bytes; tool báo số trường hợp này. Frame không đọc được được báo riêng và không dùng làm mẫu số trung bình.

Call stack và source phụ thuộc vào thông tin capture/symbol. Source line Unity trả về có thể là vị trí của phương thức, không bảo đảm đúng câu lệnh cấp phát. Source từ máy khác chỉ mở được khi ánh xạ được về file hiện có trong project. Managed allocation không bao gồm mọi cấp phát native/GPU và không tự chứng minh nguyên nhân frame bị khựng.

## Thiết lập và vòng đời

Tool không tự chạy capture, không ghi dữ liệu khi đóng. Nếu chính tool đã bật local allocation call stacks, **Restore Call Stacks** hoặc đóng cửa sổ sẽ khôi phục thiết lập trước đó. Khi capture được Clear/Load, tool hủy phân tích và xóa báo cáo cũ. Nếu Record được bật lại lúc phân tích, tool dừng và đánh dấu kết quả chưa đầy đủ.

## Kiểm thử

Chạy `AllocationReportTests` ở EditMode. Test kiểm tra phép cộng, mẫu số frame, nhóm thread/stack, CSV, mở cửa sổ và đọc metadata GC.Alloc từ capture được tạo thật. Test mở cửa sổ cần đồ họa, không chạy với `-nographics`. Test capture tạm bật Profiler trong Editor rồi khôi phục các thiết lập đã thay đổi.

## API tham khảo

- [Unity: GetSampleCallstack](https://docs.unity.cn/ScriptReference/Profiling.RawFrameDataView.GetSampleCallstack.html)
- [Unity: enableAllocationCallstacks](https://docs.unity3d.com/ja/2022.3/ScriptReference/Profiling.Profiler-enableAllocationCallstacks.html)

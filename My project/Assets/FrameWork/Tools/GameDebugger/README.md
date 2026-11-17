# Bảng debug game

Mở cửa sổ bằng `Tools > FrameWork > Game Debugger`. Lệnh chỉ chạy trong Play Mode hoặc Development Build.

## Nút tiện ích

Tên nút và lệnh dùng tiếng Anh; phần mô tả, hướng dẫn và chú thích dùng tiếng Việt.

- Dừng, chạy chậm ×0.25, chạy thường ×1, chạy nhanh ×2 và khôi phục tốc độ trước khi chỉnh.
- Tạm dừng hoặc tiếp tục âm thanh trong nhóm Âm thanh.
- Tải lại scene trong nhóm Phiên chạy, có xác nhận vì mất tiến trình chưa lưu. Chỉ bật khi có một scene thuộc Build Settings.
- Làm mới danh sách, bỏ bộ lọc và sao chép thông tin phiên chạy trong cửa sổ Editor.
- Sao chép hoặc xóa lịch sử trên cả cửa sổ Editor và overlay.

Lịch sử giữ tối đa 100 lần chạy, gồm thời gian, ID lệnh, tên đối tượng, đầu vào, kết quả và stack trace khi callback ném exception.

## Khóa input khi dùng overlay

Thêm `GameDebugOverlay` vào scene. Trong Inspector, gán các component điều khiển nhân vật/camera vào **Script nhận input cần khóa**. Overlay tạm tắt các component này và các `BaseInputModule` của UI; khôi phục trạng thái ban đầu khi đóng hoặc tắt overlay. Component vốn bị tắt vẫn giữ nguyên. Nhiều overlay dùng chung bộ đếm, chỉ mở khóa khi bảng cuối cùng đóng.

Với hệ thống input tự quản lý, kiểm tra cờ trước khi đọc input:

```csharp
if (GameDebug.IsInputBlocked) return;
```

Cờ không tự chặn mọi lệnh `Input.*`. Cần gán component hoặc kiểm tra cờ trong mã điều khiển. Không gán chính overlay hay `GameDebugProvider` vào danh sách khóa; các component này cần hoạt động để chạy lệnh debug. Khóa input không tự dừng mô phỏng; dùng nút `Pause` nếu cần dừng thời gian gameplay.

`Show()` không mở hoặc khóa input nếu overlay bị disable hay object không hoạt động. `Hide()` giải phóng input ngay, không chờ Update. Danh sách input module được cache và cập nhật khi tải/dỡ scene; EventSystem hiện tại vẫn được kiểm tra bằng danh sách tái sử dụng để khóa module mới tạo mà không tìm toàn scene mỗi frame.

## Kiểm thử

Trong Unity Test Runner, chạy nhóm `GameDebuggerTests` ở EditMode. Các bài kiểm thử tự vào Play Mode để kiểm tra vòng đời provider, lệnh cũ, đầu vào sai, xác nhận, lịch sử giới hạn và khôi phục input với nhiều overlay.

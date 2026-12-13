# Condition System

1. Chọn **Create > FrameWork > Condition Set**. Chọn All để yêu cầu tất cả, Any để chấp nhận một điều kiện hoặc Not để đảo một điều kiện.
2. Thêm dòng Stat, nhập mã speed, chọn lớn hơn hoặc bằng và nhập 18.
3. Thêm **FrameWork > Condition Gate** cạnh Stat Block. Kéo asset vào Conditions. Nối On Passed và On Failed với GameObject.SetActive của đối tượng cần hiện và ẩn. Giữ cổng trên đối tượng luôn hoạt động.

Cổng tự tìm Stat Block cùng đối tượng. Gán Tasks nếu cần kiểm tra nhiệm vụ đã nhận thưởng. Với Item, gọi `gate.BindInventory(wallet)`. Với Value, gọi `gate.SetValue("level", 5)`. Có thể lồng asset bằng Group. Hour dùng giờ trong ngày từ 0 đến 23. Weekday dùng ngày game, từ thứ Hai (1) đến Chủ nhật (7).

Interval tính theo giây thực. Đặt 0 để kiểm tra khi bật và gọi `gate.Refresh()` sau khi dữ liệu thay đổi. Sự kiện chạy lần đầu và khi kết quả đổi.

Mọi dòng cần dữ liệu hợp lệ, kể cả trong Any và Not. Thiếu mã, nhóm rỗng, vòng lặp, quá 32 tầng hoặc quá 4096 dòng sau khi mở rộng đều đóng cổng. Xem **SceneExample/Demo Unlock.asset**.

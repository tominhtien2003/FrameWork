# Localization

Module cho Unity và TextMeshPro. Đặt thư mục `Localization` cùng các file `.meta` dưới assembly `FrameWork`. Script game dùng `using FrameWork;`. Nếu script game nằm trong asmdef riêng, thêm reference `FrameWork`.

## Thêm vào game

1. Chọn **Tools → FrameWork → Localization → Create or Open Table**. Unity tạo bảng mẫu Anh/Việt tại `Assets/Resources/FrameWorkLocalization.asset`. Mỗi dự án dùng một bảng với tên tài nguyên này.
2. Trong bảng, chọn **Default Language**. Bật **Use System Language** nếu muốn lấy ngôn ngữ máy ở lần đầu, khi có bản dịch tương ứng. Thêm key và nội dung trong **Languages**, rồi bấm **Kiểm tra bảng dịch**.
3. Gắn **Localized Text** vào GameObject có **TextMeshProUGUI**. Nhập key hoặc bấm **Chọn key dịch**. Vào Play Mode để xem kết quả.
4. Chọn font TMP có đủ ký tự hoặc thiết lập font fallback cho các ngôn ngữ dùng trong game. Thử các câu dài và dấu tiếng Việt trên bản build.

## Dùng từ code

```csharp
LocalizationManager.SetLanguage(SystemLanguage.Vietnamese);
string caption = LocalizationManager.Get("ui.play");

// Gọi khi số xu thay đổi. Bảng dịch chứa "Xu: {0}" hoặc "Coins: {0}".
coinsLabel.SetKey("ui.coins");
coinsLabel.SetNumber(120f);
```

Dùng `LanguageCount`, `GetLanguage(index)` và `CurrentLanguage` để dựng danh sách ngôn ngữ trong Settings. `SetLanguage` lưu lựa chọn bằng PlayerPrefs. UI tự làm mới. Code ngoài component có thể nghe `LanguageChanged` và hủy đăng ký khi giải phóng đối tượng.

Nếu thiếu bản dịch, module thử ngôn ngữ mặc định rồi hiện key. Dùng `TryGet` nếu cần tự xử lý trường hợp thiếu. Key phân biệt hoa thường. Key trống trên component giữ nguyên nội dung hiện tại.

## Hiệu năng

- Gọi `LocalizationManager.Warmup()` tại loading nếu muốn nạp tài nguyên và dựng cache trước khi mở UI. Tra cứu sau đó chỉ đọc dictionary, tái dùng chuỗi trong bảng.
- Localized Text không có `Update`. Chỉ cập nhật khi bật, đổi ngôn ngữ, đổi key hoặc đổi số. Tránh gắn hai hệ thống khác nhau cùng ghi nội dung lên một label.
- `SetNumber(float)` dùng định dạng của TMP, ví dụ `{0}` và `{0:0.00}`, không tạo chuỗi số trung gian. Giá trị phải hữu hạn và nằm giữa long.MinValue và long.MaxValue. Định dạng này không theo vùng và chỉ chính xác trong giới hạn của `float`. Dùng định dạng theo vùng riêng nếu cần dấu phân cách hàng nghìn hoặc số nguyên lớn. Gọi `ClearNumber()` để về chế độ văn bản thường.
- TMP vẫn có thể cấp phát khi mở rộng buffer, tạo submesh fallback hoặc thêm ký tự vào font atlas động. Đo trên bản build với font và dữ liệu thực tế.


## CSV và font

Trong Inspector của LocalizationTable, chọn Import CSV để thay toàn bộ cột dịch. Dùng UTF-8 với dòng đầu key,English,Vietnamese và dòng tiếp theo ui.play,Play,Chơi. Tên cột phải khớp SystemLanguage, gồm ngôn ngữ mặc định. Đặt ô có dấu phẩy hoặc xuống dòng trong dấu nháy kép. Lặp hai dấu nháy kép để ghi một dấu nháy. Import lỗi giữ nguyên dữ liệu. Có thể Undo sau import. Dùng Kiểm tra bảng dịch để tìm key thiếu. Gán font TMP theo cột ngôn ngữ, cột không có font dùng font gốc của label. Import giữ font của ngôn ngữ còn lại.

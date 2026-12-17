# Save, Resource, Scene và Config

ImportLegacy(sourcePrefix) đọc các khóa int có tiền tố tùy chọn. user_money được ưu tiên hơn coin. Nếu khóa cần nhập sai kiểu, phương thức ném InvalidDataException trước khi thay đổi profile. Kiểm tra trên bản sao, gọi SaveAsync sau khi xác nhận kết quả.

- Tạo SaveService("player1") và await LoadAsync trước khi dùng. Set đánh dấu Dirty. Truyền deltaTime và khoảng lưu tính bằng giây cho AutoSaveAsync, await SaveAsync ở checkpoint. Reset chỉ sửa RAM đến khi lưu. Mỗi profile có một file JSON và bản .bak. Bản v1 được nâng lên v2 khi lưu. Hỏng cả hai file hoặc gặp phiên bản mới hơn sẽ báo lỗi. Tạo instance mới để đọc lại khi có xung đột.
- ImportLegacy chép tiền, level và ba cài đặt từ PlayerPrefs vào mã chưa có. Không xóa bản gốc. Ví và pending tiếp tục dùng SaveKey riêng. Không cấp lại tiền từ cả hai nguồn. ICloudProfile do game cung cấp. Backend phải kiểm tra revision khi upload.
- ResourceService chia sẻ một lần tải cho mỗi cặp kiểu và key. Giữ lease khi dùng, Dispose sau cùng. ResourcesProvider.Collect chạy tại checkpoint an toàn. Dùng AddressablesProvider khi cài com.unity.addressables. Gọi API trên main thread.
- SceneService tuần tự hóa thao tác, Progress đọc từ 0 tới 1. Thêm scene vào Build Settings. Hủy sau dispatch chỉ có thể bù lại load additive bằng unload. Không hủy giữa chừng thao tác Single hoặc unload.
- Tạo Game Config từ menu Create, gọi CreateStore. Apply nhận JSON dạng {"items":[{"key":"speed","value":"2"}]} và validator. Lỗi bất kỳ mục nào giữ nguyên cấu hình trước đó.
- Mở Foundation Playground. Profile roadmap_demo chỉ dành cho ví dụ. Không gắn dữ liệu thật vào profile này.

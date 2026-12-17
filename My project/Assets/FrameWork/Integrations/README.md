# Adapter dịch vụ

Các interface dùng Task, không tự khởi tạo SDK. Tạo và gọi trên main thread Unity. Mở Integration Playground để thử các nhánh thành công, từ chối và phát lại bằng provider giả. Không có quảng cáo hay thanh toán thật trong scene.

## Ads
Cài IAdProvider.ShowAsync từ SDK. Chỉ trả true khi SDK báo nhận thưởng. Trả false khi đóng sớm. Provider phải hoàn tất task cả khi SDK báo lỗi hoặc hủy. Tạo RewardedAds(provider) và WheelAdsBridge(wheel, ads, "wheel"). Chỉ dùng một bridge cho popup. Dispose bridge rồi dispose ads khi tháo game. Callback cũ không cộng thưởng sau khi đổi yêu cầu.

## IAP
Cài IStoreProvider và IPurchaseLauncher. BuyAsync mở shop của provider, ProcessAsync nhận giao dịch callback hoặc giao dịch chưa xác nhận sau khi khởi động lại. Backend phải kiểm tra receipt, tài khoản, store, transaction, SKU và quyền nhận thưởng. Dùng catalog đáng tin cho từng SKU. Không nhận số tiền từ client gửi lên.

Mỗi cặp store và ID được lưu một biên nhận trong snapshot của ví. Chỉ ConfirmAsync sau khi ví ghi thành công hoặc xác nhận giao dịch trùng đúng nội dung. Nếu lỗi confirm, chạy lại ProcessAsync với đúng giao dịch. Khi đổi profile, Dispose dịch vụ trước khi gắn ví mới. Không chuyển transaction giữa tài khoản. PlayerPrefs không chống được việc sửa dữ liệu hoặc cài lại. Đối soát trên server trước khi triển khai thực tế.

## Analytics và Remote Config
AnalyticsService mặc định Consent=false. Chỉ truyền trường được phép thu thập. Thu hồi consent sẽ chặn các lần gọi tiếp theo. RemoteConfigService dùng ConfigStore mặc định và validator bắt buộc. Chỉ cho phép key đã biết, giới hạn giá trị, kiểm tra LastError khi tải lỗi. Yêu cầu cũ hoàn tất sau yêu cầu mới bị bỏ qua.

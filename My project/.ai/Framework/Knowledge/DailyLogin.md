<!-- FrameWork Knowledge v1 f25d8c58c1fd7068b79da8431dcc0ffc71198d52b0d50182b5f01225b1f2f10a -->
# DailyLogin

Gọi DailyLoginService.RefreshDay khi đổi ngày. Dùng SaveKey riêng và phục hồi thưởng chờ sau khởi tạo.

- DailyLogin/DailyLoginConfig.cs #aeaef14dcdad DailyLoginDay DailyLoginConfig
- DailyLogin/DailyLoginManager.cs #405de8ba5b72 DailyLoginManager Acknowledge Initialize Claim Save
- DailyLogin/DailyLoginService.cs #eaff7e72eb33 DailyLoginService GetDay GetStatus RefreshDay Claim CaptureState
- DailyLogin/DailyLoginState.cs #182f5d99f357 DailyLoginDayStatus DailyLoginState
- DailyLogin/README.md

## API contracts
- @DailyLoginService|quà theo lịch,quà đầu ngày,quà hằng ngày,lần đầu trong ngày,thưởng đăng nhập,đăng nhập mỗi ngày,đăng nhập hàng ngày,chuỗi đăng nhập,quà mỗi ngày,quà hàng ngày,ngày liên tiếp,điểm danh,quà đăng nhập,đăng nhập liên tiếp,ngày đăng nhập,lịch đăng nhập,đăng nhập liên tục|Chọn mốc ngày và tránh nhận hai lần.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tools/Installer/Tests/HubTests.cs

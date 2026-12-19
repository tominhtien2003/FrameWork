<!-- FrameWork Knowledge v1 ec2d893d5975da0b8aeb7f39dc1364e5ddefc9b879654db89ad9a9daec2317bc -->
# DailyLogin

Gọi DailyLoginService.RefreshDay khi đổi ngày. Dùng SaveKey riêng và phục hồi thưởng chờ sau khởi tạo.

- DailyLogin/DailyLoginConfig.cs #aeaef14dcdad DailyLoginDay DailyLoginConfig
- DailyLogin/DailyLoginManager.cs #405de8ba5b72 DailyLoginManager Acknowledge Initialize Claim Save
- DailyLogin/DailyLoginService.cs #eaff7e72eb33 DailyLoginService GetDay GetStatus RefreshDay Claim CaptureState
- DailyLogin/DailyLoginState.cs #182f5d99f357 DailyLoginDayStatus DailyLoginState
- DailyLogin/README.md

## API contracts
- @DailyLoginService|đăng nhập mỗi ngày,đăng nhập hàng ngày,chuỗi đăng nhập,quà mỗi ngày,quà hàng ngày,ngày liên tiếp,điểm danh,quà đăng nhập,đăng nhập liên tiếp|Chọn mốc ngày và tránh nhận hai lần.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tools/Installer/Tests/HubTests.cs

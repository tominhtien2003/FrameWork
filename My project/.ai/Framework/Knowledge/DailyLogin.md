<!-- FrameWork Knowledge v1 21a8e2e0483a1321f6f2f66b038fb67dfc30ff2a518edb9cdaea082f9c124cac -->
# DailyLogin

Gọi DailyLoginService.RefreshDay khi đổi ngày. Dùng SaveKey riêng và phục hồi thưởng chờ sau khởi tạo.

- DailyLogin/DailyLoginConfig.cs #aeaef14dcdad DailyLoginDay DailyLoginConfig
- DailyLogin/DailyLoginManager.cs #405de8ba5b72 DailyLoginManager Acknowledge Initialize Claim Save
- DailyLogin/DailyLoginService.cs #eaff7e72eb33 DailyLoginService GetDay GetStatus RefreshDay Claim CaptureState
- DailyLogin/DailyLoginState.cs #182f5d99f357 DailyLoginDayStatus DailyLoginState
- DailyLogin/README.md

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tools/Installer/Tests/HubTests.cs

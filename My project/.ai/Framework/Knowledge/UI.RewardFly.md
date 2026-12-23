<!-- FrameWork Knowledge v1 b9e2c34c211dbf106769d00ce1bc0c923fa85ece61a8b8f4ab7a5e7dedde419b -->
# UI.RewardFly

RewardFlyManager.ShowUI nhận RectTransform, ShowWorld cần camera. Không cấp tiền dựa trên số icon đã phát.

- UI/RewardFly/RewardFlyIcon.prefab
- UI/RewardFly/RewardFlyManager.cs #452af5154bfb RewardFlyManager Initialize RefreshCanvas ShowUI ShowScreen ShowWorld Clear
- UI/RewardFly/RewardFlyView.cs #b82c0c81063c RewardFlyView OnInit OnReturn

## API contracts
- @RewardFlyManager|~bay lên,thu về,thanh vàng,bay về,bay vào,bay tới,bay đến,tiền bay,vàng bay,đồng xu bay,bay từ & thanh,bay & huy chương,đá quý bay,kim cương bay,phần thưởng bay,hiệu ứng bay|Tách trình diễn và cấp thưởng.

## Test nhắc tên kiểu
- Tests/Runtime/ReviewGameplayTests.cs

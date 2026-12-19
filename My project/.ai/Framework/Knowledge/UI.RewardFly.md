<!-- FrameWork Knowledge v1 f4467aea90a4e8c01be929297743116708f64cc6907ed58b1774e102fc7f00e8 -->
# UI.RewardFly

RewardFlyManager.ShowUI nhận RectTransform, ShowWorld cần camera. Không cấp tiền dựa trên số icon đã phát.

- UI/RewardFly/RewardFlyIcon.prefab
- UI/RewardFly/RewardFlyManager.cs #452af5154bfb RewardFlyManager Initialize RefreshCanvas ShowUI ShowScreen ShowWorld Clear
- UI/RewardFly/RewardFlyView.cs #b82c0c81063c RewardFlyView OnInit OnReturn

## API contracts
- @RewardFlyManager|bay lên,thu về,thanh vàng,bay về,bay vào,bay tới,bay đến,tiền bay,vàng bay,đồng xu bay|Tách trình diễn và cấp thưởng.

## Test nhắc tên kiểu
- Tests/Runtime/ReviewGameplayTests.cs

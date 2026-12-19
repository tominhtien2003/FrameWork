<!-- FrameWork Knowledge v1 b12db64bf5a094bff6a130d80b793f3f4e0a3193d31d161453064e4c28474803 -->
# UI.Wheel Lucky

PopupWheelLuckySimple cần một handler quảng cáo và một nơi cấp thưởng. Kiểm tra pending trước lượt tiếp theo.

- UI/Wheel Lucky/Group 31.png
- UI/Wheel Lucky/Item.prefab
- UI/Wheel Lucky/ItemWheelLuckyView.cs #a318fe6afef4 ItemWheelLuckyView Bind OnReturn
- UI/Wheel Lucky/LuckyWheelConfig.cs #d5a553c29a96 LuckyWheelSlot LuckyWheelConfig GetAngleRange GetSlotIndex
- UI/Wheel Lucky/LuckyWheelService.cs #c87d8a2b9c2a WheelReward WheelRewardHandler LuckyWheelService Spin
- UI/Wheel Lucky/LuckyWheelSimpleConfig.asset
- UI/Wheel Lucky/Polygon 1.png
- UI/Wheel Lucky/PopupWheelLuckySimple.cs #2eaae4cac159 PopupWheelLuckySimple GetCurrentSlotIndex Acknowledge RebuildSlots Spin ResolveAd RefreshUI RequestClose
- UI/Wheel Lucky/ic_ads.png

## API contracts
- @LuckyWheelConfig|quay trúng,vòng quay,vòng thưởng,ô quà,vòng xoay,kim quay,quay số,vòng xoay,vòng quay,quay may mắn,quay miễn phí,lượt quay|Kiểm tra trọng số và giao dịch nhận.

## Test nhắc tên kiểu
- Tests/Editor/WheelSimulationTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/PoolWarmupRegressionTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
- Tools/Installer/Tests/HubTests.cs

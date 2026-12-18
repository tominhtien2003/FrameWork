<!-- FrameWork Knowledge v1 aafda7199fe3b98e159ec2540c5b644180abac86dfd0b7ac9c514b848eacf842 -->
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

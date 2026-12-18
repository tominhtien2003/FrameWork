<!-- FrameWork Knowledge v1 28a7916148ac79d5011c0fd045f390795896ba44ffc3a0da60b4a21e84f0a576 -->
# Tasks

Dùng DailyTaskService.RefreshDay và GetProgress theo taskId. Giữ SaveKey riêng cho từng bảng.

- Tasks/DailyTaskConfig.cs #384fe11a1356 TaskBoardMode DailyTaskConfig
- Tasks/DailyTaskManager.cs #8d05c15e7408 DailyTaskManager Acknowledge Initialize ClaimTask ClaimReward Save
- Tasks/DailyTaskService.cs #370180637220 DailyTaskService RefreshDay GetTask GetProgress IsClaimed CanClaim AddProgress GetAdsWatched CanWatchAd AddAdProgress CompleteTask Claim TrySpendStars CaptureState
- Tasks/README.md
- Tasks/TaskDefinition.cs #b2ffc6ce0f4c TaskDefinition TaskReward TaskProgress TaskAdProgress DailyTaskState
- Tasks/TaskKey.cs #986b5e322c28 TaskProgressKey TaskRewardKey

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
- Tools/Installer/Tests/HubTests.cs

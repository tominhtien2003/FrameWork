<!-- FrameWork Knowledge v1 0b6b63be89d60f43d8254d718fd128db9bad7f1f38ab2470d48385d01e4c79e6 -->
# Tasks

Dùng DailyTaskService.RefreshDay và GetProgress theo taskId. Giữ SaveKey riêng cho từng bảng.

- Tasks/DailyTaskConfig.cs #384fe11a1356 TaskBoardMode DailyTaskConfig
- Tasks/DailyTaskManager.cs #8d05c15e7408 DailyTaskManager Acknowledge Initialize ClaimTask ClaimReward Save
- Tasks/DailyTaskService.cs #370180637220 DailyTaskService RefreshDay GetTask GetProgress IsClaimed CanClaim AddProgress GetAdsWatched CanWatchAd AddAdProgress CompleteTask Claim TrySpendStars CaptureState
- Tasks/README.md
- Tasks/TaskDefinition.cs #b2ffc6ce0f4c TaskDefinition TaskReward TaskProgress TaskAdProgress DailyTaskState
- Tasks/TaskKey.cs #986b5e322c28 TaskProgressKey TaskRewardKey

## API contracts
- @DailyTaskService|chỉ tiêu ngày,nhiệm vụ hôm nay,nhiệm vụ hằng ngày,nhiệm vụ hàng ngày,nhiệm vụ mỗi ngày,nhiệm vụ trong ngày,nhiệm vụ ngày,daily quest|Tách SaveKey từng bảng.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
- Tools/Installer/Tests/HubTests.cs

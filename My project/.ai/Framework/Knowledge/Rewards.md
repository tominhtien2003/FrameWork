<!-- FrameWork Knowledge v1 1e1da04ac4b85d76d34488df5d082aea75b38876b5318a9b5ddbebeef1da6444 -->
# Rewards

Dùng RewardService.Bind làm nơi cấp duy nhất. Recover sau khi nguồn sẵn sàng, giữ pending nếu thất bại và Dispose khi kết thúc.

- Rewards/README.md
- Rewards/RewardService.cs #4b8b2d440d51 GrantResult IRewardSource RewardService TryGrant Recover Bind Unbind Dispose

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs

<!-- FrameWork Knowledge v1 ac031152d5976e179da097ba2ad3e70bcefaf9508b1a3f84a6c90e6476399bd3 -->
# Rewards

Dùng RewardService.Bind làm nơi cấp duy nhất. Recover sau khi nguồn sẵn sàng, giữ pending nếu thất bại và Dispose khi kết thúc.

- Rewards/README.md
- Rewards/RewardService.cs #4b8b2d440d51 GrantResult IRewardSource RewardService TryGrant Recover Bind Unbind Dispose

## API contracts
- @RewardService|nhận thêm,xem hết quảng cáo,nhận quà,trao quà,tặng quà,trao thưởng,nhận quà,phát quà,phát thưởng,phần thưởng,nhận lại,nhận quà,quà tặng,nhận hai lần,cấp quà,cấp trùng,nhận trùng,thưởng bị gián đoạn|Giữ pending và kiểm tra idempotency khi recover.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs

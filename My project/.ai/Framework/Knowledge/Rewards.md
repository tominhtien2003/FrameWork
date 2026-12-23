<!-- FrameWork Knowledge v1 190205cee8aa2faaefa4af8dde4aefc4ba9e2bc1300805eb707947cde008246f -->
# Rewards

Dùng RewardService.Bind làm nơi cấp duy nhất. Recover sau khi nguồn sẵn sàng, giữ pending nếu thất bại và Dispose khi kết thúc.

- Rewards/README.md
- Rewards/RewardService.cs #4b8b2d440d51 GrantResult IRewardSource RewardService TryGrant Recover Bind Unbind Dispose

## API contracts
- @RewardService|nhận thêm,xem hết quảng cáo,~nhận quà,trao quà,tặng quà,trao thưởng,phát quà,phát thưởng,phần thưởng,nhận lại,quà tặng,nhận hai lần,cấp quà,cấp trùng,nhận trùng,thưởng bị gián đoạn,quảng cáo nhận quà,xem để nhận quà,cho nhận quà,mã thưởng,cấp hai lần,cấp lặp,trùng thưởng|Giữ pending và kiểm tra idempotency khi recover.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs

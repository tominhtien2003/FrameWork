<!-- FrameWork Knowledge v1 94553a89e34f96b091ba41fb6542c230c5d9858e371e03b26d8dc2ce138ca8f8 -->
# Timing

Giữ TimerHandle để Cancel khi chủ sở hữu kết thúc. Chọn thời gian scaled hoặc unscaled khi dùng Cooldown.TryStart.

- Timing/Cooldown.cs #d54865e4762d Cooldown TryStart IsReady Remaining Progress GetHandle Clear
- Timing/Cooldown.md
- Timing/FrameWork.Core.asmref #07575c1f291a
- Timing/TimerHandle.cs #aec8adf5c68c TimerHandle Cancel Pause Resume Reset Equals GetHashCode
- Timing/TimerService.cs #1c54b4dd020f TimerService Start Repeat CancelAll
- Timing/TimerService.md
- Timing/TimerServiceRunner.cs #dd78307aa0a1

## API contracts
- @TimerService|~giây,thời hạn,bộ hẹn giờ,giới hạn thời gian,cứ mỗi,đếm giờ,hẹn giờ,bộ đếm,định kỳ,~hủy lịch,sau vài giây,đến hạn,đếm lùi,hết hạn,hẹn sau,dừng n giây,chờ n giây,~trong n giây,sau n giây,mỗi n giây,cách nhau n giây,hết n giây,đếm ngược n giây,hủy lịch gọi,đặt bộ đếm,đặt thời gian|Giữ TimerHandle và hủy khi dọn dẹp.
- @Cooldown|chờ trước khi,thời gian chờ,hồi chiêu,thời gian hồi,thời gian dùng lại|Chọn thời gian scaled hoặc unscaled.

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase1Tests.cs

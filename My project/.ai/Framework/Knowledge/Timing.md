<!-- FrameWork Knowledge v1 3b1ccd3ba10dbf0f21dfcfa0c7a199e24c8b731f4f2a18687cde55fe3a53953c -->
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
- @TimerService|giây,thời hạn,bộ hẹn giờ,giới hạn thời gian,cứ mỗi,đếm giờ,hẹn giờ,bộ đếm,định kỳ,hủy lịch,sau vài giây,đến hạn,đếm lùi|Giữ TimerHandle và hủy khi dọn dẹp.
- @Cooldown|chờ trước khi,thời gian chờ,hồi chiêu,thời gian hồi,thời gian dùng lại|Chọn thời gian scaled hoặc unscaled.

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase1Tests.cs

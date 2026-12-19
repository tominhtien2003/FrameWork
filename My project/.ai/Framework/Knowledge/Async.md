<!-- FrameWork Knowledge v1 1b0f0b8815c52c494b27ab7a0fbeb8c31231e01aacfe1f9efa3c072a27b202fa -->
# Async

Truyền CancellationToken cho AsyncWait.NextFrame và hủy khi chủ sở hữu kết thúc. Kiểm tra backend Task hoặc UniTask.

- Async/AsyncWait.cs #182dabd43738 AsyncWait Seconds NextFrame Frames Until
- Async/AsyncWaitRunner.cs #46da3da6d455
- Async/FrameWork.Core.asmref #07575c1f291a
- Async/README.md

## API contracts
- @AsyncWait|chờ một frame,đợi một frame,hủy tác vụ,bất đồng bộ|Hủy theo vòng đời chủ thể.

## Test nhắc tên kiểu
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs

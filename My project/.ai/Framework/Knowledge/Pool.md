<!-- FrameWork Knowledge v1 f37bc8975af226e5488d11929fbf023cf9270f34c9e2a82b303d8e8b16583ad8 -->
# Pool

PoolManager.CreatePreplaced dùng slot sẵn có. Xử lý hết slot, dọn callback trước khi PoolItem.ReturnToPool.

- Pool/FrameWork.Core.asmref #07575c1f291a
- Pool/MT_PoolManager.cs #e79ad0e71f6f MT_PoolManager
- Pool/PoolItem.cs #f6259f21f61c PoolItem CanAutoReturn OnInit OnGet OnReturn ReturnToPool AutoReturnAfter CancelAutoReturn ActivePool DeActivePool
- Pool/PoolManager.cs #be565edcc440 PoolExhaustionPolicy IPool IManagedPool ComponentPool ResetStatistics FromPreplaced ScheduleWarmup Warmup TrimInactive TrimOnLowMemory Dispose Get TryGet Return ReturnAll ScheduleAutoReturn CancelAutoReturn UpdateAutoReturns LeaseId IsActive ForEachActive PoolManager CreatePreplaced Create
- Pool/README.md

## API contracts
- @PoolManager|lấy ra dùng tiếp,dùng lại lần sau,tái dùng đối tượng,thu hồi để dùng lại,pool,pooling,tái sử dụng,dùng lại,trả về kho,dùng lại đạn,tái dùng,thu hồi đạn,tái chế,thu hồi đối tượng,trả lại,không tạo mới,trả đạn,~tạo sẵn,không instantiate,đạn bay,~viên đạn,đối tượng có sẵn,thuê lại,enemy pool manager|Chọn CreatePreplaced cho slot sẵn có. Kiểm tra hết slot.
- @PoolItem|trả về pool,trả pool,tự trả,tự thu hồi,đạn hết hạn|Hủy lịch cũ khi đổi chủ.

## Test nhắc tên kiểu
- Tests/Runtime/AuthoredPoolLostSlotTests.cs
- Tests/Runtime/AuthoredPoolTestItem.cs
- Tests/Runtime/AuthoredPoolTestManager.cs
- Tests/Runtime/AuthoredPoolTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/PoolWarmupRegressionTests.cs
- Tests/Runtime/ReturnOnceOnGetItem.cs
- Tests/Runtime/ReviewCallbackItem.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs

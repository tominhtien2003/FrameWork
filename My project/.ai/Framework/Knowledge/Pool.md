<!-- FrameWork Knowledge v1 2bca1310d528b1013a7fef3cc423752b1014e8e578345b0c0b21e6866259f777 -->
# Pool

PoolManager.CreatePreplaced dùng slot sẵn có. Xử lý hết slot, dọn callback trước khi PoolItem.ReturnToPool.

- Pool/FrameWork.Core.asmref #07575c1f291a
- Pool/MT_PoolManager.cs #e79ad0e71f6f MT_PoolManager
- Pool/PoolItem.cs #f6259f21f61c PoolItem CanAutoReturn OnInit OnGet OnReturn ReturnToPool AutoReturnAfter CancelAutoReturn ActivePool DeActivePool
- Pool/PoolManager.cs #be565edcc440 PoolExhaustionPolicy IPool IManagedPool ComponentPool ResetStatistics FromPreplaced ScheduleWarmup Warmup TrimInactive TrimOnLowMemory Dispose Get TryGet Return ReturnAll ScheduleAutoReturn CancelAutoReturn UpdateAutoReturns LeaseId IsActive ForEachActive PoolManager CreatePreplaced Create
- Pool/README.md

## API contracts
- @PoolManager|pool,pooling,tái sử dụng,dùng lại,trả về kho,dùng lại đạn,tái dùng,thu hồi đạn,tái chế,thu hồi đối tượng,trả lại,không tạo mới,trả đạn,tạo sẵn,không instantiate,đạn bay,viên đạn,đối tượng có sẵn,thuê lại,enemy pool manager|Chọn CreatePreplaced cho slot sẵn có. Kiểm tra hết slot.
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

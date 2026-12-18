<!-- FrameWork Knowledge v1 bc55b92dcf6955bd693d84217fe7c05e5f5f54cf60e8b004f7ec1d0ce5838f2f -->
# Pool

PoolManager.CreatePreplaced dùng slot sẵn có. Xử lý hết slot, dọn callback trước khi PoolItem.ReturnToPool.

- Pool/FrameWork.Core.asmref #07575c1f291a
- Pool/MT_PoolManager.cs #e79ad0e71f6f MT_PoolManager
- Pool/PoolItem.cs #f6259f21f61c PoolItem CanAutoReturn OnInit OnGet OnReturn ReturnToPool AutoReturnAfter CancelAutoReturn ActivePool DeActivePool
- Pool/PoolManager.cs #be565edcc440 PoolExhaustionPolicy IPool IManagedPool ComponentPool ResetStatistics FromPreplaced ScheduleWarmup Warmup TrimInactive TrimOnLowMemory Dispose Get TryGet Return ReturnAll ScheduleAutoReturn CancelAutoReturn UpdateAutoReturns LeaseId IsActive ForEachActive PoolManager CreatePreplaced Create
- Pool/README.md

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

<!-- FrameWork Knowledge v1 555d9e3bc9e547a5142ee9844724b53cb2efb3f4c6820c3cadf9ca9de3878835 -->
# Targeting

TargetScanner.TryFindBest ưu tiên điểm cao rồi khoảng cách gần. Xử lý false trước khi điều khiển tấn công.

- Targeting/FrameWork.Gameplay.asmref #42d62c7d1329
- Targeting/README.md
- Targeting/ScanTarget.cs #f628e1fa463b ScanTarget SetTargetable SetTeam
- Targeting/SpatialGrid.cs #accac45792f5 SpatialGrid Upsert Remove Query
- Targeting/TargetScanner.cs #b2494adf957c TargetScanPhysics TargetTagSource TargetScanHit TargetScanner Warmup Clear HighestPriority LowestHealth TryFindBest TryFindNearest Scan ScanNonAlloc

## API contracts
- @TargetScanner|tìm địch,quét địch,trong tầm,ngắm bắn,chọn đối thủ,chọn địch,địch gần nhất,tìm quái,quái gần nhất,tìm player,tìm người chơi,mục tiêu,trong phạm vi,xa nhất,phạm vi phát hiện,tầm nhìn,lọc phe,đối thủ gần nhất,phát hiện địch,phát hiện player,con mồi,~gần nhất,ưu tiên địch,ít máu nhất,lọc theo layer,enemy detection,enemy detector,tìm gần nhất,chọn mục tiêu,đối tượng gần nhất,tìm đối thủ|Kiểm tra false, team mask, marker và PhysicsBufferFull.
- @SpatialGrid|truy vấn vùng,lân cận,lưới không gian,bán kính|Cập nhật vị trí khi di chuyển và gỡ khi despawn.

## Test nhắc tên kiểu
- Features/Tests/Editor/PrefabFactoryTests.cs
- Tests/Runtime/FactoryActorTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

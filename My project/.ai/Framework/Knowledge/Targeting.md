<!-- FrameWork Knowledge v1 5c91769258a34e6bfb44ee915d0e6ba62c866f55f26505928cb7d4925f4aca8a -->
# Targeting

TargetScanner.TryFindBest ưu tiên điểm cao rồi khoảng cách gần. Xử lý false trước khi điều khiển tấn công.

- Targeting/FrameWork.Gameplay.asmref #42d62c7d1329
- Targeting/README.md
- Targeting/ScanTarget.cs #f628e1fa463b ScanTarget SetTargetable SetTeam
- Targeting/SpatialGrid.cs #accac45792f5 SpatialGrid Upsert Remove Query
- Targeting/TargetScanner.cs #b2494adf957c TargetScanPhysics TargetTagSource TargetScanHit TargetScanner Warmup Clear HighestPriority LowestHealth TryFindBest TryFindNearest Scan ScanNonAlloc

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

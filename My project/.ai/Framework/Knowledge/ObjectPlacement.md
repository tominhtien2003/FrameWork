<!-- FrameWork Knowledge v1 c0301919ceefb809a655864e1bb6277af4281afd0b9fbf42291801b057f7efa4 -->
# ObjectPlacement

PlacementController.TryPlace cần parent hoạt động nếu có. Với pool dùng TryReserveCurrent và Release khi lấy vật lỗi hoặc trả vật.

- ObjectPlacement/Examples/Object Placement Playground.unity
- ObjectPlacement/Examples/ObjectPlacementPlayground.cs #a5490070a898 ObjectPlacementPlayground
- ObjectPlacement/PlacementBoard.cs #56828db6275c PlacementStatus PlacementBoard TrySetBlocked Check TryReserve PlacementReservation Release
- ObjectPlacement/PlacementController.cs #425236b65d2b PlacementController AimSnap AimSurface Configure Begin Aim AimCell ClearAim Rotate TryPlace TryReserveCurrent Cancel
- ObjectPlacement/PlacementGrid.cs #62f6c3172538 PlacementGrid TryGetCell GetCenter GetPose
- ObjectPlacement/PlacementItem.cs #5cc64a541339 PlacementItem
- ObjectPlacement/PlacementLayout.cs #75e0ddf05e1b PlacementLayout GetObject TryPlace TryMove TryRemove Undo Redo SaveJson LoadJson
- ObjectPlacement/PlacementObject.cs #207318f018e3 PlacementObject Remove
- ObjectPlacement/PlacementPreview.cs #eaef252bf040 PlacementPreview Show Hide
- ObjectPlacement/README.md
- ObjectPlacement/Tests/Editor/FrameWork.ObjectPlacement.Tests.asmdef #387cab9605be
- ObjectPlacement/Tests/Editor/PlacementBoardTests.cs #8994e46cc33e

## Test nhắc tên kiểu
- ObjectPlacement/Tests/Editor/PlacementBoardTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

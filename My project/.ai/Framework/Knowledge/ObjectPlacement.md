<!-- FrameWork Knowledge v1 ca78a4d5e2257e38c636d907a6018ef4eee75d1a15c8911077eeebade4bc3113 -->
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

## API contracts
- @PlacementBoard|trước khi đặt,xem trước vị trí,đặt chồng,xoay vật,công trình,xây chồng,tháp pháo,lên lưới,xuống lưới,xoay tháp,kéo thả,xây tháp,đặt lên,đặt bẫy,ô đất,đặt nhà,đặt tháp,đặt công trình,đặt lên ô,mảnh đất,cây trồng,đặt cây,ô bị chiếm,chiếm ô,ô lưới,ô đã bị chiếm,đặt trụ,lưới xây dựng,xoay công trình|Giải phóng reservation khi thất bại.

## Test nhắc tên kiểu
- ObjectPlacement/Tests/Editor/PlacementBoardTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

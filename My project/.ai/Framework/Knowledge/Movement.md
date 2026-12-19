<!-- FrameWork Knowledge v1 7fc4411defc3871712074652ba6bb31c41fabaa38ce77da7452bc29534db68f8 -->
# Movement

Kiểm tra backend NavMeshMovement hoặc TweenMovement của MovementController. Xử lý MoveTo trả false khi không thể di chuyển.

- Movement/FrameWork.Gameplay.asmref #42d62c7d1329
- Movement/MovementController.cs #dc2bd27b72bf MovementController Pause Resume MoveTo Dash Knockback FollowTarget Orbit Warp Stop SetSystem
- Movement/MovementSystem.cs #e5f55b13e359 MovementStatus MovementSystem MoveTo Warp Stop
- Movement/NavMeshMovement.cs #7d13e4edd7c4 NavMeshMovement Stop
- Movement/README.md
- Movement/TweenMovement.cs #796571df1773 TweenMovement MoveToOver Stop
- Movement.Waypoints.md

## API contracts
- @MovementController|đuổi,chạy theo,bám theo,đi tới,đi đến,chạy tới,chạy đến,đổi tốc độ,tiến tới,đi theo,chạy về,lái xe,di chuyển,dừng di chuyển,chạy đuổi,né vật cản,đích đến,tìm đường|Kiểm tra ActiveSystem và kết quả MoveTo.
- @NavMeshMovement|nav mesh,đích đến,tìm đường,tránh vật cản,đi vòng|Cần NavMesh hợp lệ.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

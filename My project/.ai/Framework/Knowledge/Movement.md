<!-- FrameWork Knowledge v1 2cbb7ec23159693d3464eb3dcbb3e81422462a8608c1c43d393e7c3c2965b263 -->
# Movement

Kiểm tra backend NavMeshMovement, TweenMovement hoặc Steering2DMovement của MovementController. Xử lý MoveTo trả false khi không thể di chuyển.

- Movement/FrameWork.Gameplay.asmref #42d62c7d1329
- Movement/MovementController.cs #dc2bd27b72bf MovementController Pause Resume MoveTo Dash Knockback FollowTarget Orbit Warp Stop SetSystem
- Movement/MovementSystem.cs #e5f55b13e359 MovementStatus MovementSystem MoveTo Warp Stop
- Movement/NavMeshMovement.cs #7d13e4edd7c4 NavMeshMovement Stop
- Movement/README.md
- Movement/Steering2DMovement.cs #41be464e5e03 Steering2DMovement Stop
- Movement/TweenMovement.cs #796571df1773 TweenMovement MoveToOver Stop
- Movement.Waypoints.md

## API contracts
- @MovementController|~áp sát,chạy áp sát,tiến sát,lao sát,áp sát mục tiêu,lướt theo hướng,lướt tới,lướt về phía,dash,đuổi,chạy theo,bám theo,đi tới,đi đến,chạy tới,chạy đến,đổi tốc độ,tiến tới,~đi theo,chạy về,lái xe,di chuyển,dừng di chuyển,chạy đuổi,né vật cản,đích đến,tìm đường,hất lùi,đẩy lùi,lùi n mét,lùi lại n mét,knockback,lao nhanh,lao tới,lao về phía,lướt nhanh,lướt về,lướt qua,lướt theo|Kiểm tra ActiveSystem và kết quả MoveTo.
- @NavMeshMovement|nav mesh,đích đến,tìm đường,tránh vật cản,đi vòng|Cần NavMesh hợp lệ.
- @Steering2DMovement|di chuyển 2d,steering 2d,movement 2d,rigidbody2d movement|Gắn cùng MovementController; tự giữ trục Z.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/GameplayStage2Tests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

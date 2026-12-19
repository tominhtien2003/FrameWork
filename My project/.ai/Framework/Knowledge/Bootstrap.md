<!-- FrameWork Knowledge v1 d260e173f1770d9d60f25ee7b4477dfc6afb902bcacb7a9d322cdfa622e54c9d -->
# Bootstrap

GameBootstrap.Initialize rồi StartServices. Release hủy Context cũ, cần lấy lại sau khi khởi động.

- Bootstrap/FrameWork.Core.asmdef #629630b5aab9
- Bootstrap/GameBootstrap.cs #345f86589dbe BootstrapState GameBootstrap Get TryGet Initialize StartServices Release
- Bootstrap/IGameService.cs #b795a7e665b8 IGameService
- Bootstrap/ServiceScope.cs #bc5b6a242b46 ServiceScope CreateChild Register TryGet Get Dispose

## API contracts
- @ServiceScope|đăng ký dịch vụ,khởi động game,khởi tạo dịch vụ|Dọn theo scope.

## Test nhắc tên kiểu
- Tests/Runtime/HubScopeTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tools/Installer/Tests/HubTests.cs

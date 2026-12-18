<!-- FrameWork Knowledge v1 7f1ef29e066e86d38642fab326023e729d342b8863ab9f76494444ab10cb8611 -->
# Bootstrap

GameBootstrap.Initialize rồi StartServices. Release hủy Context cũ, cần lấy lại sau khi khởi động.

- Bootstrap/FrameWork.Core.asmdef #629630b5aab9
- Bootstrap/GameBootstrap.cs #345f86589dbe BootstrapState GameBootstrap Get TryGet Initialize StartServices Release
- Bootstrap/IGameService.cs #b795a7e665b8 IGameService
- Bootstrap/ServiceScope.cs #bc5b6a242b46 ServiceScope CreateChild Register TryGet Get Dispose

## Test nhắc tên kiểu
- Tests/Runtime/HubScopeTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tools/Installer/Tests/HubTests.cs

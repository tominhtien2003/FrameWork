<!-- FrameWork Knowledge v1 89359e5be7c82a1b00e5c935d37b3a9100d6c40c9ed73b9b96b5829b619c8288 -->
# Foundation

Tra SaveService theo profile, SceneService cho cảnh và ResourceService cho asset. Kiểm tra backend và bản sao lưu trước khi chuyển dữ liệu.

- Foundation/Addressables/AddressablesProvider.cs #d724ae8cecc5 AddressablesProvider LoadAsync Release
- Foundation/Addressables/FrameWork.Addressables.asmdef #b1fc3b59c653
- Foundation/Foundation Playground.unity
- Foundation/FoundationPlayground.cs #4d5e362da567 FoundationPlayground
- Foundation/FrameWork.Foundation.asmdef #c542cf0090f5
- Foundation/GameConfig.cs #6753042830ee GameConfig CreateStore ConfigStore Get Apply
- Foundation/README.md
- Foundation/ResourceService.cs #1fbf492ffd03 IResourceProvider ResourcesProvider LoadAsync Release Collect ResourceLease Dispose ResourceService
- Foundation/SaveService.cs #f36a3fa6f679 ICloudProfile SaveService LoadAsync Get Set Reset ImportLegacy AutoSaveAsync SaveAsync UploadAsync RestoreCloudAsync
- Foundation/SceneService.cs #6367989ab50c SceneService LoadAsync UnloadAsync

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase2Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tools/Installer/Tests/WorkflowTests.cs

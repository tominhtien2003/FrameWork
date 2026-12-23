<!-- FrameWork Knowledge v1 2c3f8df69a342c32f30615dece3c1820b3e811404be975dde326d0c5fd6e0765 -->
# Foundation

Tra SaveService theo profile, SaveContributorHost cho nhiều ISaveContributor cùng SaveMigrationPipeline, IKeyValueStore cho backend, SceneService cho cảnh và ResourceService cho asset.

- Foundation/Addressables/AddressablesProvider.cs #d724ae8cecc5 AddressablesProvider LoadAsync Release
- Foundation/Addressables/FrameWork.Addressables.asmdef #b1fc3b59c653
- Foundation/Foundation Playground.unity
- Foundation/FoundationPlayground.cs #4d5e362da567 FoundationPlayground
- Foundation/FrameWork.Foundation.asmdef #c542cf0090f5
- Foundation/GameConfig.cs #6753042830ee GameConfig CreateStore ConfigStore Get Apply
- Foundation/IKeyValueStore.cs #789e8d6bfee2 IKeyValueStore PlayerPrefsKeyValueStore HasKey GetString SetString DeleteKey Flush MemoryKeyValueStore
- Foundation/ISaveContributor.cs #3461444c1edd ISaveContributor
- Foundation/README.md
- Foundation/ResourceService.cs #1fbf492ffd03 IResourceProvider ResourcesProvider LoadAsync Release Collect ResourceLease Dispose ResourceService
- Foundation/SaveContributorHost.cs #82cf5470881d SaveContributorHost Register Unregister CaptureAll RestoreAll ResetAll
- Foundation/SaveMigrationPipeline.cs #9289ff8b1c81 SaveMigrationPipeline StepKey Equals GetHashCode Register Migrate
- Foundation/SaveService.cs #f36a3fa6f679 ICloudProfile SaveService LoadAsync Get Set Reset ImportLegacy AutoSaveAsync SaveAsync UploadAsync RestoreCloudAsync
- Foundation/SceneService.cs #6367989ab50c SceneService LoadAsync UnloadAsync

## API contracts
- @SaveService|mất tiến trình,tắt game rồi mở lại,lần sau mở game,lưu kỷ lục,lưu điểm cao,qua các lần chơi,giữ tiến trình,ghi nhớ,thoát game,thoát trò chơi,thoát ứng dụng,~mở lại game,lần chơi sau,lưu trạng thái,lưu lại,lưu tiến trình,bản lưu,tự lưu,lưu tự động,dữ liệu hỏng,dự phòng,hồ sơ,tệp lưu,file lưu,save game,autosave,sao lưu,dữ liệu cũ,đồng bộ đám mây,khôi phục dữ liệu,save manager|Thử migration trên bản sao và xác minh backup.
- @SceneService|chuyển sang cảnh,tiến độ tải cảnh,đổi scene,chuyển cảnh,đổi cảnh,màn tiếp theo,màn mới,tải màn,chuyển màn,load scene|Kiểm tra scene đích và lỗi tải.
- @ResourceService|tải asset,tải prefab,giải phóng tài nguyên,tải bất đồng bộ,quản lý tài nguyên|Giải phóng lease đúng chủ sở hữu.
- @ConfigStore|~cấu hình,cấu hình game,config store|Kiểm tra giá trị thiếu hoặc sai kiểu.
- @SaveContributorHost|gộp save,lưu nhiều module,save contributor,save migration,schema version,di trú dữ liệu|Đăng ký ISaveContributor với SaveKey duy nhất và không dùng hậu tố .__ver.
- @SaveMigrationPipeline|nâng cấp dữ liệu cũ,migration v1 v2,chuyển đổi save|Chặn downgrade và đảm bảo không thiếu bước version.
- @IKeyValueStore|adapter lưu trữ,memory store,playerprefs store|Dùng MemoryKeyValueStore cho unit test sạch.

## Test nhắc tên kiểu
- Tests/Runtime/CoreBaseStage1Tests.cs
- Tests/Runtime/RoadmapPhase2Tests.cs
- Tests/Runtime/RoadmapPhase5Tests.cs
- Tools/Installer/Tests/WorkflowTests.cs

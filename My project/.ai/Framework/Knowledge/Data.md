<!-- FrameWork Knowledge v1 a5c473958c8e6adcf11ac3472354d12b067b3f3d2b5a49fd583117c5a69b14d0 -->
# Data

Đối chiếu DataController và PrefData trước khi ghi số dư. Không xóa riêng khóa thứ tự của PendingReward.

- Data/Data.prefab
- Data/DataController.cs #21674bdc9996 DataController
- Data/PendingReward.cs #379b8cea338a PendingReward
- Data/PrefData.cs #805975291e4a PrefData GetExam SetExam

## API contracts
- @PrefData|playerprefs,lưu tùy chọn,cài đặt cá nhân|Kiểm tra khóa, mặc định và hành vi sau khi mở lại.

## Test nhắc tên kiểu
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RewardSafetyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs

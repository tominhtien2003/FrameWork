<!-- FrameWork Knowledge v1 6edd182f95773d1df13401240a71b87a005e798096fbda892fbfb93b84512bd5 -->
# GameTime

Dùng GameTime.Pause và Resume cho nhịp game. Đối chiếu GameTime.Clock khi tính ngày thưởng.

- GameTime/GameClock.cs #a40fea174a19 GameClock SyncServer Advance OfflineSince
- GameTime/GameTime.cs #45fe2d5d57d7 GameTime Pause Resume
- GameTime/GameTimeController.cs #df60d22b7d68 GameTimeController Pause Resume SetSpeed
- GameTime/README.md

## API contracts
- @GameClock|dừng thời gian,dừng trận,tiếp tục trận,tạm ngưng,tạm ngừng,thời gian trong trận,đóng băng,dừng game,tua nhanh,làm chậm,thời gian thực,giờ máy chủ,ngày mới,giờ trong game,đồng hồ,slow motion|Chọn nguồn thời gian theo nghiệp vụ.

## Test nhắc tên kiểu
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs

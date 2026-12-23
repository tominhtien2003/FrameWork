<!-- FrameWork Knowledge v1 bfb3f4ce645b7d926bde8cbbbbb1916e1c1ef6d6e1b71f2dc5530210c9a76945 -->
# GameTime

Dùng GameTime.Pause và Resume cho nhịp game. Đối chiếu GameTime.Clock khi tính ngày thưởng.

- GameTime/GameClock.cs #a40fea174a19 GameClock SyncServer Advance OfflineSince
- GameTime/GameTime.cs #45fe2d5d57d7 GameTime Pause Resume
- GameTime/GameTimeController.cs #df60d22b7d68 GameTimeController Pause Resume SetSpeed
- GameTime/README.md

## API contracts
- @GameClock|~quay chậm,tốc độ cả thế giới,tăng tốc toàn trận,tốc độ trận đấu,tua chậm,time scale,dừng thời gian,dừng trận,tiếp tục trận,tạm ngưng,tạm ngừng,thời gian trong trận,đóng băng,dừng game,tua nhanh,làm chậm,thời gian thực,giờ máy chủ,ngày mới,giờ trong game,~đồng hồ,slow motion,chế độ quay chậm,hiệu ứng quay chậm,ngoại tuyến & thời gian,ngoại tuyến & giờ,ngoại tuyến & phút,offline & thời gian,đồng hồ máy chủ,giờ server|Chọn nguồn thời gian theo nghiệp vụ.

## Test nhắc tên kiểu
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs

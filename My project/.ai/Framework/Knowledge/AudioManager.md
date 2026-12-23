<!-- FrameWork Knowledge v1 81ea21c329a9b7943c2a40bb4cf12c94bf4864348cd94e1aa87c97c409566b07 -->
# AudioManager

AudioManager.Crossfade cần AudioSource dự phòng. Kiểm tra kết quả trước khi đổi trạng thái phát.

- AudioManager/AudioManager.cs #1ab52ba61406 AudioManager UpdateMute Crossfade PlayPriority PlayBgSound PlayShot PlayShotRandomized PlayRandomShot PlayFeedbackShot PlayLoop StopLoop PlayButtonSound
- AudioManager/AudioManager.prefab
- AudioManager/AudioMixer.mixer
- AudioManager/AudioPlaybackHandle.cs #1796edfaf8a7 AudioPlaybackHandle Stop
- AudioManager/FeedbackUsage.md

## API contracts
- @AudioManager|tiếng máy,phát lặp,lặp âm thanh,âm thanh lặp,âm thanh,phát tiếng,nhạc nền,tiếng động,tiếng va chạm,im lặng,tắt tiếng,phát nhạc,tiếng bước chân,tiếng súng,~nhạc,~âm lượng,sfx,hiệu ứng âm thanh,giảm âm lượng,tăng âm lượng,chỉnh âm lượng,tiếng chân,tiếng bước,âm thanh bước chân,tiếng động cơ,đổi nhạc,chuyển & nhạc,nghe nhạc,dừng nhạc,tắt nhạc|Dừng đúng handle và kiểm tra khi tắt âm.

## Test nhắc tên kiểu
- Tests/Runtime/ReviewGameplayTests.cs
- Tools/Installer/Tests/HubTests.cs

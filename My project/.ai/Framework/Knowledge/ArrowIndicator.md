<!-- FrameWork Knowledge v1 787225f03e4487820b093bbfb916e3d7e6c08c1ac0796036748c6f7d5c52dd66 -->
# ArrowIndicator

Dùng ArrowIndicatorHUD và ArrowMarker. Styled Targets hoặc SetStyle chỉnh icon và màu từng mục tiêu. Thử ArrowIndicator Playground. Gọi Untrack trước khi trả target vào pool.

- ArrowIndicator/ArrowGlyph.cs #0bcde42b78b9 ArrowGlyph
- ArrowIndicator/ArrowIndicator.cs #515f6dc3f36c ArrowIndicator Track SetStyle Untrack Clear Refresh
- ArrowIndicator/ArrowMarkerView.cs #c4c893dbf8bc ArrowMarkerView
- ArrowIndicator/Examples/ArrowIndicator Playground.unity
- ArrowIndicator/Examples/ArrowIndicatorPlayground.cs #499582605690 ArrowIndicatorPlayground
- ArrowIndicator/Prefabs/ArrowIndicatorHUD.prefab
- ArrowIndicator/Prefabs/ArrowMarker.prefab
- ArrowIndicator/README.md

## API contracts
- @ArrowIndicator|chỉ hướng,chỉ đường,mũi tên & viền,mũi tên & hướng,đặt mũi tên,offscreen,ngoài màn hình|Track theo mục tiêu, Untrack trước khi trả pool.

## Test nhắc tên kiểu
- Tests/Runtime/IndicatorExtensionTests.cs
- Tests/Runtime/IndicatorPerformanceTests.cs

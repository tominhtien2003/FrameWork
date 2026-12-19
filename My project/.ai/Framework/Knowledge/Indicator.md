<!-- FrameWork Knowledge v1 c3830ca699b28f1b5a7d9c5396ad047814cefe29ad6da9e3be4c4dac9ccbb8af -->
# Indicator

Kiểm tra tầm, ưu tiên và vật cản của IndicatorManager. Phân biệt Display thủ công với EnableAutomaticSelection.

- Indicator/Examples/Indicator Playground.unity
- Indicator/Examples/IndicatorDemo.cs #d7a057baeb84 IndicatorDemo
- Indicator/Prefabs/IndicatorButton.prefab
- Indicator/Prefabs/IndicatorContainer.prefab
- Indicator/Prefabs/IndicatorSystem.prefab
- Indicator/Prefabs/IndicatorTarget.prefab
- Indicator/README.md
- Indicator/Runtime/IndicatorAction.cs #024faf259f54 IndicatorAction TryActivate SetText SetIcon SetBadge SetAvailable Refresh
- Indicator/Runtime/IndicatorChangeListeners.cs #b68681a11f98 Add Remove Invoke
- Indicator/Runtime/IndicatorManager.cs #4673e55036d3 IndicatorManager Display Hide EnableAutomaticSelection
- Indicator/Runtime/IndicatorTarget.cs #47487a8732ed IndicatorTarget CanInteract Register Unregister CollectActions AddAction RemoveAction SetAvailable SetPriority Dismiss Reopen Refresh
- Indicator/UI/9Sliced_2 1.png
- Indicator/UI/ButtonClickCircle.png
- Indicator/UI/Hand 1.png
- Indicator/UI/IndicatorButtonView.cs #3516ba34d18b IndicatorButtonView Bind Clear SetVisible Refresh OnPointerDown OnPointerUp OnPointerClick OnPointerExit
- Indicator/UI/IndicatorContainerView.cs #9add20ac6ac5 IndicatorContainerView Prewarm Bind SetVisible Clear RefreshButtons
- Indicator/UI/OtomanopeeOne-OFL.txt
- Indicator/UI/OtomanopeeOne-Regular SDF.asset
- Indicator/UI/OtomanopeeOne-Regular.ttf
- Indicator/UI/red notice ad 1.png

## API contracts
- @IndicatorTarget|hiển thị nút,nút bấm,mũi tên,chỉ hướng,ngoài khung hình,gợi ý tương tác,biểu tượng tương tác,nói chuyện,đầu npc,sau tường,giữ phím,bấm giữ,nhấn phím,giữ nút,nhấn giữ,hiện nút,tương tác gần,đến gần,tiến lại gần,đi vào vùng|Kiểm tra phạm vi và hủy giữ khi rời tầm. Xác minh riêng hành vi ngoài màn hình.

## Test nhắc tên kiểu
- Tests/Runtime/FeatureViewTests.cs
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RewardPlaygroundTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

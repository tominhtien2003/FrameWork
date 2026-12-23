<!-- FrameWork Knowledge v1 8cd412083505532f46f79f8386ec5b0a64dfe93f99979dbef62617fa5fa356c6 -->
# Indicator

Kiểm tra tầm, ưu tiên và vật cản của IndicatorManager. Ngoài camera ẩn nút, dùng ArrowIndicator để chỉ hướng.

- Indicator/Examples/Indicator Playground.unity
- Indicator/Examples/IndicatorDemo.cs #d7a057baeb84 IndicatorDemo
- Indicator/Prefabs/IndicatorButton.prefab
- Indicator/Prefabs/IndicatorContainer.prefab
- Indicator/Prefabs/IndicatorSystem.prefab
- Indicator/Prefabs/IndicatorTarget.prefab
- Indicator/README.md
- Indicator/Runtime/IndicatorAction.cs #83b90d3e8d50 IndicatorAction SetHoldRepeat SetCooldown TryActivate SetText SetIcon SetBadge SetAvailable Refresh
- Indicator/Runtime/IndicatorChangeListeners.cs #b68681a11f98 Add Remove Invoke
- Indicator/Runtime/IndicatorManager.cs #7dab7e116f20 IndicatorManager Display Hide EnableAutomaticSelection
- Indicator/Runtime/IndicatorTarget.cs #63694adca031 IndicatorTarget CanInteract Register Unregister CollectActions AddAction RemoveAction SetAvailable SetPriority Dismiss Reopen Refresh
- Indicator/UI/9Sliced_2 1.png
- Indicator/UI/ButtonClickCircle.png
- Indicator/UI/Hand 1.png
- Indicator/UI/IndicatorButtonView.cs #c19c057da6b6 IndicatorButtonView Bind Clear SetVisible Refresh OnPointerDown OnPointerUp OnPointerClick OnPointerExit
- Indicator/UI/IndicatorContainerView.cs #9add20ac6ac5 IndicatorContainerView Prewarm Bind SetVisible Clear RefreshButtons
- Indicator/UI/OtomanopeeOne-OFL.txt
- Indicator/UI/OtomanopeeOne-Regular SDF.asset
- Indicator/UI/OtomanopeeOne-Regular.ttf
- Indicator/UI/red notice ad 1.png

## API contracts
- @IndicatorTarget|hiện lời nhắc,lời nhắc tương tác,nhắc mở rương,hiển thị nút,nút bấm,~mũi tên,~chỉ hướng,ngoài khung hình,gợi ý tương tác,biểu tượng tương tác,nói chuyện,đầu npc,~sau tường,giữ phím,bấm giữ,nhấn phím,giữ nút,nhấn giữ,hiện nút,tương tác gần,đến gần,tiến lại gần,đi vào vùng,nhắc tương tác|Rời tầm thì hủy giữ. Mũi tên ngoài camera dùng ArrowIndicator.

## Test nhắc tên kiểu
- Tests/Runtime/FeatureViewTests.cs
- Tests/Runtime/IndicatorExtensionTests.cs
- Tests/Runtime/IndicatorPerformanceTests.cs
- Tests/Runtime/InteractionRegressionTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RewardPlaygroundTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

<!-- FrameWork Knowledge v1 d2ed4775c719665baeb4853c001dc13b4bdcb42449038fbdb2d91c2205eac376 -->
# TutorialConvert

Tra TutorialManager và TutorialSequenceSO. Phân biệt bước chờ tín hiệu TutorialSignal với bước chờ nút tiếp tục.

- TutorialConvert/Condition/Continue/ITutorialContinueSource.cs #18e67f9e1c44 ITutorialContinueSource
- TutorialConvert/Condition/Continue/TutorialContinueCondition.cs #e7eea3a7de75 TutorialContinueCondition Begin End
- TutorialConvert/Condition/ITutorialCondition.cs #4f003fee198e ITutorialCondition
- TutorialConvert/Condition/Signal/TutorialSignal.cs #4dfbaa3c9f8f TutorialSignal Notify
- TutorialConvert/Condition/Signal/TutorialSignalCondition.cs #8b92bb629e80 TutorialSignalCondition Begin End
- TutorialConvert/Condition/TutorialCompletionData.cs #4acb6ea99f0e TutorialCompletionType TutorialCompletionData TryValidate CreateRuntime
- TutorialConvert/Core/TutorialManager.cs #ec46f2907c53 TutorialManager SetCompletionStore Enqueue Continue Stop CancelCurrent CancelAll
- TutorialConvert/Core/TutorialSequenceSO.cs #2552ab0902d1 TutorialSequenceSO TryValidate GetStep
- TutorialConvert/Core/TutorialStepData.cs #3ad7170651c4 TutorialStepData
- TutorialConvert/Event/TutorialEvent.cs #888bf3414a07 TutorialEvent OnActionRegisterTarget Release
- TutorialConvert/Path/Material/Line.png
- TutorialConvert/Path/Material/PathArrows.png
- TutorialConvert/Path/Material/PathMaterial.mat
- TutorialConvert/Path/Material/TutorialPath.shader #a3ad837ad131
- TutorialConvert/Path/TutorialPath.prefab
- TutorialConvert/Path/TutorialPathTarget.cs #28f3761db279 TutorialPathTarget SetStart SetPlayer Show RequestRefresh Hide OnGet OnReturn
- TutorialConvert/Path/TutorialPathVisual.cs #4387855939f8 TutorialPathVisual ApplyStyle
- TutorialConvert/Save/ITutorialCompletionStore.cs #9386f6d74525 ITutorialCompletionStore
- TutorialConvert/Save/PlayerPrefsTutorialCompletionStore.cs #f934b91d5bd1 PlayerPrefsTutorialCompletionStore IsCompleted MarkCompleted
- TutorialConvert/Target/TutorialTarget.cs #508674d4a0e6 TutorialTarget
- TutorialConvert/Target/TutorialTargetHub.cs #f21930130185 TutorialTargetHub Init TryGet Release
- TutorialConvert/Target/TutorialTargetID.cs #94d32261b823 TutorialTargetID
- TutorialConvert/UI/ITutorialView.cs #58ea6e4354c5 ITutorialView
- TutorialConvert/UI/TutorialUIView.cs #06675d42a858 TutorialUIView SetTarget Show Hide SetContinueVisible NotifyContinuePressed

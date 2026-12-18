<!-- FrameWork Knowledge v1 0669f2b725689193570bda36157587a386b410b21c6aaf81df3563e4ed044721 -->
# HFSM

Dùng Hfsm.AddTransition với guard phù hợp và EnableHistory để truy vết. Kiểm tra trạng thái đầu khi tái sử dụng bot.

- HFSM/FrameWork.Gameplay.asmdef #5e883e1573d3
- HFSM/Hfsm.cs #48c0c103acd8 Hfsm AddTransition Transition EnableHistory GetHistory AddState Start ChangeState Stop IsInState Update
- HFSM/HfsmMonitor.cs #052fcba71120
- HFSM/HfsmState.cs #3abc3841e689 HfsmState
- HFSM/README.md
- HFSM/Unity/BotBrain.cs #0a0e626b84c7 BotBrain SetTickManager
- HFSM/Unity/BotTickManager.cs #3760794da5ee BotTickManager

## Test nhắc tên kiểu
- Tests/Editor/FrameworkInspectorTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
- Tests/Runtime/TickProbeBrain.cs

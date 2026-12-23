<!-- FrameWork Knowledge v1 98b4424ad1a2e7f7310cad672660fd4e091f919403bc1d4cc041e1bdf0a57511 -->
# HFSM

Dùng Hfsm.AddTransition với guard phù hợp và EnableHistory để truy vết. Kiểm tra trạng thái đầu khi tái sử dụng bot.

- HFSM/FrameWork.Gameplay.asmdef #5e883e1573d3
- HFSM/Hfsm.cs #48c0c103acd8 Hfsm AddTransition Transition EnableHistory GetHistory AddState Start ChangeState Stop IsInState Update
- HFSM/HfsmMonitor.cs #052fcba71120
- HFSM/HfsmState.cs #3abc3841e689 HfsmState
- HFSM/README.md
- HFSM/Unity/BotBrain.cs #0a0e626b84c7 BotBrain SetTickManager
- HFSM/Unity/BotTickManager.cs #3760794da5ee BotTickManager

## API contracts
- @Hfsm|~chuyển từ,cảnh giác,mất dấu,đổi pha,chuyển pha,chuyển trạng thái,thay đổi hành vi,hành vi,đứng yên sang,idle,state,phân cấp,hfsm,đuổi đánh,trạng thái cha,trạng thái con,trạng thái chiến đấu,về trạng thái,trạng thái phân cấp|Chọn trạng thái đầu và guard trước khi chạy.

## Test nhắc tên kiểu
- Tests/Editor/FrameworkInspectorTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs
- Tests/Runtime/RuntimeAllocationTests.cs
- Tests/Runtime/TickProbeBrain.cs

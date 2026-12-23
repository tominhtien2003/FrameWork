<!-- FrameWork Knowledge v1 87468303a8be7c64cd463f5c1d1ecb8be15b44007952056695cf02858582dace -->
# GameFlow

Dùng GameFlowController hoặc GameFlowService gắn GameBootstrap. Giữ strictTransitions để chặn chuyển trạng thái sai.

- GameFlow/FrameWork.Core.asmref #ad425709b8a7
- GameFlow/GameFlowController.cs #d0770ba0b737 GameFlowState IGameFlowListener GameFlowController AddListener RemoveListener Tick IsTransitionAllowed TryTransitionTo TransitionTo StartLevel BeginCountdown BeginPlaying Pause Resume CompleteWin CompleteLose RequestRevive AdvanceNextLevel ReturnToMenu
- GameFlow/GameFlowService.cs #a234fa722059 GameFlowService Init StartService Release

## API contracts
- @GameFlowController|vòng đời màn chơi,trạng thái game,bắt đầu màn,chơi tiếp,tạm dừng màn,tạm dừng ván,tiếp tục ván,chơi lại ván,thắng thua,~hồi sinh,next level,game flow,level flow,~thắng màn,~thua màn,trạng thái thắng,trạng thái thua,màn thua,trạng thái chơi,bắt đầu lại ván,kết thúc màn|Giữ strictTransitions và gọi Tick theo thời gian gameplay.

## Test nhắc tên kiểu
- Tests/Runtime/CoreBaseStage1Tests.cs

<!-- FrameWork Knowledge v1 9ce7de75aab65013707e4e044809b499b1a68d4d39cfc12960b487a2ea2d2677 -->
# Stats

Định nghĩa khóa và giới hạn trong StatBlock trước khi SetBase. Kiểm tra modifier còn hiệu lực khi tính giá trị.

- Stats/FrameWork.Gameplay.asmref #42d62c7d1329
- Stats/README.md
- Stats/StatBlock.cs #ad957d940179 StatDefinition StatBlock Get SetBase
- Stats/StatService.cs #e11241038dd8 StatService Define DefineDerived Get TryGet SetBase AddFlat AddPercent Multiply SetModifierAmount Remove ClearSource Tick

## API contracts
- @StatBlock|thuộc tính cơ bản,tốc độ tối đa,tốc đánh,sức mạnh,tốc độ đánh,sát thương cơ bản,máu tối đa,chỉ số gốc,chỉ số nhân vật,cộng dồn,bổ trợ|Định nghĩa khóa trước SetBase.
- @StatService|điểm tấn công,điểm cộng,chỉ số,tăng máu,cộng điểm,phần trăm|Kiểm tra thứ tự modifier, gỡ đúng nguồn.

## Test nhắc tên kiểu
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs

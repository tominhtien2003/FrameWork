<!-- FrameWork Knowledge v1 b732691b2055298e31c81b630670c021336fd07e09d8af57fe0ba3a9b8a0f1ea -->
# Conditions

Gắn túi qua ConditionGate.BindInventory và cập nhật khóa qua SetValue. Kiểm tra nguồn trước khi Refresh.

- Conditions/ConditionGate.cs #5711543a012a ConditionGate SetValue BindInventory Refresh
- Conditions/ConditionSet.cs #93f68665d0af ConditionMode ConditionSource ConditionComparison ConditionRule ConditionContext Set Remove ConditionSet Evaluate
- Conditions/README.md

## API contracts
- @ConditionGate|~chỉ mở,đạt cấp,yêu cầu đạt,đủ điều kiện,điều kiện mở,mở khoá,yêu cầu cấp|Kiểm tra khi thiếu nguồn dữ liệu.

## Test nhắc tên kiểu
- Tests/Runtime/GameSystemsTests.cs
- Tests/Runtime/ReviewEconomyTests.cs
- Tests/Runtime/RoadmapPhase1Tests.cs
- Tests/Runtime/RoadmapPhase4Tests.cs

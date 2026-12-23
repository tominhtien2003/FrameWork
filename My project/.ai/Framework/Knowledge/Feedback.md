<!-- FrameWork Knowledge v1 bc45ea981b6b2df0b1a41d153aca462867af01f8de3fcdb69fe2a7cf31432a01 -->
# Feedback

Dùng Feedback.TryPlay và kiểm tra kết quả. Xác minh khóa FeedbackLibrary và prefab VFX trước khi phát.

- Feedback/Feedback.cs #3b53e877846c Feedback Play TryPlay Stop Begin IsComplete
- Feedback/FeedbackEntry.cs #3db680297110 FeedbackType FeedbackTrigger FeedbackReplay FeedbackVfxMode FeedbackVfxEnd FeedbackPlacedMode FeedbackHaptic FeedbackEntry
- Feedback/FeedbackLibrary.cs #f31d31859829 FeedbackLibrary Play
- Feedback/FeedbackPreset.cs #964330259f77 FeedbackPreset
- Feedback/FeedbackVfx.cs #e0ce9595b61f FeedbackVfx CanAutoReturn OnInit OnGet OnReturn Play Stop
- Feedback/FeedbackVfxPool.cs #daab48f7fc4e FeedbackVfxPool Initialize Rent OwnsActive Return

## API contracts
- @Feedback|tia sáng,pháo hoa,khói bụi,hạt sáng,tia lửa,~khói,bụi,hiệu ứng va chạm,~vụ nổ,~hiệu ứng,~va chạm,vfx,phản hồi cú đánh,lóe sáng,phát hiệu ứng,~tạo hiệu ứng,phát vụ nổ,hiệu ứng nổ|Kiểm tra replay và dọn hiệu ứng.

## Test nhắc tên kiểu
- Tests/Editor/FrameworkInspectorTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/RuntimeAllocationTests.cs

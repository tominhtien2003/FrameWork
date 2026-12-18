<!-- FrameWork Knowledge v1 6cd4369ed7b2237faf4058221261d99954d9a5769ce0d87155d7d8d4fa646709 -->
# Feedback

Dùng Feedback.TryPlay và kiểm tra kết quả. Xác minh khóa FeedbackLibrary và prefab VFX trước khi phát.

- Feedback/Feedback.cs #3b53e877846c Feedback Play TryPlay Stop Begin IsComplete
- Feedback/FeedbackEntry.cs #3db680297110 FeedbackType FeedbackTrigger FeedbackReplay FeedbackVfxMode FeedbackVfxEnd FeedbackPlacedMode FeedbackHaptic FeedbackEntry
- Feedback/FeedbackLibrary.cs #f31d31859829 FeedbackLibrary Play
- Feedback/FeedbackPreset.cs #964330259f77 FeedbackPreset
- Feedback/FeedbackVfx.cs #e0ce9595b61f FeedbackVfx CanAutoReturn OnInit OnGet OnReturn Play Stop
- Feedback/FeedbackVfxPool.cs #daab48f7fc4e FeedbackVfxPool Initialize Rent OwnsActive Return

## Test nhắc tên kiểu
- Tests/Editor/FrameworkInspectorTests.cs
- Tests/Runtime/FrameworkFeatureTests.cs
- Tests/Runtime/RuntimeAllocationTests.cs

<!-- FrameWork Knowledge v1 f25afdd8143783c8bdaba5526083e5fbb56a4b987f95188f030073393d7526b2 -->
# Localization

Đối chiếu khóa LocalizationTable trước khi gọi LocalizedText.SetKey. ClearNumber khi bỏ tham số số.

- Localization/Editor/FrameWork.Localization.Editor.asmdef #b1b73c564695
- Localization/Editor/LocalizationCsv.cs #f200979d2359 LocalizationCsv Import
- Localization/Editor/LocalizationTableEditor.cs #fcdd3b794571 OnInspectorGUI
- Localization/Editor/LocalizedTextEditor.cs #3f26018ed472 OnInspectorGUI
- Localization/LocalizationManager.cs #a2a9b15be609 LocalizationManager Warmup GetLanguage SetLanguage Get Format Plural TryGet
- Localization/LocalizationTable.cs #00b3e0410886 LocalizationTable
- Localization/LocalizedText.cs #5b543a36d503 LocalizedText SetKey SetNumber ClearNumber
- Localization/README.md

## API contracts
- @LocalizationManager|lời thoại,tiếng nhật,tiếng hàn,tiếng pháp,tiếng trung,chuyển ngữ,bản địa hóa,dịch thuật,ngôn ngữ,tiếng việt,tiếng anh,bản địa hóa,đa ngữ|Kiểm tra khóa thiếu và chuyển ngôn ngữ.

## Test nhắc tên kiểu
- Tests/Editor/LocalizationCsvTests.cs
- Tests/Runtime/ReviewGameplayTests.cs
- Tests/Runtime/RoadmapPhase3Tests.cs

<!-- FrameWork Knowledge v1 be42562ae1b7e8f229f998127e34885f9c2974e5b1e8234bd9edd2e733c7ef73 -->
# UI.FloatingText

FloatingTextManager.ShowWorld cần camera thế giới. Dùng ShowScreen cho tọa độ màn hình và xử lý false.

- UI/FloatingText/FloatingText.prefab
- UI/FloatingText/FloatingTextManager.cs #c7f99cb4bae9 FloatingTextManager Initialize ShowLocal ShowScreen ShowWorld Clear
- UI/FloatingText/FloatingTextView.cs #f3384944804b FloatingTextView OnInit OnReturn

## API contracts
- @FloatingTextManager|sát thương nổi,điểm nổi,hiện chữ,số điểm,chữ nổi,hiện điểm,điểm bay,số nổi,hiện số,số damage,sát thương bay,chữ bay,số máu,số sát thương|Dọn view khi kết thúc.

## Test nhắc tên kiểu
- Tests/Runtime/RoadmapPhase1Tests.cs

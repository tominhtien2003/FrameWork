# UI dùng chung của FrameWork

Đường dẫn tính từ Assets/FrameWork hoặc Packages/com.framework.game. Ưu tiên prefab của game.

- UI/Setup/MobileSafeArea.cs cần RectTransform. Kiểm tra vùng an toàn ở cấp cha trước khi gắn.
- UI/Setup/CanvasScalerFitter.cs cần Canvas và CanvasScaler. Khi kích thước đổi, component chọn match theo chiều cao nếu màn hình rộng bằng hoặc hơn tỷ lệ tham chiếu, còn lại theo chiều rộng.
- UI/ButtonPrefabCustom.prefab là ứng viên cho nút bấm. Kiểm tra binding và style trước khi dùng.
- ArrowIndicator/Prefabs/ArrowIndicatorHUD.prefab dùng độc lập ở gốc scene. ArrowMarker.prefab chứa Direction, Icon và Distance, không nhận raycast.

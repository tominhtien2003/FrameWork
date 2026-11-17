# Tiện ích Editor dùng chung

Assembly `FrameWork.Tools.Common.Editor` chỉ chạy trong Unity Editor. Reference Finder, Scene Diagnostics và UI Tools dùng chung các hàm chọn/frame object, tạo đường dẫn Hierarchy, liệt kê object trong scene và kiểm tra missing script/reference.

`ToolEditorUtility.MissingReferences` đọc cả field lồng nhau và phần tử mảng, bỏ qua field chưa gán, đồng thời giải phóng `SerializedObject` sau khi kiểm tra. Mỗi cửa sổ vẫn tự giữ tiến trình và trạng thái Cancel để không hủy nhầm tác vụ ở cửa sổ khác.

`ToolWindowSmokeTests` mở mười menu tool, gồm Quick Actions, và repaint cửa sổ để phát hiện lỗi khởi tạo hoặc IMGUI. Chạy test với thiết bị đồ họa, không dùng `-nographics`.

`FieldInspectorWindow.ShowFor` và `ToolEditorUtility.Inspect` mở đúng object/component cùng property path trong Inspector riêng, tô field đích và hỗ trợ Undo khi chỉnh field serialize. Không phụ thuộc Inspector thông thường có đang khóa hay không.

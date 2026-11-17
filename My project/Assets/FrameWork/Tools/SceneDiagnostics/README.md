# Missing Reference Scanner và Collider Viewer

Cả hai tool chỉ làm việc với scene đang active, không quét nhiều scene và không sửa dữ liệu game. Tên nút dùng tiếng Anh; giải thích và chú thích dùng tiếng Việt.

## Missing Reference Scanner

Mở `Tools > FrameWork > Missing Reference Scanner`, bấm **Scan**.

- **Missing Script**: component không tải được script gốc.
- **Missing Reference**: reference serialize có ID nhưng đối tượng đã mất, gồm phần tử mảng và field lồng nhau.
- Field chưa từng gán hoặc cố ý để trống không bị coi là lỗi. Tool không suy luận field nào là bắt buộc.
- **Include Inactive** tính cả object bị tắt. Không cần lưu scene trước khi quét.
- **Inspect** mở đúng component và field được tô vàng trong Field Inspector; **Frame** đưa Scene View tới object. Kết quả có component, property path và đường dẫn Hierarchy. Component mất script chỉ có thể chọn GameObject và vị trí component, không tự tạo lại script.
- **Root (optional)** giới hạn quét trong một object và các object con. Quick Actions điền sẵn Root theo selection; bỏ trống để quét toàn scene đang active.
- **Filter Results**, bộ lọc loại lỗi và **Copy Results** giúp tập trung vào lỗi cần sửa.
- **Cancel** dừng quét và giữ kết quả chưa đầy đủ. **Clear** xóa kết quả.

Tool không tự xóa script mất hoặc sửa reference. Không tìm được biến không serialize hay dữ liệu chỉ tồn tại trong code. Sau khi sửa trong Inspector, hãy quét lại.

## Collider Viewer

Mở `Tools > FrameWork > Collider Viewer`, bật **Enable Viewer** và nhìn trong Scene View.

### Gán màu riêng cho collider

- **Theo object**: chọn một hoặc nhiều object trong Scene/Hierarchy, chọn **Paint Color**, bấm **Apply to Selection**. Bật **Include Children** để tính cả object con. Số trên nút là số collider sẽ được đổi màu.
- **Theo layer**: chọn một hoặc nhiều **Paint Layers**, chọn **Paint Color**, bấm **Apply to Layer**. Chỉ áp dụng cho collider thuộc đúng layer đó trong scene đang active; object con thuộc layer khác không bị đổi màu.
- Màu được gán riêng cho từng collider, nên các nhóm/layer có thể giữ nhiều màu khác nhau. Lần gán sau ghi đè màu cũ trên collider đích.
- Mỗi phần **Selection** và **Layer** có checkbox **See Through** riêng. Bật để nhìn xuyên, tắt để collider bị mesh phía trước che khuất, rồi bấm nút **Apply** của phần đó. Có thể cho nhóm A nhìn xuyên và nhóm B không nhìn xuyên đồng thời; chế độ được lưu cùng màu trên từng collider.
- **Default See Through** chỉ áp dụng cho collider chưa được gán chế độ riêng, bao gồm màu đã lưu từ phiên bản cũ. **Reset Selection/Layer** xóa cả màu và chế độ riêng để dùng mặc định.
- **Reset Selection** và **Reset Layer** xóa màu riêng trong phạm vi tương ứng để trở về màu Solid/Trigger/Disabled mặc định. Hỗ trợ **Ctrl+Z/Ctrl+Y**.
- Phạm vi gán dựa trên các tùy chọn **3D/2D**, gồm cả object/component bị tắt, không phụ thuộc bộ lọc hiển thị. Sau khi áp dụng, Viewer tự bật và mở bộ lọc để thấy kết quả.
- Đây là màu wireframe trong Scene View, không phải màu material hay màu trong Game View. Chỉ gán màu trong Edit Mode.
- Màu lưu riêng trong `UserSettings/FrameWorkColliderColors.asset`; không thêm script vào scene hay build. Với scene đã lưu, màu được giữ qua các lần mở Unity. Object thuộc scene chưa lưu chỉ giữ màu trong phiên Editor hiện tại; hãy lưu scene để giữ lâu dài.

- Xanh cho collider thường, cam cho trigger, xám cho collider bị tắt hoặc object không hoạt động. Có thể đổi màu.
- Lọc **3D/2D**, **Layers**, **Solid Only/Trigger Only**, **Selected Only**. Chọn parent sẽ tính cả collider ở object con.
- Bật **Include Inactive** hoặc **Include Disabled** để xem collider không hoạt động; mặc định không hiển thị.
- **See Through** cho phép thấy khung xuyên qua mesh.
- Các bộ lọc phụ và màu mặc định nằm trong **Advanced**. Phần Selection/Layer vẫn ở trên cùng.
- **Select**, **Frame**, **Select All**, **Refresh** và **Reset Filters** hỗ trợ kiểm tra nhanh.
- Đóng cửa sổ hoặc tắt **Enable Viewer** sẽ ngừng vẽ. Không thay đổi collider, trạng thái component hay dữ liệu scene.

Hỗ trợ wireframe Box/Sphere/Capsule Collider 3D, MeshCollider thường có mesh đọc được và đủ nhỏ; Box/Circle/Capsule/Polygon/Edge Collider 2D. Convex MeshCollider chỉ vẽ bounds vì convex hull của PhysX có thể khác mesh nguồn. Terrain, Wheel, CompositeCollider2D và loại chưa hỗ trợ dùng bounds. Bounds có thể trống khi loại collider thay thế đang bị tắt.

Box/Edge Collider2D có edge radius và CapsuleCollider2D có scale không đều chỉ được đơn giản hóa. Hình hiển thị không thay thế trình mô phỏng physics; skin width, contact offset, shear và cách engine xử lý scale có thể tạo khác biệt.

Giới hạn 2.048 cạnh mỗi mesh/polygon và 30.000 đoạn mỗi lượt vẽ để tránh làm chậm Editor. Nếu vượt giới hạn, hãy lọc layer hoặc bật **Selected Only**. Trong Edit Mode, danh sách cập nhật khi hierarchy/component thay đổi. Trong Play Mode, chỉ quét dự phòng mỗi 0,5 giây khi Viewer đang bật. Tắt **Enable Viewer** sẽ dừng quét tự động. **Refresh** xóa cache mesh để nhận dữ liệu mới ngay; thay đổi asset và Undo cũng làm cache mất hiệu lực.

Màu và See Through của collider trong scene đã lưu được tìm theo Global ID khi Play Mode tải lại scene. Có test cho cả bật và tắt Domain Reload. Không ghi đè ID scene đã lưu bằng ID runtime.

## Kiểm thử

Trong Unity Test Runner, chạy `SceneDiagnosticsTests` ở EditMode. Các test kiểm tra missing script/reference thật trên prefab, field trống, phạm vi scene, bộ lọc collider và hình học wireframe.

Test khởi tạo và mở/repaint Collider Viewer cần thiết bị đồ họa. Khi chạy toàn bộ nhóm bằng CLI, không dùng `-nographics`.

# Quick Actions và Field Inspector

Cả hai cửa sổ chỉ chạy trong Editor; không thêm component hoặc mã runtime vào bản build. Button dùng tiếng Anh; giải thích và chú thích dùng tiếng Việt.

## Mở Quick Actions

- `Tools > FrameWork > Quick Actions` hoặc **Ctrl+Shift+Q**.
- Chuột phải object trong Hierarchy > **FrameWork > Quick Actions**.
- Chuột phải asset/thư mục trong Project > **FrameWork > Quick Actions**.

Cửa sổ cập nhật theo selection. Đổi selection không làm thay đổi dữ liệu.

## Khi chọn object trong scene

- **Find References** mở Reference Finder, điền đúng target và bắt đầu tìm trong scene đang active.
- **Scan Missing References** mở Scanner với root là object chính đang chọn, gồm cả object con; không quét các root khác. Bỏ trống Root trong Scanner nếu muốn quét toàn scene.
- Có collider: **Collider Colors / See Through** mở Viewer cho selection; **Collider Colors by Layer** điền sẵn layer của object chính. Bạn vẫn chọn màu và bấm Apply trong Viewer.
- Có renderer/model: **Preview Pivot / Create Wrapper** mở Pivot Wrapper với selection hiện tại. Không tự tạo wrapper.
- **Frame Selection** đưa Scene View tới selection.

Find References và Scanner dùng object chính. Collider và Pivot giữ nhóm selection, gồm lựa chọn từ component được quy về GameObject tương ứng. Scanner/Collider chỉ thao tác scene đang active. Prefab con hoặc RectTransform vẫn tuân theo giới hạn an toàn của Pivot Wrapper.

## Khi chọn asset/thư mục

- **Find References in Current Scene** hoặc **Find References in Project** điền asset và bắt đầu tìm.
- **View Asset Size** quét thư mục chứa asset và lọc sẵn đường dẫn asset đó.
- **Scan Folder Sizes** thống kê thư mục đang chọn.
- Asset Size Viewer chỉ quét Assets, không quét package. Reference Finder vẫn nhận asset package làm target.

## Mở đúng component/field từ kết quả

Trong kết quả Reference Finder của scene hoặc Missing Reference Scanner, bấm **Inspect**:

1. Tool chọn đúng instance component và mở **Field Inspector** riêng, kể cả khi Inspector thông thường đang khóa hoặc object có nhiều component cùng loại.
2. Field tương ứng được tô nền vàng ở đầu cửa sổ, gồm cả đường dẫn mảng như `m_Materials.Array.data[1]`.
3. Có thể chỉnh field serialize trực tiếp; hỗ trợ Undo như Inspector. **Full Component** mở giao diện toàn bộ component.
4. **Select Component**, **Frame**, **Copy Field Path** hỗ trợ quay về object và sao chép đường dẫn.

Component mất script không còn instance để mở. Trong trường hợp này, tool chọn đúng GameObject và thông báo vị trí component mất; không tự đoán hoặc gán script khác. Object/field bị xóa sau lần quét sẽ báo cần quét lại. Tham chiếu prefab nguồn là metadata chỉ đọc. Kết quả ở chế độ tìm Project vẫn chọn/mở file, không giả định có component tương ứng trong scene.

## Kiểm thử

`QuickActionsTests` kiểm tra phân loại context, component trùng loại, field trong mảng, target truyền sang tool và object bị hủy. `ToolWindowSmokeTests` kiểm tra menu mở/repaint. Test giao diện cần đồ họa, không dùng `-nographics`.

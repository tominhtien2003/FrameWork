# Asset Size Viewer và Pivot Preview & Wrapper

Cả hai chỉ nằm trong assembly Editor, không đưa mã tool vào bản build. Button dùng tiếng Anh; hướng dẫn và chú thích dùng tiếng Việt.

## Asset Size Viewer

Mở `Tools > FrameWork > Asset Size Viewer`.

1. Bỏ trống **Folder** để quét `Assets`, hoặc chọn một thư mục con và bấm **Scan**.
2. Lọc bằng tên/đường dẫn hoặc loại Texture, Audio, Model/Mesh, Other. Chọn cách sắp xếp theo kích thước hoặc tên.
3. **Source Size** là dung lượng file gốc trên ổ đĩa, không tính `.meta`, package hoặc thư mục Library. Quét mặc định không tải toàn bộ asset vào RAM.
4. **Measure Filtered Memory** tải các asset đang phù hợp bộ lọc để đo bằng Unity Profiler. **Editor Memory** là tổng bộ nhớ Unity báo cáo cho texture, mesh và audio bên trong mỗi file tại thời điểm đo. Dấu **—** nghĩa là chưa đo hoặc không hỗ trợ.
5. **Select** chọn asset để chỉnh import settings; **Open** mở asset; **Copy CSV** sao chép bảng đang lọc với đơn vị byte. **Cancel** dừng quét/đo và giữ phần kết quả đã đọc.

File nguồn, bộ nhớ Editor và dung lượng trong build là ba đại lượng khác nhau. Model có thể chứa nhiều sub-asset. Audio streaming và trạng thái tải ảnh hưởng bộ nhớ đo được. Texture format, mipmap, platform override, build stripping và compression ảnh hưởng số thực tế trên thiết bị. Tool không gọi số đo này là dung lượng build.

Đo bộ nhớ có thể tải nhiều asset vào Editor và tăng RAM. Thu hẹp thư mục/bộ lọc trước khi đo; tool không tự unload asset để tránh ảnh hưởng asset đang mở ở cửa sổ khác. Sau khi asset import thay đổi, hãy Scan/Measure lại.

## Pivot Preview & Wrapper

Mở `Tools > FrameWork > Pivot Preview & Wrapper`, chọn một hoặc nhiều model trong Scene/Hierarchy.

1. Chọn **Pivot Position**: Center, Bottom, Top, Left, Right, Front, Back hoặc CustomOffset.
2. Preset dựa trên bounds theo trục World của renderer ở model và các object con. Nếu không có renderer, thử collider 3D đang hoạt động; nếu vẫn không có thì dùng vị trí hiện tại.
3. **CustomOffset** là offset trong hệ Local của model. Khi chọn đúng một model, có thể kéo handle xem trước trong Scene View.
4. **Enable Preview**, **Show Bounds**, **Preview Color** chỉ điều khiển phần xem trước. **Include Inactive** tính cả renderer trong object bị tắt.
5. Bấm **Create Wrappers** để thêm object cha tên `TênModel_Pivot`. Có thể đổi **Name Suffix**. Dùng **Ctrl+Z/Ctrl+Y** để hoàn tác/làm lại cả lượt.

Model giữ nguyên vị trí, góc xoay, scale và ma trận World ngay sau khi tạo wrapper. Wrapper có local rotation bằng identity và local scale bằng 1 theo parent cũ, nên không làm méo model khi parent có scale không đều. Sau đó xoay wrapper để sử dụng điểm xoay mới. Mesh và asset gốc không đổi; hierarchy trong scene có thay đổi, vì vậy cần kiểm tra animation/code có tìm object theo đường dẫn cũ.

Nếu chọn cả parent lẫn con, chỉ bọc parent để tránh thao tác hai lần. Không bọc RectTransform, object không cho sửa, object con bên trong prefab instance hoặc root của Prefab Mode. Có thể bọc root prefab instance trong scene; không unpack prefab. Parent có scale bằng hoặc quá gần 0 bị từ chối. Tool chỉ tạo wrapper trong Edit Mode và không tự lưu scene.

## Kiểm thử

Chạy nhóm `AssetAndPivotTests` ở EditMode. Test mở/repaint cửa sổ cần thiết bị đồ họa; khi chạy CLI không dùng `-nographics`.

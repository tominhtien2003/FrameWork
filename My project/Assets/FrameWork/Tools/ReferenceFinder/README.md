# Reference Finder

Mở `Tools > FrameWork > Reference Finder`, hoặc chọn asset trong Project rồi bấm chuột phải > `Find References`.

## Tìm trong scene đang mở

Mặc định chọn **Current Scene**, chỉ quét scene đang active. Không quét các scene khác đang tải cùng lúc.

1. Chọn object trong Scene hoặc Hierarchy rồi bấm **Use Selection**, hoặc kéo object/asset vào **Target**.
2. Có thể mở nhanh bằng chuột phải object trong Hierarchy > **FrameWork > Find References**.
3. Bấm **Find References**. Không cần lưu scene; object bị tắt vẫn được quét.
4. Kết quả hiển thị đường dẫn Hierarchy, component và thuộc tính giữ reference, kể cả phần tử trong mảng.
5. Bấm **Inspect** để mở đúng component và field trong Field Inspector, field đích được tô nền vàng. **Frame** đưa Scene View tới object.

Khi tìm một GameObject, reference tới chính GameObject hoặc component thuộc GameObject đó đều được tính. Liên kết cha/con tự động của Transform không được tính. Khi chọn prefab asset, tool tìm cả prefab instance trong scene. Bật **Include Indirect** để tìm qua material, prefab nguồn và dependency của asset trung gian.

Chế độ này tìm đúng sub-asset được tham chiếu trực tiếp. Không phát hiện biến không serialize hoặc tham chiếu chỉ tạo bằng code. Kết quả là ảnh chụp tại thời điểm quét; sau khi sửa field trong Inspector, hãy quét lại.

## Tìm trong project

Chuyển sang **Project Assets** để dùng chế độ tìm giữa các file như trước.

1. Kéo file cần tìm vào **Target**, hoặc bấm **Use Selection**.
2. Bật **Include Indirect** để tìm cả tham chiếu qua asset trung gian.
3. Mặc định tìm trong scene và prefab. Bật **Include Other Assets** để thêm material, ScriptableObject và các loại asset khác.
4. Bấm **Find References**. Có thể bấm **Cancel**; kết quả khi hủy chỉ là một phần.
5. Dùng **Filter Results** để lọc theo đường dẫn. **Select** chọn và đánh dấu asset; **Open** mở bằng trình chỉnh sửa tương ứng.
6. **Copy Paths** sao chép những kết quả đang hiển thị sau khi lọc.

Ví dụ: material dùng texture là tham chiếu trực tiếp. Prefab dùng material đó là tham chiếu gián tiếp tới texture.

Tool chỉ đọc dependency đã lưu/import trong thư mục `Assets`; không mở scene trong lúc quét. Project thay đổi sẽ hủy quét và xóa kết quả cũ để tránh dùng dữ liệu lỗi thời. Không tính chính asset đích là nơi tham chiếu tới nó.

Riêng chế độ Project Assets tìm theo file, không chỉ ra chính xác GameObject hay component đang giữ reference. Chọn sub-asset như mesh trong FBX sẽ tìm theo cả file FBX. Tham chiếu qua chuỗi đường dẫn, `Resources.Load`, Addressables hoặc code runtime có thể không xuất hiện. Không dùng kết quả trống làm bằng chứng duy nhất để xóa asset.

Chạy nhóm `ReferenceFinderTests` trong Unity Test Runner ở EditMode để kiểm tra tham chiếu trực tiếp, gián tiếp, scene đã lưu, tham chiếu object/component/mảng, prefab instance và phạm vi một scene gồm object bị tắt.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static Dictionary<string,string> Standards() => new Dictionary<string,string>
        {
            ["CODING_STANDARDS.md"] = "Mỗi lớp có một trách nhiệm. Sắp xếp hằng số, cấu hình Inspector, field, property, callback Unity, API public rồi helper private. Ghi chú lý do khi có ràng buộc khó thấy.",
            ["NAMING_CONVENTIONS.md"] = "PascalCase cho kiểu, enum, hằng, property và method. Interface bắt đầu bằng I. camelCase cho biến cục bộ và tham số. Boolean thể hiện điều kiện is/has/can/should. Dùng hậu tố Config, Editor, Tests theo vai trò.",
            ["ARCHITECTURE.md"] = "Tách gameplay, dữ liệu và hiển thị. Ưu tiên composition. Giữ dependency từ game tới framework. Đăng ký service theo vòng đời, tránh singleton mới. Tách dữ liệu cân bằng khỏi code.",
            ["PERFORMANCE.md"] = "Cache reference dùng lặp lại. Tránh quét scene, LINQ, closure, collection mới và nối chuỗi trong Update. Đo CPU và GC sau warm-up trên thiết bị đích với mẫu đối chứng.",
            ["MEMORY_MANAGEMENT.md"] = "Dọn listener, timer, tween, lease và tác vụ khi kết thúc vòng đời. Khi thuê lại object, reset state, target, physics, buff và animation. Kiểm tra ID lượt thuê trước callback muộn.",
            ["UNITY_RULES.md"] = "Dùng SerializeField private, Header, Tooltip và giới hạn hợp lệ. Giữ GUID, meta, namespace và assembly đã serialize. Dùng FormerlySerializedAs khi đổi tên. Tránh phụ thuộc thứ tự Awake. Kiểm tra Unity fake-null.",
            ["ASYNC_RULES.md"] = "Truyền cancellation theo vòng đời, kiểm tra owner sau await. Chỉ dùng async void cho callback bắt buộc. Tránh Wait và Result trên main thread. Phân biệt scaled time, unscaled time. Xử lý exception và callback trùng.",
            ["UI_RULES.md"] = "Tách view khỏi logic, dùng lại prefab và localization phù hợp. Chỉ cập nhật khi dữ liệu thay đổi. Gỡ listener theo vòng đời. Kiểm tra safe area, tỷ lệ màn hình và trạng thái mở lại.",
            ["DATA_RULES.md"] = "Không tự reset save lỗi hoặc đổi khóa. Version schema, migration có backup. Một nguồn số dư. Kiểm tra overflow, chi phí và sức chứa trước giao dịch. Chống cấp trùng, chỉ confirm IAP sau khi ghi và xác minh. Test khôi phục.",
            ["EDITOR_RULES.md"] = "Tách Editor khỏi runtime. Preview thay đổi, dùng Undo cho scene và backup cho file. Không ghi đè tài sản game hoặc tự sửa setting ngoài phạm vi.",
            ["TESTING_RULES.md"] = "Thêm hồi quy cho lỗi và hành vi mới. Chạy test liên quan, chạy đủ Edit Mode và Play Mode khi đổi hệ thống dùng chung. Kiểm tra prefab, scene và save cũ. Ghi giới hạn xác minh và dọn output tạm.",
            ["AI_WORKFLOW.md"] = "Đọc AGENTS.md, INDEX.md và quy tắc liên quan. Kiểm tra catalog, source, API và implementation trong game. Ưu tiên tái sử dụng, chỉ thêm phần thiếu. Giữ thay đổi đúng phạm vi, kiểm tra compile, diff, test và cập nhật tài liệu."
        };
    }
}

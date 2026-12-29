# Model 3D theo nhu cầu tính năng – FrameWork

## Khi nào định tuyến
Lead đọc yêu cầu theo hành vi. Nếu feature phụ thuộc một model, mesh, rig, UV/material hoặc geometry LOD/collider, thực hiện nhánh này bất kể user có nói “3D” hay không. Không định tuyến sang 3D desk nếu chỉnh shader, UI, logic hoặc VFX thuần không cần mesh mới. Skill `lam-viec-3d-framework` cũng dùng độc lập khi người dùng gọi trực tiếp.

## Gate 1 – Reuse (read-only, bắt buộc trước tạo mới)
Giao `framework_reuse_agent` mục tiêu kiểm tra asset **được phép dùng trong project hiện tại**. Tra bản đồ `.ai/REUSE_MAP.md` nếu tồn tại, sau đó tên vật thể và từ đồng nghĩa, folder Models, geometry/FBX/GLB/Blend, prefab, texture/material, rig/clip, license rõ ràng và các package phù hợp. Không suy có model vì thấy file C# hoặc tên prefab; đọc path và tham chiếu file thật, biết nguồn và quyền sử dụng. Không mở project cho Unity import chỉ để tra cứu. Trả bảng path thật + loại/kích thước/rig/look/giới hạn đã biết + nơi đã tìm + trạng thái:
- REUSE: tương thích brief, chọn đúng asset/path; **không** tạo bản trùng.
- ADAPT: asset có thật nhưng cần đổi geometry/rig/UV/material theo tiêu chí; chỉ giao đúng phần thiếu, giữ nguyên gốc.
- MISSING: đã kiểm tra có căn cứ, không có asset đạt tiêu chí; chuyển Gate 2.
- WAIT: không đủ quyền, nguồn/style/rig/budget quan trọng hoặc chưa thể xem nội dung; ghi rõ thiếu gì, không kết luận không có.

## Gate 2 – 3D Lead
Lead chính giữ yêu cầu game (subject, hành vi, pose/loop animation cần có, style/palette theo asset thật, kích thước/trục/pivot, camera/platform và target performance nếu có, mức prototype hay production, file/path đầu vào được phép, tiêu chí hình/QA, định dạng giao). Chỉ phát sinh model cho phần ADAPT/MISSING. Giao **một** `model3d_lead` lập brief, sở hữu lựa chọn route và chất lượng art, điều phối nội bộ:
1. `model3d_modeler`: tạo bản geometry chỉnh sửa được, hoặc cải biên bản copy; rig chỉ khi được yêu cầu.
2. `model3d_surface`: UV, material, texture/bake nếu cần, phiên bản mới, không ghi chồng .blend.
3. `model3d_delivery`: QA độc lập, ảnh multi-angle/clay/gameplay scale, .blend nguồn + FBX/GLB theo brief, textures, metrics, kiểm lại chính file xuất.
Nếu host cho phép nesting **và** quy tắc điều phối hiện hành cho phép, 3D Lead quản 3 role; mặc định FrameWork agent con không giao việc tiếp, nên 3D Lead trả ordered handoff để Lead chính dispatch từng role, thu kết quả rồi giao 3D Lead chốt. Nếu host không có role, nêu fallback rõ. Không giả lập 4 reviewer độc lập nếu chỉ có một vai trò.

Mỗi handoff ghi path input/output, writer, revision, tiêu chí, blocker/evidence. Staging tại `3D_Work/<asset>/<revision>/` ngoài Unity Assets; khóa một writer trên mỗi bản .blend/FBX, không xử lý scene/prefab/meta đồng thời. CLI Blender local factory startup/disable-autoexec. Không chạy script vendor, cài plugin, truy cập dịch vụ ngoài hoặc mua asset nếu chưa được phép. Không mặc định mọi model cần animation, rig, LOD hoặc collider; chốt theo feature và platform.

## Gate 3 – bàn giao về Lead
3D Lead trả asset path + bản nguồn + export + preview + mesh stats (triangles, kích thước, UV/material, rig/LOD khi cần) + QA và các hạn chế. FAIL/HOLD/WAIT không đưa asset vào scene chính. Review chất lượng hình và asset với user nếu hướng art cần duyệt; tuân thủ quy tắc preview/approval hiện hành. Chỉ sau khi được duyệt phù hợp với yêu cầu triển khai, Lead giao kỹ thuật game/technical artist nhận asset vào đường dẫn project hợp lệ và QA gameplay. Không tự nạp vào Unity, sinh .meta, ghi đè prefab hoặc thay scene đang làm. Kiểm tra Blender độc lập không chứng minh Unity import, gameplay hoặc Android.

## Ví dụ minh họa: thiên tai Shark / cá mập
Yêu cầu “Làm thiên tai Shark” không nhất thiết phải gọi model. Lead phân tích logic hazard và model cần có, giao Reuse kiểm tra shark/cá mập, cá/quái biển, prefab/model/rig/clip tương thích trong project + các package có quyền dùng. REUSE → lấy model phù hợp và Lead tiếp tục logic. ADAPT/MISSING → 3D Lead brief silhouette cá mập nhận biết rõ khi ở dưới nước, look theo game, kích thước so với đảo/người chơi, hướng tiến/pivot, rig/loop bơi nếu cơ chế cần, mục tiêu Unity mobile, ngân sách theo cảnh thật. Sau preview, QA export và quyết định nhận asset, Lead nối hazard. WAIT → ghi thiếu asset/tiêu chí, không hứa gameplay hoàn chỉnh. Đây là ví dụ định tuyến, **không** xác nhận có hay chưa có shark trong project, không tự tạo shark khi cài bộ agent.

## Ghi nhớ và nâng cấp
Lead lưu asset được chọn, path nguồn, revision, quyết định/QA vào bộ nhớ project sau công việc thật để Reuse thấy lần sau. Không coi đây là một feature hiện có. Framework CLI Setup phân phối bản project-local của skill và 4 role riêng, giữ nguyên 15 role cơ sở. Nếu dùng một máy đã có role/skill global trùng tên, ưu tiên đường dẫn trong project, không bổ sung một bộ role tên khác. Bản global vẫn dùng được ngoài project.

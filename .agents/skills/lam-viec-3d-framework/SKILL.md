---
name: lam-viec-3d-framework
description: "Bộ agent model 3D portable cho FrameWork, tự kích hoạt khi tính năng cần model chưa có. Dùng cho câu “làm việc 3d”, “lam viec 3d”, “làm model 3D”, “tạo model Blender”, hoặc yêu cầu dựng/chỉnh prop, nhân vật, hard-surface, UV, material, chuẩn hóa hay xuất model game cho Unity. Model assets only; not Unity gameplay, general VFX, video, or AI service setup."
---

# Làm việc 3D / model desk

**Định tuyến trong FrameWork:** Đọc [project-routing.md](references/project-routing.md) khi yêu cầu gameplay cần model còn thiếu, không cần user gọi skill. Lead chính giao Reuse trước rồi giao 3D Lead nếu thiếu/không đạt.

**Một cửa:** Khi người dùng gọi “làm việc 3d”, chọn `model3d_lead`. Nếu chỉ có câu gọi, hỏi ngắn **“Mày muốn làm model gì?”**, không tự dựng vật thể bất kỳ. Ví dụ: “Làm việc 3D: dựng một rương gỗ low-poly cho Unity Android, pivot ở đáy, xuất FBX.” Gọi rõ skill với `$lam-viec-3d-framework` nếu client không tự chọn. Bản project-local; các checklist dưới đây dùng được cả khi máy chưa có 21 specialist skill global. Tuân thủ chỉ dẫn của project hiện tại.

1. **Lead** kiểm tra asset/README sẵn có mà người dùng cho phép, chốt brief (đối tượng, scale/pivot, camera mục tiêu, style, mức chi tiết, định dạng). Không mặc định một ngân sách poly cho mọi model. Nếu đã rõ, làm thẳng; nếu có lựa chọn đánh đổi đáng kể, nêu phương án đề xuất trước.
2. **model3d_modeler**: blockout → silhouette → mesh/topology → bản .blend có thể sửa. **model3d_surface**: UV/material/bake → bản kế tiếp, chỉ khi cần. **model3d_delivery**: QA kích thước, trục, bề mặt, export → đọc lại file đã xuất. Vai trò kỹ thuật độc lập không tự coi ảnh đẹp là pass.
3. Host có thể gọi lần lượt 4 agent nếu mặc định giới hạn độ sâu không cho Lead gọi agent con. Khi client không hỗ trợ subagent, sử dụng các bước trên tuần tự và nói rõ không có reviewer độc lập. Không chạy nhiều writer trên một file.
4. Mỗi handoff ghi input, output, chủ sở hữu .blend, constraints, mục chưa xác minh. Đặt riêng `<workspace>/3D_Work/<asset>/<revision>/` **ngoài Unity Assets**, ví dụ source/, textures/, review/, export/. Không thay file gốc, scene đang mở, prefab, .meta hay push Git. Không chạm Unity nếu chưa được yêu cầu.
5. Chỉ mở bảng phù hợp ở [references/routes.md](references/routes.md). Dùng Blender CLI local, không yêu cầu MCP/credential/generator thứ ba. Chạy script của chính workflow hoặc mã tự viết đã kiểm, không chạy code của file .blend tải về. So sánh preview trước/sau chỉnh sửa cùng góc máy/ánh sáng, thêm một ảnh ở kích thước gameplay. Yêu cầu phê duyệt khi chuyển từ preview sang project chính.
6. Bàn giao .blend editable + file FBX/GLB theo brief, texture cần thiết, ảnh preview và kết quả QA. Nói rõ “đã mở lại FBX/GLB trong Blender” khác “đã import Unity/đo Android”. Câu lệnh QA và giới hạn: [references/delivery.md](references/delivery.md). Nguồn, pin, lựa chọn và nguyên tắc update: [references/sources.md](references/sources.md).

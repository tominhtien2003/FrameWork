# LESSONS

BadgeService sao chép listeners để callback có thể hủy đăng ký. Nếu tái dùng bộ đệm, kiểm thử hủy đăng ký và cập nhật cây trong callback.
13/12/2026 — Bản Git ZString không chứa Unsafe.dll. Bổ sung lib/netstandard2.0 từ NuGet 6.0.0 khắc phục CS0103 và CS8353 trên Unity 6000.3.29f1.

13/12/2026 — Project test UI cần TMP Essential Resources. Thiếu TMP Settings gây ngoại lệ defaultStyleSheet. Có thể khóa manifest để kiểm tra rollback import và thử lại.

13/12/2026 — Kiểm tra NavMesh thực bằng NavMeshBuilder.BuildNavMeshData với sàn Box. Với JSON cần phát hiện trường thiếu, dùng FromJsonOverwrite trên object có trường mặc định null và kiểm tra trước khi thay state.

13/12/2026 — Khi tạo MaskableGraphic tùy chỉnh, gắn CanvasRenderer và kiểm tra mesh sau Canvas.ForceUpdateCanvases. Dọn manager qua OnDestroy trước khi reset khóa demo để tránh ghi ngược.

# Curated route table

Use the portable cards below. The 21 named arjun specialist folders are optional extra reference material **if** already installed in the user skill directory. Do not require or auto-install them on another machine. In Blender 5.2 LTS use installed operators and inspect RNA when unsure.

| Request | Local arjun specialist folders | Second-source addition (EL4CTEO, synthesized) |
|---|---|---|
| Game prop, vehicle, building part | prop-artist, hard-surface, vehicle-artist | Block silhouette at final camera distance before bevels. Inspect gaps/physical attachments from opposing directions. |
| Character/organic | character-artist, creature-artist, sculpting, retopology | Separate high/low; check deformations at joints; preserve shape-key vertex order. Hair or rigging is opt-in. |
| Stylized mobile | lowpoly-style, stylized-style, asset-optimization | Evaluate silhouette before reducing mesh cost, then review triangle/material/texture counts together. |
| UV/material | uv-workflow, texture-workflow, materials, lookdev | Distinguish unique bake UVs from mirrored/repeated trims, keep a consistent tangent basis; evaluate individual channels in neutral lighting. |
| Bake | retopology, texture-workflow | Bake per matching group; inspect projections and cage clearance. Normal/AO/roughness are data textures; verify actual channel packing on delivery. |
| Unity FBX | unity-export, export-pipeline, lod-pipeline, collision-proxy | Differentiate static vs skeletal transforms. Do not bake a rig blindly. Reimport *the actual export* with separate checks for mesh, skin, morphs and animation. |
| Visual QA | qa-review, rendering, lighting | Matched front/side/3/4, small gameplay crop; report geometry/material QA separately from engine-side and real-device results. |

Additional style, world and genre cards remain installed but are not loaded by default. No environment/world-building job unless it is a model or modular model kit. No standalone VFX, video, generator service or unrelated game system.

## Portable working cards (không phụ thuộc skill global)
- Props/vehicle/hard-surface: khóa kích thước và pivot trước, ưu tiên silhouette và chỗ tiếp giáp, kiểm mesh shading/normal sau bevel/boolean. Tách phần động theo chủ đích; tránh chi tiết không nhìn thấy ở camera game.
- Organic/creature/character: blockout nhóm khối lớn và tỷ lệ, topology phù hợp deformation (edge loops ở vây/miệng/khớp cần biến dạng); giữ nguồn high/low riêng; không làm mất shape keys bằng cách đổi thứ tự vertex. Khi có yêu cầu rig, kiểm bind pose và clip thật.
- Low-poly/stylized: đối chiếu palette và shape ngôn ngữ với game, đo mesh và material slot cùng nhau. Không dùng một số triangle tùy tiện làm chuẩn mọi asset. So sánh ảnh ở kích thước màn hình đích.
- UV/material/bake: kiểm stretch, mật độ texel, padding theo texture đích; chỉ UV overlap có chủ ý. Bake từng nhóm matching và kiểm cage clearance/normal. Color sRGB, normal/roughness/AO dữ liệu tuyến tính; ghi cách đóng channel URP, không giả định trùng glTF.
- Engine: mesh game/export collection tách helper/high-poly, đơn vị mét, origin/pivot/trục nhất quán; kiểm transform riêng cho skinned mesh, không apply mù quáng. LOD/collision theo brief, tránh collider mesh tốn kém ngoài nhu cầu. Export và mở lại đúng file trong phiên sạch để so kích thước, topology, slots/UV; animation/morph riêng.
- Review: front/side/3-4, clay/wire, material và crop ở khoảng cách gameplay, trước/sau cùng camera/light. Thống kê tri/kích thước, UV/material và texture path, đối chiếu tiêu chí thực tế. Blender read-back không phải Unity runtime PASS.

## Blender 5.2 LTS compatibility (local only)
Installed 5.2.6 LTS was verified on the setup machine; every other computer must probe its executable before use. Prefer native 5.2 operators and inspect RNA to confirm parameters. Do not assume 5.3 APIs, including mesh.relax_edge_loops, mesh.space_edge_loops_evenly, KTX2 export controls or pose-bone convert_rotation_mode.

Eligible 5.2 workflow additions from EL4CTEO, adapted as checklists rather than executing its vendor runners:
- Asset QA (qa_check): audit degenerate/inverted faces, material slot use, missing maps, color-vs-data colorspace, UV bounds/overlap and intentional separate islands; treat authored open surfaces, deliberate floating pieces and mirrored/trim UVs according to the brief.
- Optimization (mesh_stats): measure the evaluated render meshes separately from intended LOD1+/collision/helper groups; count texture resolutions and bone/material slots, report estimated texture memory separately from real engine measurements.
- Retopology/UV (texel_density): report pixels/metre, UV island consistency and pack margin from world-space surface area and UV area. Measure before resizing; only repack a new revision if brief needs it.
- Delivery (check_export) and optional animation: clean-process read-back of the actual exchange file, compare dimensions and intended mesh groups; test real skin/morph/animation only when required. For current Action Slots/channelbags use installed Blender RNA and actual clip bindings (don't rely on legacy action.fcurves). Sample bind pose and clip frames when rigged; distinguish visual preview from correctness.

Upstream local helpers are candidates for later explicit reviewed selection; they are not installed or executed by this update. The bundled original measure_model.py remains the default read-only mesh measurement, and checks above extend its use manually.

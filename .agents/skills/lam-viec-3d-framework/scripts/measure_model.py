"""Read-only geometry measurement; run inside a clean Blender 5.1+ background process."""
import argparse
import json
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
p = argparse.ArgumentParser()
p.add_argument("--objects", nargs="+")
p.add_argument("--import-file")
args = p.parse_args(argv)
if args.import_file:
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError("Use a fresh factory background process without an open .blend")
    path = os.path.abspath(args.import_file)
    if not os.path.isfile(path) or os.path.splitext(path)[1].lower() not in (".fbx", ".glb", ".gltf"):
        raise ValueError("Supply an existing FBX/GLB/glTF")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.lower().endswith(".fbx"):
        result = bpy.ops.import_scene.fbx(filepath=path)
    else:
        result = bpy.ops.import_scene.gltf(filepath=path)
    if "FINISHED" not in result:
        raise RuntimeError("Import did not finish")
objects = [o for o in bpy.context.scene.objects if o.type == "MESH" and (not args.objects or o.name in args.objects)]
if not objects or (args.objects and set(args.objects) != {o.name for o in objects}):
    raise ValueError("No matching mesh or requested mesh name missing")
dg = bpy.context.evaluated_depsgraph_get()
rows = []
for obj in sorted(objects, key=lambda x: x.name):
    ev = obj.evaluated_get(dg)
    mesh = ev.to_mesh()
    try:
        mesh.calc_loop_triangles()
        # World-space extent from evaluated vertices, not local bounding-box estimates.
        lo = [float("inf")]*3
        hi = [-float("inf")]*3
        for v in mesh.vertices:
            co = ev.matrix_world @ v.co
            for i in range(3):
                lo[i] = min(lo[i], co[i]); hi[i] = max(hi[i], co[i])
        ext = [round(hi[i]-lo[i], 6) for i in range(3)] if mesh.vertices else [0.0]*3
        rows.append(dict(name=obj.name, vertices=len(mesh.vertices), triangles=len(mesh.loop_triangles), world_extent_BU=ext, uv_layers=[uv.name for uv in mesh.uv_layers], material_slots=[m.name if m else None for m in mesh.materials]))
    finally:
        ev.to_mesh_clear()
print("MODEL3D_MEASURE="+json.dumps(dict(blender=bpy.app.version_string, units=bpy.context.scene.unit_settings.system, scale_length=bpy.context.scene.unit_settings.scale_length, triangles=sum(r["triangles"] for r in rows), meshes=rows), ensure_ascii=True))

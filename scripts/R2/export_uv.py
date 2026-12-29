# Blender background: reads the original FBX (never saves it) and dumps triangles, UVs, normals and tangents per part.
import bpy, sys, numpy as np
src, out = sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
data = {}
for o in sorted((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: o.name):
    m = o.data; m.calc_loop_triangles()
    print("PART", o.name, "|", [s.material.name if s.material else None for s in o.material_slots], "| uv", [u.name for u in m.uv_layers], "| tris", len(m.loop_triangles))
    uv = np.array([[m.uv_layers[0].data[l].uv[:] for l in t.loops] for t in m.loop_triangles], np.float32)
    mw = o.matrix_world; nm = mw.to_3x3().inverted().transposed()
    pos = np.array([[(mw @ m.vertices[v].co)[:] for v in t.vertices] for t in m.loop_triangles], np.float32)
    nor = np.array([[(nm @ m.corner_normals[l].vector).normalized()[:] for l in t.loops] for t in m.loop_triangles], np.float32)
    data[o.name + "/uv"], data[o.name + "/pos"], data[o.name + "/nor"] = uv, pos, nor
np.savez_compressed(out, **data)
print("MATERIALS", sorted(m.name for m in bpy.data.materials))

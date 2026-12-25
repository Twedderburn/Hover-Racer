# The cars as small files for the web page: one lighter mesh (.bin) each.
# blender -b -P Art/make_web.py [-- triangles]
import bpy, os, json, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, "..", "Assets", "Resources", "Car", "Show")
OUT = r"D:\Cowork\portfolio\img\hr\3d"; info = {}
WANT = int(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else 45000
for ID in ("Car", "Hayate", "Tetsu", "Tsubame", "Kuma"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(RES, ("Ryusei" if ID == "Car" else ID) + ".fbx"))
    ob = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.polygons)); extra = [o.name for o in bpy.data.objects if o.type == "MESH" and o is not ob]
    ob.data.calc_loop_triangles(); full = len(ob.data.loop_triangles)
    m = ob.modifiers.new("less", "DECIMATE"); m.ratio = min(1, WANT / full); m.use_collapse_triangulate = True
    # the lighter car keeps the smooth shading of the full one
    src = bpy.data.objects.new("full", ob.data.copy()); src.matrix_world = ob.matrix_world; bpy.context.scene.collection.objects.link(src)
    t = ob.modifiers.new("shade", "DATA_TRANSFER"); t.object = src; t.use_loop_data = True; t.data_types_loops = {"CUSTOM_NORMAL"}; t.loop_mapping = "POLYINTERP_NEAREST"
    me = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles()
    n = len(me.loops); M = np.array(ob.matrix_world)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    li = np.empty(n, np.int32); me.loops.foreach_get("vertex_index", li)
    no = np.empty(n * 3, np.float32); me.corner_normals.foreach_get("vector", no); no = no.reshape(-1, 3) @ np.linalg.inv(M[:3, :3]); no /= np.maximum(np.linalg.norm(no, axis=1, keepdims=True), 1e-9)
    uv = np.empty(n * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    tri = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get("loops", tri)
    lo, hi = co.min(0), co.max(0); size = float(np.abs(co).max())
    q = np.zeros(n, dtype=[("p", "<i2", 4), ("n", "i1", 4), ("u", "<u2", 2)])
    q["p"][:, :3] = np.round(co[li] / size * 32767); q["n"][:, :3] = np.round(no * 127); q["u"] = np.round(np.clip(uv, 0, 1) * 65535)
    u, back = np.unique(q, return_inverse=True); idx = back[tri]
    # order the triangles' vertices by first use, so the file packs better
    first = np.unique(idx, return_index=True)[1]; order = np.argsort(first); rank = np.empty(len(u), np.int64); used = np.unique(idx); rank[used[order]] = np.arange(len(used)); u = u[used[order]]; idx = rank[idx]
    wide = len(u) > 65535
    with open(os.path.join(OUT, ID.lower() + ".bin"), "wb") as f:
        f.write(struct.pack("<IIIf", len(u), len(idx), int(wide), size)); f.write(u.tobytes()); f.write(idx.astype("<u4" if wide else "<u2").tobytes())
    info[ID] = [full, len(u), len(idx) // 3, lo.round(2).tolist(), hi.round(2).tolist(), extra]
print("INFO", json.dumps(info))

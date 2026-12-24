# Turns a raw SAM 3 model (Art/Bodies/<n>_raw.glb) into a game car: welded, 4.8 m long, with clean textures.
# Run:  blender -b --factory-startup --python Art/make_bodies.py -- <body id> <picture folder> [build] [render] [hero=<colour number>]
# Colours come from Assets/Resources/Car/bodies.json, the same file the game reads.
#   _Rest     colour of everything that is not paint        _Zones  R main paint, G accent paint, B paint shading
#   _Mask     R metallic, G occlusion, A smoothness         _Emissive  lamps
import bpy, os, sys, math, json
import numpy as np
from mathutils import Vector
args = sys.argv[sys.argv.index("--") + 1:]
ID, OUT = args[0], args[1]
HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, "..", "Assets", "Resources", "Car")
N = 2048
BODY = [b for b in json.load(open(os.path.join(RES, "bodies.json"), encoding="utf8"))["bodies"] if b["id"] == ID][0]
NUMBER = {"Hayate": 1, "Tetsu": 2, "Tsubame": 3, "Kuma": 4}[ID]


def hexlin(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def step(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def blur(a, r):
    k = np.exp(-0.5 * (np.arange(-3 * r, 3 * r + 1) / r) ** 2); k /= k.sum()
    for ax in (0, 1):
        a = sum(w * np.roll(a, i - 3 * r, ax) for i, w in enumerate(k))
    return a


def save(name, rgb, alpha=None):
    a = np.ones((N, N, 4), np.float32); a[..., :3] = np.clip(rgb, 0, 1)
    if alpha is not None: a[..., 3] = np.clip(alpha, 0, 1)
    im = bpy.data.images.new("out", N, N, alpha=alpha is not None)
    im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(a.ravel()); im.filepath_raw = os.path.join(RES, ID + "_" + name + ".png"); im.file_format = "PNG"; im.save()
    bpy.data.images.remove(im)


def bake(me):
    """Position and normal for every texel."""
    me.calc_loop_triangles()
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    n = len(me.loop_triangles)
    vi = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get("vertices", vi); vi = vi.reshape(-1, 3)
    li = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get("loops", li); li = li.reshape(-1, 3)
    uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2) * N - 0.5
    pos = np.zeros((N, N, 3), np.float32); nor = np.zeros((N, N, 3), np.float32); hit = np.zeros((N, N), bool)
    for t in range(n):
        a, b, c = uv[li[t]]
        det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9: continue
        x0, x1 = max(0, math.floor(min(a[0], b[0], c[0]))), min(N - 1, math.ceil(max(a[0], b[0], c[0])))
        y0, y1 = max(0, math.floor(min(a[1], b[1], c[1]))), min(N - 1, math.ceil(max(a[1], b[1], c[1])))
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        v = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / det
        w = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / det
        u = 1 - v - w; inside = (u >= -0.01) & (v >= -0.01) & (w >= -0.01)
        if not inside.any(): continue
        p = co[vi[t]]; k = np.cross(p[1] - p[0], p[2] - p[0]); k = k / (np.linalg.norm(k) + 1e-12)
        yy, xx = Y[inside], X[inside]
        pos[yy, xx] = u[inside][:, None] * p[0] + v[inside][:, None] * p[1] + w[inside][:, None] * p[2]
        nor[yy, xx] = k; hit[yy, xx] = True
    return pos, nor, hit


def grow(a, hit, n=10):
    """Extends colours past the island edges, so distant mip levels do not bleed."""
    a, hit = a.copy(), hit.copy()
    for _ in range(n):
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
            h = np.roll(hit, d, ax) & ~hit
            a[h] = np.roll(a, d, ax)[h]; hit |= h
    return a


def lamps(x, y, z, nor, dark, red):
    """Head lamps and tail lamps, measured on each model (metres; nose at -y)."""
    ax, front, back = np.abs(x), nor[..., 1] < -0.15, nor[..., 1] > 0.25
    if ID == "Hayate":
        head = dark & (y < -1.45) & (((ax > 0.58) & (ax < 1.0) & (z > 0.05) & (z < 0.22)) | ((ax > 0.72) & (ax < 1.02) & (z > -0.13) & (z < 0.01)))
        tail = red & (y > 1.85) & back & (z > 0.02) & (z < 0.14)
    elif ID == "Tetsu":
        head = front & (y < -2.05) & (ax > 0.36) & (ax < 0.93) & (z > -0.115) & (z < 0.015)
        tail = (y > 2.0) & back & (ax > 0.28) & (ax < 0.88) & (z > -0.04) & (z < 0.09)
    elif ID == "Tsubame":
        top = -0.13 - (1.0 - ax) * 0.22
        head = front & (y < -1.3) & (ax > 0.45) & (ax < 1.02) & (z < top) & (z > top - 0.05)
        tail = red & (y > 1.8) & back & (ax > 0.2) & (z > -0.22) & (z < 0.03)
    else:
        head = dark & front & (y < -1.75) & (ax > 0.36) & (ax < 0.86) & (z > -0.17) & (z < 0.0)
        tail = red & (y > 1.75) & back & (ax < 0.95) & (z > 0.06) & (z < 0.19)
    return head, tail


def glass_box(x, y, z):
    if ID == "Hayate": return (z > 0.12) & (y > -1.15) & (y < 0.4) & (np.abs(x) < 0.62)
    if ID == "Tetsu": return (z > 0.22) & (y > -1.0) & (y < 1.6) & (np.abs(x) < 0.86)
    if ID == "Tsubame": return (z > 0.17) & (y > -0.9) & (y < 0.75) & (np.abs(x) < 0.6)
    return (z > 0.26) & (y > -1.15) & (y < 1.85) & (np.abs(x) < 0.88)


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(HERE, "Bodies", "%d_raw.glb" % NUMBER))
    o = [x for x in bpy.data.objects if x.type == "MESH"][0]
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    o.parent = None
    co = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    lo, hi = co.min(0), co.max(0); k = 4.8 / (hi[1] - lo[1])
    for v, c in zip(o.data.vertices, (co - (lo + hi) / 2) * k): v.co = c
    o.matrix_world.identity(); o.name = o.data.name = ID
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0005); bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_smooth()
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()

    raw = [i for i in bpy.data.images if i.size[0] > 0][0]
    raw.colorspace_settings.name = "Non-Color"; raw.scale(N, N)
    a = np.empty(N * N * 4, np.float32); raw.pixels.foreach_get(a); rgb = a.reshape(N, N, 4)[..., :3]
    pos, nor, hit = bake(o.data)
    x, y, z = pos[..., 0], pos[..., 1], pos[..., 2]
    top, low = rgb.max(-1), rgb.min(-1)
    redness = rgb[..., 0] - np.maximum(rgb[..., 1], rgb[..., 2])
    red = (redness > 0.16) & (redness > 0.38 * top)
    blue = (rgb[..., 2] - rgb[..., 0] > 0.14) & (rgb[..., 2] > 0.25) & (y > 1.5)
    dark = low < 0.34
    white = ~red & ~blue & ~dark
    cab = glass_box(x, y, z)
    glass = cab & ~red & (blur(grow(top, hit, 6), 4) < {"Tetsu": 0.64, "Kuma": 0.56}.get(ID, 0.42))
    if ID == "Tetsu":  # no badges: a plain grille and a plain boot
        grille = (y < -2.05) & (np.abs(x) < 0.36) & (z > -0.13) & (z < 0.03); white &= ~grille; red &= ~grille
        white |= (y > 2.0) & (np.abs(x) < 0.2) & (z > 0.10) & (z < 0.22) & ~cab
    if ID == "Kuma": white &= ~((y < -2.0) & (np.abs(x) < 0.34) & (z > -0.24) & (z < -0.03))
    head, tail = lamps(x, y, z, nor, dark, red)
    pods = red & (z < {"Hayate": -0.47, "Tetsu": -0.47, "Tsubame": -0.40, "Kuma": -0.55}[ID]) & (y > -1.75) & (y < 2.0)
    if ID == "Tetsu": pods &= ((y < -0.85) | (y > 0.95)) & (np.abs(x) > 0.85)
    # Sharp edges from the soft picture: blur every class a little, then the strongest wins
    lampR = tail | pods
    kinds = [white & ~glass & ~head & ~lampR, red & ~glass & ~head & ~lampR, glass & ~head, head, lampR, blue]
    rest = ~np.any(kinds, 0); kinds.append(rest)
    w = np.stack([blur(grow(c.astype(np.float32), hit, 6), 2) for c in kinds], -1)
    win = w.argmax(-1)
    w = np.stack([blur((win == i).astype(np.float32), 1) for i in range(len(kinds))], -1); w /= w.sum(-1, keepdims=True)
    # Flat glass: the raw windows are bumpy, which breaks up the reflections. Kuma also loses the badge on its grille.
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); uvl = bm.loops.layers.uv.active; pane = []
    for v in bm.verts:
        px = [(int(l[uvl].uv.y * N) % N, int(l[uvl].uv.x * N) % N) for l in v.link_loops]
        if (px and all(win[q] == 2 for q in px)) or (ID == "Kuma" and v.co.y < -2.0 and abs(v.co.x) < 0.2 and -0.24 < v.co.z < -0.03): pane.append(v)
    for _ in range(14): bmesh.ops.smooth_vert(bm, verts=pane, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(o.data); bm.free(); print("PANE", len(pane))
    W, R, G, Hd, T, J, C = [w[..., i] for i in range(7)]
    paint = np.clip(W + R, 1e-3, 1)
    tone = np.where(win == 1, rgb[..., 0] / 0.92, low / 0.80)
    shade = np.clip(blur(tone, 1), 0.45, 1.0) ** 1.3
    # near-black, not zero, so the carbon still catches light
    lum = np.clip(rgb.mean(-1), 0, 0.3)
    carbon = np.stack([0.055 + lum * 0.22] * 3, -1); carbon[..., 2] += 0.006
    col = carbon * (C + W + R)[..., None]
    for k_, c in ((G, (0.055, 0.075, 0.09)), (Hd, (0.8, 0.86, 0.9)), (T, (0.35, 0.02, 0.02)), (J, (0.03, 0.18, 0.25))): col = col + np.array(c) * k_[..., None]
    glow = np.array((0.86, 0.95, 1.0)) * Hd[..., None] + np.array((0.9, 0.07, 0.03)) * T[..., None] + np.array((0.2, 0.75, 1.0)) * J[..., None]
    smooth = 0.5 * C + 0.86 * (W + R) + 0.93 * G + 0.9 * (Hd + T + J)
    ao = np.clip(0.55 + 0.45 * shade, 0, 1) * paint + (1 - paint) * 0.9
    save("Rest", grow(col, hit)); save("Zones", grow(np.stack([W, R, shade], -1), hit)); save("Emissive", grow(glow, hit))
    save("Mask", grow(np.stack([0.25 * C, ao, np.zeros_like(ao)], -1), hit), grow(smooth, hit))
    jet = pos[(win == 5) & hit]
    print("BODY", ID, "faces", len(o.data.polygons), "size", [round(v, 3) for v in o.dimensions], "share", [round(float((hit & (win == i)).sum() / hit.sum()), 4) for i in range(7)])
    if len(jet): print("JETS x %.2f z %.2f y %.2f" % (np.abs(jet[:, 0]).mean(), jet[:, 2].mean(), np.percentile(jet[:, 1], 90)))
    m = bpy.data.materials.new(ID); o.data.materials.clear(); o.data.materials.append(m)
    for i in list(bpy.data.images): bpy.data.images.remove(i)
    for q in list(bpy.data.objects):
        if q != o: bpy.data.objects.remove(q)
    bpy.data.orphans_purge(do_recursive=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Bodies", ID + ".blend"), compress=True)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(RES, ID + ".fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False)


def stage():
    s = bpy.context.scene
    s.render.engine = "CYCLES"; s.cycles.samples = 48; s.cycles.use_denoising = True
    p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices()
    for d in p.devices: d.use = d.type == "OPTIX"
    s.cycles.device = "GPU"; s.render.use_persistent_data = True
    s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"
    s.render.resolution_x, s.render.resolution_y = 960, 600
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.02, 0.024, 0.035, 1)
    fm = bpy.data.materials.new("Floor"); fm.use_nodes = True; f = fm.node_tree.nodes["Principled BSDF"]
    f.inputs["Base Color"].default_value = (0.02, 0.022, 0.03, 1); f.inputs["Roughness"].default_value = 0.22
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -0.95)); bpy.context.object.data.materials.append(fm)
    for loc, size, power in (((0, 0, 4.5), (3, 7), 170), ((5, 3, 2.2), (2, 5), 110), ((-5, 2, 2.2), (2, 5), 110), ((0, -6.5, 2.4), (5, 1.5), 120), ((0, 6.5, 2.4), (5, 1.5), 120)):
        d = bpy.data.lights.new("Soft", "AREA"); d.shape = "RECTANGLE"; d.size, d.size_y = size; d.energy = power
        o = bpy.data.objects.new("Soft", d); s.collection.objects.link(o); o.location = loc
        o.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 58
    m = bpy.data.objects[ID].data.materials[0]; m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]
    def tex(name, data):
        n = t.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(os.path.join(RES, name))
        if data: n.image.colorspace_settings.name = "Non-Color"; n.image.alpha_mode = "CHANNEL_PACKED"
        return n
    def math_(op, x, y):
        n = t.nodes.new("ShaderNodeMath"); n.operation = op
        for i, v in enumerate((x, y)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: t.links.new(v, n.inputs[i])
        return n.outputs[0]
    def scale(col, f):
        n = t.nodes.new("ShaderNodeVectorMath"); n.operation = "SCALE"
        if isinstance(col, tuple): n.inputs[0].default_value = col
        else: t.links.new(col, n.inputs[0])
        t.links.new(f, n.inputs["Scale"]); return n
    def add(x, y):
        n = t.nodes.new("ShaderNodeVectorMath"); t.links.new(x, n.inputs[0]); t.links.new(y, n.inputs[1]); return n.outputs[0]
    zo = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(tex(ID + "_Zones.png", True).outputs[0], zo.inputs[0])
    mk = tex(ID + "_Mask.png", True); ms = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(mk.outputs[0], ms.inputs[0])
    main = scale((1, 1, 1), math_("MULTIPLY", zo.outputs[0], zo.outputs[2])); acc = scale((1, 0, 0), math_("MULTIPLY", zo.outputs[1], zo.outputs[2]))
    paint = math_("ADD", zo.outputs[0], zo.outputs[1])
    rest = scale(tex(ID + "_Rest.png", False).outputs[0], math_("SUBTRACT", 1.0, paint))
    t.links.new(add(add(main.outputs[0], acc.outputs[0]), rest.outputs[0]), b.inputs["Base Color"])
    pm = math_("MULTIPLY", paint, 0.0); t.links.new(math_("MAXIMUM", ms.outputs[0], pm), b.inputs["Metallic"])
    ps = math_("MULTIPLY", paint, 0.0); t.links.new(math_("SUBTRACT", math_("SUBTRACT", 1.0, mk.outputs[1]), ps), b.inputs["Roughness"])
    nt = tex("Car_Normal.png", True); nm = t.nodes.new("ShaderNodeNormalMap"); t.links.new(nt.outputs[0], nm.inputs[1]); t.links.new(nm.outputs[0], b.inputs["Normal"])
    t.links.new(tex(ID + "_Emissive.png", False).outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 5
    b.inputs["Coat Roughness"].default_value = 0.05
    return s, cam, b, main, acc, pm.node, ps.node


FINISH = {"gloss": (0.0, 0.86, 0.7), "metal": (0.75, 0.80, 0.8), "matte": (0.1, 0.42, 0.0)}  # metallic, smoothness, clear coat


def dress(kit, c):
    s, cam, b, main, acc, pm, ps = kit
    metal, smooth, coat = FINISH[c["finish"]]
    main.inputs[0].default_value = hexlin(c["main"]); acc.inputs[0].default_value = hexlin(c["accent"])
    pm.inputs[1].default_value = metal; ps.inputs[1].default_value = smooth - 0.86; b.inputs["Coat Weight"].default_value = coat


def shot(kit, name, loc, aim=(0, 0, -0.12), lens=58):
    s, cam = kit[:2]; cam.location = loc; cam.data.lens = lens
    cam.rotation_euler = (Vector(aim) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    s.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True)


if "build" in args: build()
else: bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "Bodies", ID + ".blend"))
heroes = [int(a[5:]) for a in args if a.startswith("hero=")]
if heroes:  # one wide picture for the car screen
    kit = stage(); dress(kit, BODY["colours"][heroes[0]])
    kit[0].render.resolution_x, kit[0].render.resolution_y = 1920, 1080; kit[1].data.shift_x = -0.13
    shot(kit, ID + "_hero", (4.9, -6.6, 1.5), (0, 0, -0.25), 52)
if "render" in args or "test" in args:
    os.makedirs(OUT, exist_ok=True); kit = stage()
    for i, c in enumerate(BODY["colours"][:1] if "test" in args else BODY["colours"]):
        dress(kit, c)
        shot(kit, "%s_%d_front" % (ID, i), (4.7, -6.5, 2.2))
        if i == 0 or "test" in args: shot(kit, "%s_%d_rear" % (ID, i), (3.7, 7.2, 2.7))

"""Scenery for Warehouse Nine, Satoyama Road and Sunken Shrine, from the Higgsfield pictures and models in Art/Scenery.
Run: blender -b --factory-startup --python Art/make_scenery.py -- <preview.png>
Writes Kit.fbx and the textures to Assets/Resources/Scenery."""
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, "Scenery"); OUT = os.path.join(HERE, "..", "Assets", "Resources", "Scenery"); PREVIEW = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def pixels(im):
    a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(im.size[1], im.size[0], 4)
def load(name): 
    im = bpy.data.images.load(os.path.join(SRC, name + ".png")); im.colorspace_settings.name = "Non-Color"; return pixels(im)
def save(name, a):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, name + ".png"); im.file_format = "PNG"; im.save(); return im
def smooth(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def cutout(a):
    """Takes the blue background away and spreads the edge colours outwards, so no blue rim shows from far away."""
    a = a.copy(); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    alpha = 1 - smooth(0.06, 0.40, b - np.maximum(r, g))
    a[..., 2] = np.minimum(b, np.maximum(r, g) * 0.98)
    solid = alpha > 0.85; rgb = np.where(solid[..., None], a[..., :3], 0); w = solid.astype(np.float32)
    for _ in range(40):
        s, n = rgb * w[..., None], w.copy(); ss, nn = s.copy(), n.copy()
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): ss += np.roll(s, d, ax); nn += np.roll(n, d, ax)
        new = (w == 0) & (nn > 0); rgb[new] = (ss[new] / nn[new][:, None]); w[new] = 1
    mean = a[solid][:, :3].mean(0); rgb[w == 0] = mean
    return np.dstack([rgb, alpha])


def bring(name, size, stretch=1.0, faces=3000):
    """Imports a raw model, stands it on the ground and drops loose crumbs."""
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, name + "_raw.glb"))
    ob = [o for o in bpy.data.objects if o not in old and o.type == "MESH"][0]
    mat = ob.matrix_world.copy(); ob.parent = None; ob.data.transform(mat); ob.matrix_world.identity()
    tex = [i for i in bpy.data.images if i.name.startswith("Image_0") and i.size[0]][-1]; tex = pixels(tex).copy()
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    seen, parts = set(), []
    for v in bm.verts:
        if v in seen: continue
        todo, part = [v], []; seen.add(v)
        while todo:
            q = todo.pop(); part.append(q)
            for e in q.link_edges:
                o = e.other_vert(q)
                if o not in seen: seen.add(o); todo.append(o)
        parts.append(part)
    big = max(len(p) for p in parts)
    bmesh.ops.delete(bm, geom=[v for p in parts if len(p) < big * 0.02 for v in p], context="VERTS")
    bm.to_mesh(ob.data); bm.free()
    if len(ob.data.polygons) > faces:
        d = ob.modifiers.new("d", "DECIMATE"); d.ratio = faces / len(ob.data.polygons); bpy.context.view_layer.objects.active = ob; ob.select_set(True); bpy.ops.object.modifier_apply(modifier="d")
    lo = min(v.co.z for v in ob.data.vertices)
    for v in ob.data.vertices: v.co = Vector((v.co.x * size, v.co.y * size, (v.co.z - lo) * size * stretch))
    for p in ob.data.polygons: p.use_smooth = True
    return ob, tex


def material(name, image=None, colour=(1, 1, 1, 1), clip=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = colour; b.inputs["Roughness"].default_value = 0.8
    if image:
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(OUT, image + ".png")); m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
        if clip: m.node_tree.links.new(t.outputs[1], b.inputs["Alpha"])
    return m


def green(a):
    """The same as cutout, for a green background."""
    b = a[..., [0, 2, 1, 3]]; return cutout(b)[..., [0, 2, 1, 3]]
def opaque(a): a = a.copy(); a[..., 3] = 1; return a
def crop(a, pad=6):
    ys = np.where((a[..., 3] > 0.5).sum(1) > 3)[0]; xs = np.where((a[..., 3] > 0.5).sum(0) > 3)[0]
    return a[max(0, ys.min()):ys.max() + pad, max(0, xs.min() - pad):xs.max() + pad]
def normal(name, a, k):
    h = a[..., :3].mean(2); dx = np.roll(h, 1, 1) - np.roll(h, -1, 1); dy = np.roll(h, 1, 0) - np.roll(h, -1, 0)
    n = np.dstack([dx * k, dy * k, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True); save(name, np.dstack([n * 0.5 + 0.5, np.ones_like(h)]))


# ---- Pictures
save("Cedar", crop(cutout(load("cedar")))); save("Kelp", crop(cutout(load("kelp")))); save("Fish", green(load("fish")))
fuji = crop(green(load("fuji"))); fuji[:, :, 3] *= smooth(0, 0.22, np.linspace(0, 1, fuji.shape[0]))[:, None]; u = np.linspace(0, 1, fuji.shape[1]); fuji[..., 3] *= (smooth(0, 0.24, u) * smooth(1, 0.76, u))[None]; save("Fuji", fuji)
sky = opaque(load("sky")); v = np.linspace(0, 1, sky.shape[0]); sky[..., 3] = (1 - smooth(0.55, 0.98, v))[:, None]; save("Sky", sky)
c = load("coral"); sat = c[..., :3].max(2) - c[..., :3].min(2); al = np.maximum(smooth(0.10, 0.2, sat), smooth(0.62, 0.5, c[..., :3].max(2)) if False else 1 - smooth(0.45, 0.6, c[..., :3].max(2)))
c[..., 3] = al; save("Reef", crop(c))
for n in ("grass", "sand", "boxes"): save(n.capitalize(), opaque(load(n)))
normal("Sand_Normal", load("sand"), 4); normal("Grass_Normal", load("grass"), 3)
rice = opaque(load("rice")); g = smooth(0.02, 0.14, rice[..., 1] - np.maximum(rice[..., 0], rice[..., 2]))
rice[..., :3] = rice[..., :3] * (0.32 + 1.05 * g[..., None]); save("Rice", rice)
save("Rice_Mask", np.dstack([np.zeros_like(g), np.ones_like(g), np.zeros_like(g), 0.95 - 0.75 * g]))
N = 512; yy, xx = np.mgrid[0:N, 0:N] / N  # light on the sea floor: bright lines where cells meet
def cells(seed, n):
    p = np.random.RandomState(seed).rand(n, 2); d = np.stack([np.hypot((xx - x + 0.5) % 1 - 0.5, (yy - y + 0.5) % 1 - 0.5) for x, y in p]); d.sort(0); return 1 - np.clip((d[1] - d[0]) * math.sqrt(n) * 4.5, 0, 1)
w = np.clip(0.3 + 0.9 * (cells(1, 34) ** 3 + 0.7 * cells(2, 60) ** 3), 0, 1); save("Caustics", np.dstack([w, w, w, w]))
s = np.where((xx * 4 + yy * 4) % 1 < 0.5, 1.0, 0.0); save("Hazard", np.dstack([0.85 * s + 0.02, 0.6 * s + 0.02, 0.02 * s + 0.02, np.ones_like(s)]))

# ---- Models from Higgsfield
made = []
for name, size, faces, bright in (("forklift", 6.5, 2600, 1.3), ("minka", 26, 3600, 1.35), ("shrine", 27, 4200, 1.3), ("whale", 34, 2400, 1.2), ("coral", 11, 1500, 1.2)):
    ob, tex = bring(name, size, 1, faces); t = opaque(tex); t[..., :3] *= bright; N2 = name.capitalize(); save(N2, t)
    if name == "minka":
        lit = smooth(0.42, 0.62, tex[..., 2]) ; save("Minka_Emissive", np.dstack([lit, lit * 0.62, lit * 0.28, np.ones_like(lit)]))
    if name == "coral": save("CoralB", t[..., [0, 2, 1, 3]] * np.array([0.75, 1.0, 1.9, 1])); save("CoralC", t * np.array([1.15, 2.3, 0.6, 1]))
    ob.data.materials.clear(); ob.data.materials.append(material(N2, N2)); ob.name = N2; made.append(ob)


# ---- Simple pieces built here
def box(bm, uv, x0, x1, y0, y1, z0, z1, mat, pic=None, scale=3.0, skip=()):
    P = lambda x, y, z: bm.verts.new((x, y, z))
    F = {"-x": [(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)], "+x": [(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], "-y": [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)],
         "+y": [(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)], "+z": [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], "-z": [(x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0)]}
    for k, q in F.items():
        if k in skip: continue
        f = bm.faces.new([P(*c) for c in q]); f.material_index = mat
        if pic is not None: u, v = (pic % 2) * 0.5 + 0.012, (pic // 2) * 0.5 + 0.012; t = ((u, v), (u + 0.476, v), (u + 0.476, v + 0.476), (u, v + 0.476))
        else: a = (q[1][0] - q[0][0], q[1][1] - q[0][1]); w = math.hypot(*a) or 1; h = math.dist(q[1], q[2]); t = ((0, 0), (w / scale, 0), (w / scale, h / scale), (0, h / scale))
        for l, c in zip(f.loops, t): l[uv].uv = c
def finish(name, bm, mats):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    for m in mats: me.materials.append(m)
    made.append(ob); return ob
flat = lambda n, c, i=None: bpy.data.materials.get(n) or material(n, i, c)
MB, MO, MS, MY, MH, MG = flat("Boxes", (1, 1, 1, 1), "Boxes"), flat("RackBeam", (0.8, 0.25, 0.03, 1)), flat("RackPost", (0.08, 0.15, 0.3, 1)), flat("CraneYellow", (0.85, 0.5, 0.03, 1)), flat("Hazard", (1, 1, 1, 1), "Hazard"), flat("Ring", (0.3, 0.35, 0.38, 1))
for k, seed in enumerate((3, 8, 15)):  # a rack: 24 m long, 5.5 m deep, 36 m high
    r = random.Random(seed); bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); D = 2.75
    for b in range(4):
        y = -12 + b * 8
        for x in (-D, D): box(bm, uv, x - 0.22, x + 0.22, y - 0.22, y + 0.22, 0, 36.5, 2, skip=("-z",))
    for lv in range(6):
        z = 0.3 + lv * 6
        if lv:
            for x in (-D, D): box(bm, uv, x - 0.14, x + 0.14, -12, 12, z - 0.5, z, 1, skip=("-y", "+y"))
            box(bm, uv, -D, D, -12, 12, z - 0.14, z - 0.05, 2, skip=("-y", "+y", "-x", "+x"))
        for b in range(3):
            y = -11.6 + b * 8
            while y < -4.6 + b * 8:
                w = r.uniform(1.7, 3.4)
                if y + w > -4.3 + b * 8: break
                if r.random() > 0.1: box(bm, uv, -D + r.uniform(0, .5), D - r.uniform(0, .5), y, y + w - 0.14, z, z + r.uniform(1.8, 4.9), 0, r.randrange(4), skip=("-z",))
                y += w
    finish("Rack" + "ABC"[k], bm, [MB, MO, MS])
bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")  # a gantry crane over the road
for x in (-38.5, 38.5):
    for y in (-4, 4): box(bm, uv, x - .8, x + .8, y - .8, y + .8, -3, 7, 1, scale=4); box(bm, uv, x - .8, x + .8, y - .8, y + .8, 7, 33, 0)
    box(bm, uv, x - .6, x + .6, -5, 5, 31.5, 33, 0)
for y in (-3, 3): box(bm, uv, -42, 42, y - .7, y + .7, 33, 36.4, 0)
box(bm, uv, 9, 16, -3.6, 3.6, 36.4, 39, 2); box(bm, uv, 12.3, 12.6, -.15, .15, 26, 33, 2); box(bm, uv, 11.4, 13.5, -.8, .8, 24, 26, 1, scale=4)
finish("Crane", bm, [MY, MH, MS])
bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")  # one ring of the sea tunnel, 41 m radius
S = 28; ring = []
for i in range(S + 1):
    a = math.radians(-12 + 204 * i / S); ring.append([bm.verts.new((math.cos(a) * r, y, math.sin(a) * r)) for r, y in ((40.2, -.5), (40.2, .5), (41.6, .5), (41.6, -.5))])
for p, q in zip(ring, ring[1:]):
    for k in range(4): f = bm.faces.new((p[k], p[(k + 1) % 4], q[(k + 1) % 4], q[k])); f.material_index = 0
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
finish("Ring", bm, [MG])
wood = flat("PoleWood", (0.16, 0.1, 0.06, 1)); bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")  # a power pole
box(bm, uv, -.22, .22, -.22, .22, -2, 17, 0); box(bm, uv, -2.4, 2.4, -.12, .12, 15.4, 15.7, 0); box(bm, uv, -1.7, 1.7, -.12, .12, 13.9, 14.2, 0)
for x in (-2.2, 0, 2.2): box(bm, uv, x - .1, x + .1, -.1, .1, 15.7, 16.2, 1)
box(bm, uv, .3, 1.2, -.45, .45, 11.6, 13.3, 1); finish("Pole", bm, [wood, MS])

bpy.ops.object.select_all(action="DESELECT")
for o in made: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Kit.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", use_tspace=False, bake_anim=False, path_mode="STRIP")
print("KIT", [(o.name, len(o.data.polygons), [round(d, 1) for d in o.dimensions]) for o in made])

for i, o in enumerate(made): o.location = ((i % 6) * 48 - 120, -(i // 6) * 75, 0)
sc = bpy.context.scene; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 2000; cam.location = (0, -330, 130); cam.rotation_euler = (math.radians(70), 0, 0)
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sc.collection.objects.link(sun); sun.data.energy = 3; sun.rotation_euler = (0.7, 0.3, 0)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.65, 0.7, 1)
sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 1280, 720; sc.view_settings.view_transform = "Standard"; sc.render.filepath = PREVIEW; bpy.ops.render.render(write_still=True)

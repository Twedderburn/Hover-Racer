# Builds the Sakura Forest kit from Art/Sakura (Higgsfield pictures and SAM 3 models).
# Run:  blender -b --factory-startup --python Art/make_sakura.py -- <preview.png>
# Out:  Assets/Resources/Sakura/Kit.fbx and its textures. Sizes are metres.
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, "Sakura")
OUT = os.path.join(HERE, "..", "Assets", "Resources", "Sakura"); os.makedirs(OUT, exist_ok=True)
PREVIEW = sys.argv[sys.argv.index("--") + 1]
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


save("Blossom", cutout(load("blossom")))
save("Tree", cutout(load("tree")))
bush = cutout(load("bush")); rows = np.where((bush[..., 3] > 0.5).sum(1) > 20)[0]
save("Bush", bush[:max(256, min(512, rows.max() + 8))])
fl = load("floor"); fl[..., 3] = 1; save("Floor_Base", fl)
h = fl[..., :3].mean(2); dx = np.roll(h, 1, 1) - np.roll(h, -1, 1); dy = np.roll(h, 1, 0) - np.roll(h, -1, 0)
n = np.dstack([dx * 3, dy * 3, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True); save("Floor_Normal", np.dstack([n * 0.5 + 0.5, np.ones_like(h)]))

# Fallen petals: thick against the barrier (left edge of the picture), thinning out towards the road
rng = np.random.default_rng(7); S = 1024; drift = np.zeros((S, S, 4), np.float32); drift[..., :3] = (0.93, 0.72, 0.78)
yy, xx = np.mgrid[-9:10, -9:10]
for _ in range(9000):
    x = int(min(S - 12, 10 + rng.exponential(150))); y = int(rng.integers(0, S)); a = rng.uniform(0, 6.28); L, W = rng.uniform(5, 8), rng.uniform(3, 5)
    u, v = (xx * math.cos(a) + yy * math.sin(a)) / L, (yy * math.cos(a) - xx * math.sin(a)) / W; m = u * u + v * v < 1
    Y, X = (y + yy[m]) % S, x + xx[m]; ok = (X >= 0) & (X < S); tone = rng.uniform(0.82, 1.06)
    drift[Y[ok], X[ok], :3] = np.array((0.95, 0.74 + rng.uniform(-.06, .08), 0.80)) * tone; drift[Y[ok], X[ok], 3] = 1
save("Petals", drift)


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


trunk, tex = bring("trunk", 34.0, 1.22, 2600)
tex[..., :3] = tex[..., :3] * 1.25; tex[..., 3] = 1; save("Bark", tex)
lantern, tex = bring("lantern", 4.6, 1, 1500); tex[..., 3] = 1; save("Lantern", tex)
lit = smooth(0.42, 0.7, tex[..., 0]) * smooth(0.12, 0.3, tex[..., 0] - tex[..., 2]); save("Lantern_Emissive", np.dstack([lit, lit * 0.62, lit * 0.25, np.ones_like(lit)]))
trunk.data.materials.clear(); trunk.data.materials.append(material("Bark", "Bark"))
lantern.data.materials.clear(); lantern.data.materials.append(material("Lantern", "Lantern")); lantern.name = "Lantern"
pink = material("Blossom", "Blossom", clip=True)
floor_z = 11.0


def crown(name, seed, cards, reach):
    """Trunk plus big flat sprays of blossom at the ends of the branches."""
    rnd = random.Random(seed); ob = trunk.copy(); ob.data = trunk.data.copy(); ob.name = name; bpy.context.scene.collection.objects.link(ob); ob.data.materials.append(pink)
    pts = [v.co.copy() for v in ob.data.vertices if math.hypot(v.co.x, v.co.y) > 6.5 and v.co.z > floor_z or v.co.z > 19]
    chosen = []
    while len(chosen) < cards:  # spread evenly: keep the candidate that is furthest from the others
        best = max(rnd.sample(pts, 12), key=lambda p: min([(p - q).length for q in chosen] or [1]) + rnd.random() * 0.5); chosen.append(best)
    middle = Vector((0, 0, 15)); bm = bmesh.new(); bm.from_mesh(ob.data); uv = bm.loops.layers.uv.active; normals = {}
    for p in chosen:
        out = (p - middle).normalized(); c = p + out * rnd.uniform(-0.5, reach); c.z = max(c.z, floor_z + 1)
        n = (out + Vector((rnd.uniform(-.9, .9), rnd.uniform(-.9, .9), rnd.uniform(-.5, .9)))).normalized()
        a = n.orthogonal().normalized(); a.rotate(__import__("mathutils").Quaternion(n, rnd.uniform(0, 6.28))); b = n.cross(a); r = rnd.uniform(3.3, 4.9)
        for u, w in ((a, b), (a, n)):  # two crossed pictures, so none is ever seen only from its edge
            vs = [bm.verts.new(c + u * r * x + w * r * y) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f = bm.faces.new(vs); f.material_index = 1; f.smooth = True
            for l, t in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = t
    bm.to_mesh(ob.data); bm.free(); me = ob.data
    # Light the crown like one soft cloud: every spray's normal points away from the middle of the tree
    normal = [Vector(l.normal) for l in me.corner_normals] if False else [Vector(c.vector) for c in me.corner_normals]
    for p in me.polygons:
        if p.material_index == 1:
            for i in p.loop_indices: normal[i] = (me.vertices[me.loops[i].vertex_index].co - Vector((0, 0, 10))).normalized()
    me.normals_split_custom_set(normal); return ob


trees = [crown("TreeA", 1, 92, 1.8), crown("TreeB", 5, 84, 2.4)]
bpy.data.objects.remove(trunk)

# Torii: 80 m between the posts, so it clears the road and both barriers
red, black = material("Torii", colour=(0.55, 0.05, 0.02, 1)), material("ToriiBlack", colour=(0.02, 0.02, 0.022, 1))
bm = bmesh.new()
def beam(profile, bend, mat):
    """A cross-section (y, z) swept along x, with the ends curving up."""
    rings = []; xs = [i / 12 * 2 - 1 for i in range(13)]
    for t in xs:
        rings.append([bm.verts.new((t * profile["half"] * (1 + 0.03 * (z > profile["mid"])), y, z + bend * abs(t) ** 2.6)) for y, z in profile["pts"]])
    k = len(profile["pts"])
    for a, b in zip(rings, rings[1:]):
        for i in range(k): bm.faces.new((a[i], a[(i + 1) % k], b[(i + 1) % k], b[i])).material_index = mat
    bm.faces.new(rings[0][::-1]).material_index = mat; bm.faces.new(rings[-1]).material_index = mat
def rect(half, y, z0, z1): return dict(half=half, mid=(z0 + z1) / 2, pts=[(-y, z0), (y, z0), (y, z1), (-y, z1)])
def post(x, lean, r0, r1, z0, z1, mat):
    rings = [[bm.verts.new((x + lean * (z - z0) / 30 + r * math.cos(i * math.pi / 8), r * math.sin(i * math.pi / 8), z)) for i in range(16)] for z, r in ((z0, r0), (z1, r1))]
    for i in range(16): f = bm.faces.new((rings[0][i], rings[0][(i + 1) % 16], rings[1][(i + 1) % 16], rings[1][i])); f.material_index = mat; f.smooth = True
    bm.faces.new(rings[1]).material_index = mat
for s in (-1, 1):
    post(s * 40, -s * 1.6, 1.9, 1.6, -8, 29, 0); post(s * 40, -s * 0.2, 2.35, 2.3, -8, 2.4, 1)
beam(rect(45, 0.8, 21.2, 23.4), 0, 0)          # tie beam
beam(rect(47, 1.25, 28.6, 30.6), 1.8, 0)       # lintel
beam(dict(half=50, mid=31.6, pts=[(-1.9, 30.6), (1.9, 30.6), (2.5, 32.0), (0, 32.9), (-2.5, 32.0)]), 2.2, 1)
for v0, v1 in (((-1.7, -0.9, 23.4), (1.7, 0.9, 28.7)),): 
    g = bmesh.ops.create_cube(bm, size=1)["verts"]
    for v in g: v.co = Vector([a + (b - a) * (c + 0.5) for a, b, c in zip(v0, v1, v.co)])
    for f in {f for v in g for f in v.link_faces}: f.material_index = 0
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("Torii"); bm.to_mesh(me); torii = bpy.data.objects.new("Torii", me); bpy.context.scene.collection.objects.link(torii); me.materials.append(red); me.materials.append(black)

for o in bpy.data.objects: o.select_set(o in trees + [lantern, torii])
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Kit.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", use_tspace=False, bake_anim=False, path_mode="STRIP")
print("KIT", [(o.name, len(o.data.polygons), [round(x, 1) for x in o.dimensions]) for o in trees + [lantern, torii]])

# A quick look
trees[0].location = (-44, 0, 0); trees[1].location = (44, 0, 0); lantern.location = (-35, -14, 0)
sc = bpy.context.scene; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.85, .78, .8, 1)
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (math.radians(55), 0, math.radians(30)); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); cam.data.lens = 24; cam.location = (0, -75, 5); cam.rotation_euler = (math.radians(95), 0, 0); sc.collection.objects.link(cam); sc.camera = cam
sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 1280, 720; sc.render.filepath = PREVIEW; sc.view_settings.view_transform = "Standard"; bpy.ops.render.render(write_still=True)

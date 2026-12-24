# Makes the car skins. Each skin is a new set of textures for the same Car.fbx.
# Run:  blender -b Art/HoverCar.blend --python Art/make_skins.py -- <output folder> [render] [name name ...]
# "render" also makes a front and a rear picture of every skin.
import bpy, os, sys, math
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]
RENDER = "render" in args
HERO = "hero" in args        # one wide picture for the car selection screen
ONLY = [a for a in args[1:] if a not in ("render", "hero")]
CAR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Car", "Car_")
os.makedirs(OUT, exist_ok=True)
N = 2048


def load(kind):
    im = bpy.data.images.load(CAR + kind + ".png")
    im.colorspace_settings.name = "Non-Color"
    a = np.empty(N * N * 4, dtype=np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(N, N, 4)


def save(path, rgb, alpha=None):
    a = np.ones((N, N, 4), dtype=np.float32)
    a[..., :3] = np.clip(rgb, 0, 1)
    if alpha is not None: a[..., 3] = np.clip(alpha, 0, 1)
    im = bpy.data.images.new("out", N, N, alpha=alpha is not None)
    im.colorspace_settings.name = "Non-Color"
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(a.ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()
    bpy.data.images.remove(im)


def bake():
    """Position and normal on the model for every texel, so patterns ignore the texture seams."""
    me = bpy.data.objects["Car"].data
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
        u = 1 - v - w
        inside = (u >= -0.01) & (v >= -0.01) & (w >= -0.01)
        if not inside.any(): continue
        p = co[vi[t]]
        k = np.cross(p[1] - p[0], p[2] - p[0]); k = k / (np.linalg.norm(k) + 1e-12)
        yy, xx = Y[inside], X[inside]
        pos[yy, xx] = u[inside][:, None] * p[0] + v[inside][:, None] * p[1] + w[inside][:, None] * p[2]
        nor[yy, xx] = k; hit[yy, xx] = True
    for _ in range(10):  # grow past the island edges, so mip levels do not bleed
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)):
            h2 = np.roll(hit, d, ax) & ~hit
            pos[h2] = np.roll(pos, d, ax)[h2]; nor[h2] = np.roll(nor, d, ax)[h2]; hit |= h2
    return pos, nor


def hexc(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
def step(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t[..., None]


base, mask, glow = load("Base"), load("Mask"), load("Emissive")
P, NRM = bake()
rgb = base[..., :3]
red = np.clip((rgb[..., 0] - np.maximum(rgb[..., 1], rgb[..., 2])) / 0.6, 0, 1)
white = step(0.3, 0.8, rgb.min(-1))
red = np.minimum(np.where(rgb[..., 0] > 0.15, step(0.15, 0.6, (rgb[..., 0] - rgb[..., 1:].max(-1)) / np.maximum(rgb[..., 0], 0.05)), 0), 1 - white)
shadeW, shadeR = np.clip(rgb.min(-1) / 0.92, 0, 1.05), np.clip(rgb[..., 0] / 0.76, 0, 1.05)
paint = np.clip(white + red, 0, 1)
shade = (white * shadeW + red * shadeR) / np.maximum(paint, 1e-3)

# Is +Y or -Y the nose? The cold white head lights are at the nose.
gl = glow[..., :3]
heads = (gl.min(-1) > 0.6)
NOSE = 1.0 if P[heads][:, 1].mean() > 0 else -1.0
L = P[..., 1] * NOSE            # length, + = nose
W, H = P[..., 0], P[..., 2]     # width, height
side = step(0.45, 0.7, np.abs(NRM[..., 0]))  # 1 on the flanks, 0 on top
A = np.where(np.abs(W) >= 0, np.abs(W), 0)
V = np.where(side > 0.5, H, W)  # second axis of a flat pattern
rng = np.random.default_rng(23)


def noise(x, y, z, seed):
    """Smooth value noise, 0..1."""
    g = np.random.default_rng(seed).random((32, 32, 32), np.float32)
    i = [np.floor(v).astype(int) for v in (x, y, z)]
    f = [v - np.floor(v) for v in (x, y, z)]; f = [t * t * (3 - 2 * t) for t in f]
    o = np.zeros_like(x)
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (f[0] if a else 1 - f[0]) * (f[1] if b else 1 - f[1]) * (f[2] if c else 1 - f[2])
                o += w * g[(i[0] + a) % 32, (i[1] + b) % 32, (i[2] + c) % 32]
    return o


def cells(scale, seed):
    """Distance to the nearest and the second nearest of random points on the model."""
    r = np.random.default_rng(seed)
    n = int(9 / scale ** 2)
    pts = np.stack([r.uniform(-1.3, 1.3, n), r.uniform(-2.5, 2.5, n), r.uniform(-0.7, 0.7, n)], 1).astype(np.float32)
    d1 = np.full((N, N), 9, np.float32); d2 = d1.copy()
    for p in pts:
        d = np.sqrt((W - p[0]) ** 2 + (L - p[1]) ** 2 + (H - p[2]) ** 2)
        near = d < d1
        d2 = np.where(near, d1, np.minimum(d2, d)); d1 = np.where(near, d, d1)
    return d1, d2


def solid(c): return np.broadcast_to(hexc(c), (N, N, 3)).astype(np.float32)
def zones(main, accent): return mix(solid(main), solid(accent), red / np.maximum(paint, 1e-3))


# --- the twelve skins. Each returns: colour, metallic, smoothness (last two: numbers or maps) ---
def akatsuki():  # dawn: gold nose, red body, violet tail
    t = (L + 2.4) / 4.8
    c = mix(solid("#3A1150"), solid("#D8263A"), step(0.05, 0.5, t)); c = mix(c, solid("#FF9A2E"), step(0.5, 0.98, t))
    return mix(c, solid("#FFE3B0"), step(0.4, 0.6, red) * 0.85), 0.35, 0.86

def wangan(): return zones("#0B1F4B", "#C9D2DE"), 0.75, 0.9

def kitsune():
    c = zones("#E8641B", "#1B1512")
    return mix(c, solid("#FFF4E4"), step(-0.02, 0.02, -H - 0.06 + 0.08 * np.sin(L * 5)) * side), 0.05, 0.85

def sakura():
    c = zones("#F7C3D3", "#FFF7F8")
    r = np.random.default_rng(8)
    for _ in range(150):  # petals: small notched hearts scattered over the body
        q = np.array([r.uniform(-1.2, 1.2), r.uniform(-2.4, 2.4), r.uniform(-0.5, 0.65)]); a = r.uniform(0, 6.28); s = r.uniform(0.05, 0.10)
        du, dv = L - q[1], np.where(side > 0.5, H - q[2], W - q[0])
        near = np.where(side > 0.5, np.sign(W) == np.sign(q[0]), True)
        u, v = (du * math.cos(a) + dv * math.sin(a)) / s, (-du * math.sin(a) + dv * math.cos(a)) / s
        petal = 1 - (u ** 2 * 0.55 + (v * (1.25 - 0.25 * u)) ** 2) - 0.5 * np.clip(u - 0.75 + np.abs(v) * -1.5, 0, 1)
        c = mix(c, solid("#E0457B" if r.random() < 0.55 else "#FFFFFF"), step(0, 0.12, petal) * near)
    return c, 0.1, 0.88

def matcha():
    c = zones("#5F7F3A", "#F1E7CC")
    return c, 0.0, 0.42

def koi():
    n = noise(W * 1.7 + 5, L * 1.5 + 9, H * 1.7 + 4, 3) * 0.7 + noise(W * 4 + 5, L * 4 + 9, H * 4 + 4, 4) * 0.3
    m = noise(W * 2.6 + 15, L * 2.4 + 3, H * 2.6 + 9, 6) * 0.75 + noise(W * 6 + 5, L * 6 + 9, H * 6 + 4, 7) * 0.25
    c = mix(solid("#F7F3EA"), solid("#EC4A12"), step(0.50, 0.525, n))
    return mix(c, solid("#15161A"), step(0.62, 0.64, m)), 0.05, 0.94

def raijin():
    z = np.abs(((L * 1.05 + V * 0.55 + 0.16 * (2 * np.abs(2 * ((V * 2.3) % 1) - 1) - 1)) % 1.15) - 0.55)
    return mix(solid("#FFC814"), solid("#121214"), 1 - step(0.13, 0.145, z)), 0.05, 0.85

def oni():  # matt black with red face-paint strokes
    k = A * 1.0 + H * 0.35
    z = np.abs(((k * 2.4 - (L * 0.55) ** 2 * 0.9 + 0.25 * np.sin(L * 1.6)) % 1.0) - 0.5)
    w = 0.13 * (0.35 + 0.65 * np.abs(np.sin(L * 1.3 + 0.6)))
    return mix(solid("#17171A"), solid("#D5121E"), 1 - step(w, w + 0.02, z)), 0.0, 0.38

def seigaiha():  # overlapping wave scales
    r = 0.17; u, v = L / r, V / r
    out = np.full((N, N), 9.0, np.float32); done = np.zeros((N, N), bool)
    row0 = np.floor(v * 2)
    for k in range(0, 4):  # the lowest row covers the ones above it
        row = row0 - 1 + k - 1
        cx = np.round((u - (row % 2)) / 2) * 2 + (row % 2)
        d = np.sqrt((u - cx) ** 2 + (v - row / 2) ** 2)
        put = (d < 1) & ~done
        out[put] = d[put]; done |= put
    ring = np.minimum(np.minimum(np.abs(out - 0.95), np.abs(out - 0.65)), np.abs(out - 0.35))
    fade = step(-1.6, 1.4, -L)
    return mix(mix(solid("#122A6B"), solid("#1E5FA8"), fade), solid("#EAF3FA"), (1 - step(0.05, 0.09, ring)) * (0.25 + 0.75 * fade)), 0.2, 0.86

def kintsugi():
    d1, d2 = cells(0.42, 12)
    wob = (noise(W * 9 + 5, L * 9 + 9, H * 9 + 4, 9) - 0.5) * 0.03
    vein = 1 - step(0.016, 0.028, d2 - d1 + wob)
    return mix(solid("#E9E6DF"), solid("#D09A2C"), vein), vein * 0.95, 0.92 - 0.1 * vein

def vapor():
    t = np.clip((L + 2.4) / 4.8 + V * 0.12, 0, 1)
    c = mix(solid("#19D3E6"), solid("#7A4BF0"), step(0.1, 0.55, t)); c = mix(c, solid("#FF3FA4"), step(0.55, 0.95, t))
    return mix(c, solid("#0E0B24"), step(0.4, 0.6, red)), 0.6, 0.93

def ronin():
    brushed = 0.92 + 0.08 * noise(W * 60, L * 1.5 + 9, H * 60, 2)
    c = solid("#A9ADB2") * brushed[..., None]
    c = mix(c, solid("#5C6066"), step(0.4, 0.6, red))
    return mix(c, solid("#C4161C"), (1 - step(0.10, 0.108, np.abs(W + 0.28))) * (1 - side)), 0.95, 0.62


# name: function, clear coat, colour of the red lights, colour of the blue lights
SKINS = {
    "Akatsuki": (akatsuki, 0.6, "#FF5A1E", "#FFB24A"), "Wangan": (wangan, 0.8, "#FF2A2A", "#5AB8FF"),
    "Kitsune": (kitsune, 0.6, "#FF7A1E", "#FFD08A"), "Sakura": (sakura, 0.6, "#FF5C9A", "#FFC2DC"),
    "Matcha": (matcha, 0.0, "#FF3A2A", "#B8F07A"), "Koi": (koi, 0.8, "#FF4A1A", "#6AD8FF"),
    "Raijin": (raijin, 0.6, "#FFC21A", "#FFF0A0"), "Oni": (oni, 0.0, "#FF1020", "#FF4A3A"),
    "Seigaiha": (seigaiha, 0.7, "#FF3030", "#7AC8FF"), "Kintsugi": (kintsugi, 0.9, "#FFB030", "#FFD890"),
    "Vapor": (vapor, 0.8, "#FF3FC0", "#30E8FF"), "Ronin": (ronin, 0.2, "#FF2020", "#E8F4FF"),
}


def make(name):
    fn, coat, lampA, lampB = SKINS[name]
    c, metal, smooth = fn()
    out = rgb * (1 - paint[..., None]) + c * (np.clip(shade, 0, 1.05) * paint)[..., None]
    m = mask[..., :3].copy()
    m[..., 0] = m[..., 0] * (1 - paint) + metal * paint
    a = mask[..., 3] * (1 - paint) + smooth * paint
    isRed = step(0.2, 0.5, gl[..., 0] - gl[..., 2]); isBlue = step(0.2, 0.5, gl[..., 2] - gl[..., 0])
    e = gl * (1 - isRed - isBlue)[..., None] + hexc(lampA) * (gl.max(-1) * isRed)[..., None] + hexc(lampB) * (gl.max(-1) * isBlue)[..., None]
    f = os.path.join(OUT, name)
    save(f + "_Base.png", out); save(f + "_Mask.png", m, a); save(f + "_Emissive.png", e)
    print("MADE", name)


def stage():
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples = 48; s.cycles.use_denoising = True
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        pr.compute_device_type = "OPTIX"; pr.get_devices()
        for d in pr.devices: d.use = True
        s.cycles.device = "GPU"
    except Exception as x: print("CPU render", x)
    s.render.resolution_x, s.render.resolution_y = 1200, 700
    s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"
    for o in list(s.objects):
        if o.name != "Car": bpy.data.objects.remove(o)
    w = bpy.data.worlds.new("Studio"); s.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.030, 0.034, 0.045, 1)
    def mat(name, col, rough, emit=0):
        m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = rough
        return m
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -0.95)); bpy.context.object.data.materials.append(mat("Floor", (0.02, 0.022, 0.03), 0.22))
    for loc, size, power in (((0, 0, 4.5), (3, 7), 170), ((5, 3, 2.2), (2, 5), 110), ((-5, 2, 2.2), (2, 5), 110), ((0, -6.5, 2.4), (5, 1.5), 120), ((0, 6.5, 2.4), (5, 1.5), 120)):
        d = bpy.data.lights.new("Soft", "AREA"); d.shape = "RECTANGLE"; d.size, d.size_y = size; d.energy = power
        o = bpy.data.objects.new("Soft", d); s.collection.objects.link(o); o.location = loc
        o.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    cd = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cd); s.collection.objects.link(cam); s.camera = cam; cd.lens = 58
    m = bpy.data.materials.new("Skin"); m.use_nodes = True
    t, b = m.node_tree, m.node_tree.nodes["Principled BSDF"]
    tex = {}
    for k in ("Base", "Mask", "Emissive", "Normal"):
        tex[k] = t.nodes.new("ShaderNodeTexImage")
    sep = t.nodes.new("ShaderNodeSeparateColor"); inv = t.nodes.new("ShaderNodeInvert"); nm = t.nodes.new("ShaderNodeNormalMap")
    t.links.new(tex["Base"].outputs[0], b.inputs["Base Color"]); t.links.new(tex["Mask"].outputs[0], sep.inputs[0])
    t.links.new(sep.outputs[0], b.inputs["Metallic"]); t.links.new(tex["Mask"].outputs[1], inv.inputs[1]); t.links.new(inv.outputs[0], b.inputs["Roughness"])
    t.links.new(tex["Normal"].outputs[0], nm.inputs[1]); t.links.new(nm.outputs[0], b.inputs["Normal"])
    t.links.new(tex["Emissive"].outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 5
    bpy.data.objects["Car"].data.materials[0] = m
    return s, cam, tex, b


def shoot(kit, name, files, coat):
    s, cam, tex, b = kit
    for k in tex:
        im = bpy.data.images.load(files + k + ".png" if k != "Normal" else CAR + "Normal.png")
        if k in ("Mask", "Normal"): im.colorspace_settings.name = "Non-Color"
        if k == "Mask": im.alpha_mode = "CHANNEL_PACKED"
        tex[k].image = im
    b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = 0.05
    for view, loc in (("front", (4.7, 6.5 * NOSE, 2.2)), ("rear", (3.7, -7.2 * NOSE, 2.7))):
        cam.location = loc
        cam.rotation_euler = (Vector((0, 0, -0.12)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = os.path.join(OUT, "view_%s_%s.png" % (name, view))
        bpy.ops.render.render(write_still=True)
    if HERO:
        s.render.resolution_x, s.render.resolution_y = 1920, 1080
        cam.location = (4.9, 6.6 * NOSE, 1.5); cam.data.lens = 52; cam.data.shift_x = -0.13
        cam.rotation_euler = (Vector((0, 0, -0.25)) - cam.location).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = os.path.join(OUT, "view_%s_hero.png" % name)
        bpy.ops.render.render(write_still=True)
    print("SHOT", name)


names = ONLY or list(SKINS)
print("NOSE", NOSE)
for n in names:
    if n in SKINS: make(n)
if RENDER:
    kit = stage()
    if not ONLY: shoot(kit, "Original", CAR, 0.6)
    for n in names: shoot(kit, n, os.path.join(OUT, n + "_"), SKINS[n][1])

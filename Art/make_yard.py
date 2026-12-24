"""The grounds of Warehouse Nine: vehicles, workers (posed frame by frame), containers, cranes and docks.
Run: blender -b --factory-startup --python Art/make_yard.py -- <preview.png>
Writes Yard.fbx and textures to Assets/Resources/Scenery. Uses the helpers of make_scenery.py. Everything faces -Y, which is forward in Unity."""
import os, sys
text = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "make_scenery.py"), encoding="utf-8").read()
part = lambda a, b: text[text.index(a):text.index(b)]
exec(part("import bpy", "# ---- Pictures")); exec(part("def bring", "def material") if "def bring" not in globals() else "")
exec(part("def box(", "MB, MO, MS"))
made = []
N = 512; yy, xx = np.mgrid[0:N, 0:N] / N

# ---- Textures
save("Asphalt", opaque(load("asphalt"))); normal("Asphalt_Normal", load("asphalt"), 3)
wave = np.clip(np.abs(((xx * 16) % 1) - 0.5) * 4 - 0.5, 0, 1)  # corrugated steel: the shade and the bumps
grime = 0.93 + 0.07 * np.random.RandomState(4).rand(N, N); rust = smooth(0.10, 0.0, yy)
w = (0.62 + 0.38 * wave) * grime
save("Steel", np.dstack([w * (1 - 0.25 * rust), w * (1 - 0.45 * rust), w * (1 - 0.55 * rust), np.ones_like(w)])); normal("Steel_Normal", np.dstack([wave] * 3), 2.2)
slat = np.clip(np.abs(((yy * 24) % 1) - 0.5) * 5 - 0.4, 0, 1); save("Shutter", np.dstack([0.7 + 0.3 * slat] * 3 + [np.ones_like(slat)]))

# ---- Vehicles and loads from Higgsfield
for name, size, faces, bright in (("truck", 16.5, 3200, 1.25), ("van", 4.6, 1800, 1.2), ("stacker", 13.5, 4200, 1.25), ("pallet", 2.6, 1500, 1.2)):
    ob, tex = bring(name, size, 1, faces); t = opaque(tex); t[..., :3] *= bright; n2 = name.capitalize(); save(n2, t)
    ob.data.materials.clear(); ob.data.materials.append(material(n2, n2)); ob.name = n2; made.append(ob)

# ---- Workers. One standing model each; every frame bends it at the shoulders, elbows, hips and knees.
TALL = 1.85
def rx(a): c, s = math.cos(a), math.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def ry(a): c, s = math.cos(a), math.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
R = math.radians
def about(p, m, o, w): return p + w[:, None] * ((p - o) @ m.T + o - p)
class Worker:
    def __init__(self, name):
        self.ob, tex = bring(name, 1, 1, 1500); t = opaque(tex); t[..., :3] *= 1.25; self.mat = "Worker" + name[-1].upper(); save(self.mat, t); self.m = material(self.mat, self.mat)
        self.p = np.array([v.co[:] for v in self.ob.data.vertices]); self.p[:, 2] -= 0.5
        x, y, z = self.p.T; side = np.abs(x)
        S, H = np.array([0.105, 0.285]), np.array([0.295, -0.04]); d = (H - S) / np.linalg.norm(H - S); q = np.stack([side, z], 1) - S
        self.t = q @ d / np.linalg.norm(H - S); off = np.abs(q @ np.array([-d[1], d[0]]))
        self.arm = smooth(-0.05, 0.22, self.t) * (off < 0.095) * (side > 0.085); self.fore = smooth(0.46, 0.58, self.t) * self.arm
        self.leg = smooth(0.03, -0.06, z) * (1 - self.arm); self.shin = smooth(-0.21, -0.28, z) * self.leg; self.right = smooth(-0.012, 0.012, x)
    def pose(self, legs=((0, 0), (0, 0)), arms=((0, 10, 0), (0, 10, 0)), drop=0.0, lean=0.0):
        """legs: (thigh forward, knee) and arms: (forward, elbow, sideways) in degrees, for x < 0 then x > 0."""
        p = self.p.copy()
        for k, sx in enumerate((-1, 1)):
            on = self.right if sx > 0 else 1 - self.right
            fwd, bend, out = arms[k]; sh, el = np.array([sx * 0.105, 0, 0.285]), np.array([sx * 0.105, 0, 0.285 - 0.185])
            p = about(p, ry(sx * R(30)), sh, self.arm * on)  # from the A-pose to hanging
            p = about(p, rx(-R(bend)), el, self.fore * on); p = about(p, ry(-sx * R(out)) @ rx(-R(fwd)), sh, self.arm * on)
            up, knee = legs[k]; hip, kn = np.array([sx * 0.05, 0, -0.02]), np.array([sx * 0.05, 0, -0.245])
            p = about(p, rx(R(knee)), kn, self.shin * on); p = about(p, rx(-R(up)), hip, self.leg * on)
        if lean: p = about(p, rx(R(lean)), np.array([0, 0, -0.02]), 1 - self.leg)
        p[:, 2] += 0.5 - drop
        return p * TALL
    def frame(self, name, p, extra=None):
        me = self.ob.data.copy(); me.name = name; ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        for v, c in zip(me.vertices, p): v.co = Vector(c)
        me.materials.clear(); me.materials.append(self.m)
        if extra:
            mat, boxes = extra; me.materials.append(mat); bm = bmesh.new(); bm.from_mesh(me); uv = bm.loops.layers.uv.active
            for b in boxes: box(bm, uv, *b, 1)
            bm.to_mesh(me); bm.free()
        me.update(); made.append(ob)
def stride(u, reach=30):
    s = math.sin(u); return ((reach * s, 12 + 38 * max(0, math.cos(u))), (-reach * s, 12 + 38 * max(0, -math.cos(u))))
card, wand, board = flat("Boxes", (0.5, 0.36, 0.2, 1), None), flat("Wand", (1, 0.3, 0.1, 1)), flat("HallBeam", (0.2, 0.2, 0.22, 1))
A, B = Worker("worker_a"), Worker("worker_b")
for i in range(8):
    u = i * math.pi / 4; s = math.sin(u); low = 0.012 * abs(s)
    for w, L in ((A, "A"), (B, "B")): w.frame("Walk%s%d" % (L, i), w.pose(stride(u), ((-24 * s, 18, 0), (24 * s, 18, 0)), low))
    A.frame("Push%d" % i, A.pose(stride(u, 24), ((48, 22, 0), (48, 22, 0)), 0.015, 9))
    B.frame("Carry%d" % i, B.pose(stride(u, 24), ((22, 72, 0), (22, 72, 0)), low), (card, [(-0.3, 0.3, -0.72, -0.26, 0.9, 1.3)]))
for i in range(6):
    k = i / 5; e = k * k * (3 - 2 * k)  # lifting a box from the floor to the chest
    p = A.pose(((78 * (1 - e), 100 * (1 - e)),) * 2, ((58 - 36 * e, 10 + 62 * e, 0),) * 2, 0.17 * (1 - e), 28 * (1 - e)); z = 0.1 + 0.82 * e
    A.frame("Lift%d" % i, p, (card, [(-0.3, 0.3, -0.86 + 0.1 * e, -0.38 + 0.08 * e, z, z + 0.4)]))
    a = 62 + 74 * e; p = B.pose(arms=((0, 0, a), (0, 0, a)))  # waving a driver in with two lit wands
    hands = [p[(B.arm > 0.9) & (B.t > 0.9) & (np.sign(B.p[:, 0]) == sx)].mean(0) for sx in (-1, 1)]
    B.frame("Wave%d" % i, p, (wand, [(h[0] - .035, h[0] + .035, h[1] - .035, h[1] + .035, h[2], h[2] + .62) for h in hands]))
B.frame("Note0", B.pose(arms=((25, 80, 0), (20, 88, 0))), (board, [(-0.16, 0.16, -0.56, -0.53, 1.02, 1.4)]))
A.frame("Note1", A.pose(arms=((25, 80, 0), (120, 20, 0))), (board, [(-0.2, 0.1, -0.5, -0.47, 1.02, 1.38)]))
for w in (A, B): bpy.data.objects.remove(w.ob)

# ---- Containers: 12.2 m long along Y, stacked
def piece(): bm = bmesh.new(); return bm, bm.loops.layers.uv.new("UVMap")
COL = {"SteelRed": (.45, .07, .05), "SteelBlue": (.04, .16, .36), "SteelGreen": (.05, .25, .16), "SteelWhite": (.72, .72, .69), "SteelOrange": (.7, .25, .04), "SteelTeal": (.03, .33, .36)}
STEEL = [flat(n, (*c, 1), "Steel") for n, c in COL.items()]; DARK, YEL, HAZ, LAMP = flat("RackPost", (.08, .15, .3, 1)), flat("CraneYellow", (.85, .5, .03, 1)), flat("Hazard", (1, 1, 1, 1), "Hazard"), flat("HallLamp", (1, .95, .8, 1))
DEEP, WALL, SHUT, BEAM = len(STEEL), flat("HallWall", (.5, .52, .54, 1)), flat("Shutter", (.6, .62, .64, 1), "Shutter"), flat("HallBeam", (.2, .2, .22, 1))
def container(bm, uv, x, y, z, mat):
    box(bm, uv, x - 1.2, x + 1.2, y - 6.05, y + 6.05, z + .06, z + 2.54, mat, scale=2.55, skip=("-z",))
    for sx in (-1, 1):
        for sy in (-1, 1): box(bm, uv, x + sx * 1.2 - .06, x + sx * 1.2 + .06, y + sy * 6.05 - .06, y + sy * 6.05 + .06, z, z + 2.6, DEEP, skip=("-z", "+z"))
for k, (seed, rows, high) in enumerate(((2, 3, 5), (5, 3, 4), (9, 2, 6), (14, 4, 3))):
    r = random.Random(seed); bm, uv = piece()
    for row in range(rows):
        for lv in range(max(1, high - r.choice((0, 0, 1, 2)))): container(bm, uv, (row - (rows - 1) / 2) * 2.62, r.uniform(-.12, .12), lv * 2.62, r.randrange(len(STEEL)))
    finish("Stack" + "ABCD"[k], bm, STEEL + [DARK])
bm, uv = piece(); container(bm, uv, 0, 0, 0, 4); finish("Container", bm, STEEL + [DARK])

# ---- Cranes. The trolley and the load are pieces of their own, so they can move.
def gantry(name, half, top, leg, mats):
    bm, uv = piece()
    for x in (-half, half):
        for y in (-leg, leg): box(bm, uv, x - .8, x + .8, y - .8, y + .8, -3, 7, 1, scale=4); box(bm, uv, x - .8, x + .8, y - .8, y + .8, 7, top, 0)
        box(bm, uv, x - .6, x + .6, -leg - 1, leg + 1, top - 1.5, top, 0); box(bm, uv, x - 1.3, x + 1.3, -leg - 2.5, leg + 2.5, -1, 1.2, 1, scale=4)
        for y in (-leg - 2, leg + 2): box(bm, uv, x - .3, x + .3, y - .3, y + .3, top - 1, top - .4, 3)
    for y in (-leg + 1, leg - 1): box(bm, uv, -half - 4, half + 4, y - .7, y + .7, top, top + 3.4, 0)
    finish(name, bm, mats)
gantry("Gantry", 38.5, 33, 4, [YEL, HAZ, DARK, LAMP]); gantry("YardCrane", 40, 27, 7, [STEEL[0], HAZ, DARK, LAMP])
bm, uv = piece(); box(bm, uv, -3.4, 3.4, -3.6, 3.6, 0, 2.4, 0); box(bm, uv, -5.6, -3.4, -1.2, 1.2, -2.4, .6, 1)
for x in (-1.4, 1.4): box(bm, uv, x - .1, x + .1, -.1, .1, -9, 0, 0)
box(bm, uv, -1.3, 1.3, -6, 6, -9.8, -9, 2, scale=4); container(bm, uv, 0, 0, -12.4, 3); box(bm, uv, -.4, .4, -3.7, -3.6, .4, 1.4, 4); finish("Trolley", bm, [DARK, WALL, HAZ, STEEL[3], LAMP, DARK, DARK])
bm, uv = piece()  # ship-to-shore crane: 74 m of boom, 70 m high
for x in (-11, 11):
    for y in (-13, 13): box(bm, uv, x - 1.1, x + 1.1, y - 1.1, y + 1.1, -4, 44, 0)
    for z in (13, 43): box(bm, uv, x - .8, x + .8, -13, 13, z - 1, z + 1, 0)
for y in (-13, 13): box(bm, uv, -11, 11, y - .8, y + .8, 42, 44.4, 0); box(bm, uv, -12.5, 12.5, y - 1.5, y + 1.5, -1, 1.4, 1, scale=4)
for x in (-3.4, 3.4): box(bm, uv, x - .8, x + .8, -52, 24, 44.4, 47.4, 0); box(bm, uv, x - .6, x + .6, 6, 7.4, 47.4, 70, 0)
box(bm, uv, -4, 4, 5.8, 7.6, 69, 71, 0); box(bm, uv, -5, 5, 12, 23, 47.4, 53, 2)
for y in (-50, -30, -10, 22): box(bm, uv, -4, 4, y - .5, y + .5, 45, 46.4, 0); box(bm, uv, -4.4, -4, y - .5, y + .5, 43.6, 44.4, 3)
for y0, z0 in ((-48, 47), (-24, 47), (22, 53)):  # stays
    n = 14
    for i in range(n): a, b = i / n, (i + 1) / n; ya, yb = y0 + (6.7 - y0) * a, y0 + (6.7 - y0) * b; za = z0 + (70 - z0) * a; zb = z0 + (70 - z0) * b; box(bm, uv, -.18, .18, min(ya, yb), max(ya, yb), za, zb + .3, 0)
finish("PortCrane", bm, [STEEL[4], HAZ, WALL, LAMP])

# ---- Buildings and small things
bm, uv = piece()  # 24 m of loading dock along Y, facing +X: three shutters, one open and lit
box(bm, uv, -1, 0, -12, 12, -4, 16, 0, scale=6)
for i, y in enumerate((-8, 0, 8)):
    box(bm, uv, 0, .15, y - 2.2, y + 2.2, 1.2, 6.2, 2 if i == 1 else 1, scale=3)
    for s in (-1, 1): box(bm, uv, 0, .7, y + s * 2.6 - .4, y + s * 2.6 + .4, .2, 6.6, 3)
    box(bm, uv, 0, .9, y - 3, y + 3, 6.4, 7.2, 3); box(bm, uv, 0, 1.2, y - 2.4, y + 2.4, .1, 1.2, 4, scale=3); box(bm, uv, .1, .9, y - .5, y + .5, 8.2, 8.6, 2)
box(bm, uv, 0, 3.2, -12, 12, 9.4, 9.9, 3); finish("Dock", bm, [WALL, SHUT, LAMP, BEAM, HAZ])
bm, uv = piece()  # flood-light mast
box(bm, uv, -.35, .35, -.35, .35, -3, 30, 0); box(bm, uv, -2.6, 2.6, -.3, .3, 29.4, 30, 0)
for x in (-2, -.7, .7, 2): box(bm, uv, x - .5, x + .5, -.9, -.3, 30, 31, 1); box(bm, uv, x - .5, x + .5, .3, .9, 30, 31, 1)
finish("Flood", bm, [BEAM, LAMP])
r = random.Random(7); bm, uv = piece()  # an open shelf, chest high to 9 m, for the front of a deep bay
for y in (-12, -6, 0, 6, 12):
    for x in (-1.2, 1.2): box(bm, uv, x - .12, x + .12, y - .12, y + .12, 0, 9.5, 2, skip=("-z",))
for z in (.2, 3.2, 6.2):
    for x in (-1.2, 1.2): box(bm, uv, x - .09, x + .09, -12, 12, z - .25, z, 1, skip=("-y", "+y"))
    y = -11.7
    while y < 10.5:
        w = r.uniform(1, 2.3)
        if r.random() > .3: box(bm, uv, -1.1, 1.1, y, y + w - .1, z, z + r.uniform(.8, 2.4), 0, r.randrange(4), skip=("-z",))
        y += w
finish("RackLow", bm, [flat("Boxes", (1, 1, 1, 1), "Boxes"), flat("RackBeam", (.8, .25, .03, 1)), DARK])
bm, uv = piece()  # conveyor belt, 24 m along Y
box(bm, uv, -.9, .9, -12, 12, 1.05, 1.2, 1); 
for x in (-1, 1): box(bm, uv, x - .1, x + .1, -12, 12, .9, 1.45, 0)
for y in range(-11, 12, 3): box(bm, uv, -1, -.8, y - .1, y + .1, 0, 1, 2); box(bm, uv, .8, 1, y - .1, y + .1, 0, 1, 2)
finish("Belt", bm, [YEL, BEAM, DARK])
for k in range(4): bm, uv = piece(); box(bm, uv, -.55, .55, -.6 - .1 * k, .6, 0, .7 + .15 * k, 0, k); finish("Parcel%d" % k, bm, [bpy.data.materials["Boxes"]])
bm, uv = piece()  # raised office with lit windows and a walkway, 24 m along Y, facing +X
box(bm, uv, -7, 0, -12, 12, 8, 14, 0, scale=6); box(bm, uv, 0, 3, -12, 12, 7.6, 8, 1)
for y in range(-10, 11, 4): box(bm, uv, 0, .1, y - 1.6, y + 1.6, 9.4, 12.6, 2)
for y in (-11.5, 0, 11.5):
    for x in (-6.5, 2.6): box(bm, uv, x - .25, x + .25, y - .25, y + .25, -2, 7.6, 3)
for z in (8.6, 9.2): box(bm, uv, 2.85, 2.95, -12, 12, z - .05, z + .05, 3)
for y in range(-12, 13, 2): box(bm, uv, 2.85, 2.95, y - .05, y + .05, 8, 9.2, 3)
finish("Office", bm, [WALL, BEAM, LAMP, YEL])
bm, uv = piece()  # 12 m of fence
for y in (-6, -2, 2, 6): box(bm, uv, -.08, .08, y - .08, y + .08, -2, 3, 0)
for z in (.6, 1.4, 2.2, 3): box(bm, uv, -.05, .05, -6, 6, z - .05, z + .05, 0)
finish("Fence", bm, [BEAM])
bm, uv = piece()
box(bm, uv, -.4, .4, -.4, .4, 0, .08, 1); box(bm, uv, -.22, .22, -.22, .22, .08, .9, 0); finish("Cone", bm, [STEEL[4], BEAM])

bpy.ops.object.select_all(action="DESELECT")
for o in made: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Yard.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", use_tspace=False, bake_anim=False, path_mode="STRIP")
print("YARD", [(o.name, len(o.data.polygons), [round(d, 1) for d in o.dimensions]) for o in made])

# ---- A look at everything: workers in front, the rest behind
people = [o for o in made if o.name[:4] in ("Walk", "Push", "Carr", "Lift", "Wave", "Note")]; rest = [o for o in made if o not in people]
sc = bpy.context.scene; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 2000
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sc.collection.objects.link(sun); sun.data.energy = 3; sun.rotation_euler = (0.7, 0.3, 0)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.65, 0.7, 1)
sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 1440, 810; sc.view_settings.view_transform = "Standard"
for i, o in enumerate(people): o.location = ((i % 16) * 1.5 - 11, (i // 16) * 4, 0); o.rotation_euler = (0, 0, 0.7)
for o in rest: o.hide_render = True
cam.location = (0, -19, 9); cam.rotation_euler = (math.radians(66), 0, 0); sc.render.filepath = PREVIEW.replace(".png", "_people.png"); bpy.ops.render.render(write_still=True)
for o in people: o.hide_render = True
for i, o in enumerate(rest): o.hide_render = False; o.location = ((i % 8) * 32 - 112, (i // 8) * 95 if i // 8 < 9 else 0, 0); o.rotation_euler = (0, 0, 0.9)
cam.location = (0, -150, 95); cam.rotation_euler = (math.radians(66), 0, 0); sc.render.filepath = PREVIEW; bpy.ops.render.render(write_still=True)

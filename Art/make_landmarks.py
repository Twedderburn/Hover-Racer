"""The landmarks beside the tracks: one big thing per place, so that you know where you are on the lap.
Run: blender -b --factory-startup --python Art/make_landmarks.py -- <folder for previews>
Writes Landmarks.fbx and its textures to Assets/Resources/Scenery. Metres. Everything faces -Y, which is forward in Unity: that side looks at the road."""
import bpy, math, os, random, sys
import numpy as np
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, "..", "Assets", "Resources", "Scenery"); PRE = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; R = random.Random(7); pi = math.pi

# ---- Building blocks
COL = dict(Torii=(.62, .09, .035), LmRoof=(.10, .12, .13), LmPlaster=(.85, .83, .78), LmStone=(.45, .43, .39), LmGold=(.8, .5, .12), PoleWood=(.12, .08, .05), LmHull=(.03, .032, .036), LmRust=(.36, .07, .05),
           BaseConcrete=(.5, .5, .48), CraneYellow=(.8, .43, .02), BaseDome=(.8, .8, .77), SteelOrange=(.8, .32, .06), HallBeam=(.22, .23, .24), LmArmy=(.20, .22, .12), LmTrack=(.05, .05, .05), LmJet=(.42, .45, .48),
           LmGlass=(.02, .03, .04), LmCargo=(.40, .43, .43), LmDome=(1, .72, .42), LmGreen=(.06, .22, .12), LmBamboo=(.25, .40, .10), LmLeaf=(.2, .4, .1), LineWhite=(.75, .75, .72))
def mat(n):
    m = bpy.data.materials.get(n)
    if not m:
        m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*COL.get(n, (.5, .5, .5)), 1); b.inputs["Roughness"].default_value = .5
    return m

class Kit:
    def __init__(s, name): s.name, s.v, s.f, s.m, s.s, s.uv, s.slots = name, [], [], [], [], [], []
    def add(s, vs, fs, m, smooth=False, M=None, uv=None):
        o = len(s.v); s.v += [tuple(M @ Vector(p)) if M else tuple(p) for p in vs]
        if m not in s.slots: s.slots.append(m)
        for i, f in enumerate(fs): s.f.append([o + k for k in f]); s.m.append(s.slots.index(m)); s.s.append(smooth); s.uv.append(uv[i] if uv else None)
    def box(s, c, size, m, M=None, taper=1.0):
        x, y, z = [q / 2 for q in size]; t = taper; c = Vector(c)
        v = [c + Vector(p) for p in ((-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-x * t, -y * t, z), (x * t, -y * t, z), (x * t, y * t, z), (-x * t, y * t, z))]
        s.add(v, [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m, False, M)
    def tube(s, a, b, r0, m, r1=None, n=8, caps=True):
        a, b = Vector(a), Vector(b); r1 = r0 if r1 is None else r1; q = (b - a).to_track_quat("Z", "Y").to_matrix()
        v = [p + q @ Vector((math.cos(2 * pi * i / n) * r, math.sin(2 * pi * i / n) * r, 0)) for p, r in ((a, r0), (b, r1)) for i in range(n)]
        s.add(v, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], m, n > 5)
        if caps: s.add(v, [tuple(range(n))[::-1], tuple(range(n, 2 * n))], m)
    def rings(s, rs, m, caps=True, smooth=True, closed=True):
        """Skin over a row of rings with the same number of points. m may be a function of the middle of a face."""
        n = len(rs[0]); v = [Vector(p) for r in rs for p in r]; parts = {}
        for k in range(len(rs) - 1):
            for i in range(n if closed else n - 1):
                f = (k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i); mid = sum((v[q] for q in f), Vector()) / 4
                parts.setdefault(m(mid) if callable(m) else m, []).append(f)
        for name, fs in parts.items(): s.add(v, fs, name, smooth)
        if caps:
            for r, turn in ((rs[0], True), (rs[-1], False)): mid = sum((Vector(p) for p in r), Vector()) / n; s.add(r, [tuple(range(n))[::-1] if turn else tuple(range(n))], m(mid) if callable(m) else m)
    def drum(s, c, prof, m, n=32, caps=True):
        s.rings([[(c[0] + math.cos(2 * pi * i / n) * r, c[1] + math.sin(2 * pi * i / n) * r, c[2] + z) for i in range(n)] for r, z in prof], m, caps)
    def ball(s, c, r, m, n=12, scale=(1, 1, 1)):
        s.rings([[(c[0] + math.cos(2 * pi * i / n) * math.cos(e) * r * scale[0], c[1] + math.sin(2 * pi * i / n) * math.cos(e) * r * scale[1], c[2] + math.sin(e) * r * scale[2]) for i in range(n)] for e in [(-.499 + k / (n // 2)) * pi if k < n // 2 else .499 * pi for k in range(n // 2 + 1)]], m, False)
    def roof(s, c, a, b, a2, b2, h, lift, m="LmRoof", under="PoleWood", N=10, V=5):
        """A Japanese roof: hollow slopes and corners that turn up. a, b: half the eaves; a2, b2: half the top."""
        for out, along, ha, hb, ta, tb in ((Vector((0, -1, 0)), Vector((1, 0, 0)), a, b, a2, b2), (Vector((1, 0, 0)), Vector((0, 1, 0)), b, a, b2, a2), (Vector((0, 1, 0)), Vector((-1, 0, 0)), a, b, a2, b2), (Vector((-1, 0, 0)), Vector((0, -1, 0)), b, a, b2, a2)):
            for down, mm in ((0, m), (.55, under)):
                vs, uv = [], []
                for j in range(V + 1):
                    t = j / V
                    for i in range(N + 1):
                        u = i / N * 2 - 1; w = ha + (ta - ha) * t; d = hb + (tb - hb) * t
                        vs.append(Vector(c) + along * (u * w) + out * d + Vector((0, 0, h * t ** 1.45 + lift * abs(u) ** 3.5 * (1 - t) ** 2 - down * (1 - t * .8)))); uv.append((u * w / 2.6, t * math.hypot(hb - tb, h) / 2.6))
                fs = [(j * (N + 1) + i, j * (N + 1) + i + 1, (j + 1) * (N + 1) + i + 1, (j + 1) * (N + 1) + i) for j in range(V) for i in range(N)]
                if down: fs = [f[::-1] for f in fs]
                s.add(vs, fs, mm, not down, uv=[[uv[k] for k in f] for f in fs])
                if not down: top = vs
                else: e = N + 1; s.add(top[:e] + vs[:e], [(i + e, i + 1 + e, i + 1, i) for i in range(N)], "LmPlaster" if m == "LmRoof" else under)
            for i in (0,): # the ridge down the corner
                for j in range(V): s.tube(top[j * (N + 1)], top[(j + 1) * (N + 1)], .28, m, n=5, caps=False)
    def gable(s, c, wide, high, deep, front):
        """A small pointed roof on a slope."""
        q = Matrix.Translation(c) @ Matrix.Rotation(front, 4, "Z"); w = wide / 2
        s.add([(-w * .86, -deep, 0), (w * .86, -deep, 0), (0, -deep, high * .86)], [(0, 1, 2)], "LmPlaster", M=q)
        for d in (-1, 1):
            f = [(d * w * 1.1, -deep - .7, -.4), (0, -deep - .7, high + .2), (0, deep, high + .2), (d * w * 1.1, deep, -.4)]; g = [(0, 1, 2, 3)] if d < 0 else [(3, 2, 1, 0)]; u = [(0, 0), (0, 1.6), (deep / 1.5, 1.6), (deep / 1.5, 0)]
            s.add(f, [g[0][::-1]], "LmRoof", M=q, uv=[[u[k] for k in g[0][::-1]]]); s.add([(p[0], p[1], p[2] - .45) for p in f], g, "PoleWood", M=q)
            s.add([f[0], f[1], (f[1][0], f[1][1], f[1][2] - .7), (f[0][0], f[0][1], f[0][2] - .7)], [(0, 1, 2, 3)[::d]], "LmGold" if wide > 9 else "PoleWood", M=q)
    def done(s):
        me = bpy.data.meshes.new(s.name); me.from_pydata(s.v, [], s.f); lay = me.uv_layers.new(name="UVMap")
        for n in s.slots: me.materials.append(mat(n))
        for p in me.polygons:
            p.material_index = s.m[p.index]; p.use_smooth = s.s[p.index]; a = [abs(q) for q in p.normal]; k = a.index(max(a)); own = s.uv[p.index]
            t = 9.0 if s.slots[s.m[p.index]] == "LmStone" else 8.0
            for q, li in enumerate(p.loop_indices):
                c = me.vertices[me.loops[li].vertex_index].co; lay.data[li].uv = own[q] if own else (((c.y, c.z), (c.x, c.z), (c.x, c.y))[k][0] / t, ((c.y, c.z), (c.x, c.z), (c.x, c.y))[k][1] / t)
        ob = bpy.data.objects.new(s.name, me); sc.collection.objects.link(ob); return ob

# ---- Sakura Forest
def pagoda():
    k = Kit("Pagoda"); k.box((0, 0, .5), (22, 22, 5), "LmStone", taper=.93); z = 3.0
    for i in range(5):
        w, e, h = 6.6 - .55 * i, 12.2 - .85 * i, 5.0 - .2 * i
        k.box((0, 0, z + .25), (2 * w + 3.4, 2 * w + 3.4, .5), "Torii"); k.box((0, 0, z + h / 2), (2 * w - .5, 2 * w - .5, h), "LmPlaster")
        for q in range(4):
            M = Matrix.Rotation(q * pi / 2, 4, "Z")
            for x in (-1, -.36, .36, 1): k.box((x * w, -w, z + h / 2), (.75, .75, h), "Torii", M)
            for y in (.9, h - .5): k.box((0, -w, z + y), (2 * w, .5, .55), "Torii", M)
            k.box((0, -w + .1, z + h * .48), (w * .62, .5, h * .62), "PoleWood", M)
            for x in (-.68, .68): k.box((x * w, -w + .12, z + h * .5), (w * .36, .4, h * .42), "LmGreen", M)
            k.box((0, -w - 1.55, z + 1.5), (2 * w + 3.3, .2, .22), "Torii", M); k.box((0, -w - 1.55, z + 1.0), (2 * w + 3.3, .14, .14), "Torii", M)
            for x in range(-4, 5): k.box((x * (w + 1.5) / 4, -w - 1.55, z + 1.0), (.2, .2, 1.2), "Torii", M)
            for x in range(-5, 6): k.box((x * w / 5, -w - 1.7, z + h + .1), (.42, 3.6, .42), "Torii", M) # brackets under the eaves
        z += h; k.roof((0, 0, z), e, e, w * .80 if i < 4 else .5, w * .80 if i < 4 else .5, 2.6 if i < 4 else 4.6, 1.5); z += 2.2 if i < 4 else 4.6
    k.tube((0, 0, z - .5), (0, 0, z + 13), .28, "LmGold", .12); k.drum((0, 0, z - .4), [(1.5, 0), (1.5, .8), (.8, 1.3)], "LmGold", 12)
    for i in range(8): k.drum((0, 0, z + 2 + i * 1.05), [(1.5 - i * .1, 0), (1.5 - i * .1, .3)], "LmGold", 14)
    k.ball((0, 0, z + 13), .6, "LmGold"); return k

def castle():
    k = Kit("Castle")
    def base(c, a, b, h, flare):
        rs = [[(c[0] + sx * (a + flare * (1 - t) ** 2), c[1] + sy * (b + flare * (1 - t) ** 2), c[2] + h * t) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for t in [i / 6 for i in range(7)]]; k.rings(rs, "LmStone", True, False)
    def keep(c, floors, base_h):
        x, y, z = c; a, b = floors[0]; base((x, y, z - 8), a + 1, b + 1, base_h + 8, 9); z += base_h
        for i, (a, b) in enumerate(floors):
            last = i == len(floors) - 1; h = 6.0 - .45 * i
            k.box((x, y, z + h / 2), (2 * a, 2 * b, h), "LmPlaster"); k.box((x, y, z + .5), (2 * a + .3, 2 * b + .3, 1), "PoleWood")
            for q in range(4):
                w, d = (a, b) if q % 2 == 0 else (b, a); M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(q * pi / 2, 4, "Z")
                for n in range(int(w // 2.2)):
                    for sx in (-1, 1): k.box((sx * (1.4 + n * 2.9), -d, h * .52), (1.0, .3, h * .36), "LmGlass", M)
            z += h; na, nb = floors[i + 1] if not last else (a * .55, .4)
            k.roof((x, y, z), a + 3.0, b + 3.0, na - .1, nb - .1, 2.6 if not last else 5.2, 1.1)
            if not last and i % 2 == 0:
                for q in (0, 2): M = q * pi / 2; k.gable((x, y + (-1 if q == 0 else 1) * (b + .6), z + .5), a * .95, 4.6, 2.6, M)
            elif not last:
                for q in (1, 3): k.gable((x + (1 if q == 1 else -1) * (a + .6), y, z + .5), b * .95, 4.2, 2.6, q * pi / 2)
            z += 2.0 if not last else 5.2
        k.box((x, y, z), (floors[-1][0] * 1.2, .9, .9), "LmRoof")
        for sx in (-1, 1): k.tube((x + sx * floors[-1][0] * .55, y, z), (x + sx * floors[-1][0] * .68, y, z + 2.6), .55, "LmGold", .1, 6)
    keep((0, 0, 0), [(19, 15), (16, 12.5), (13, 10), (10, 7.6), (7, 5.2)], 13); keep((-36, 5, 0), [(9, 8), (7.2, 6.2), (5.2, 4.4)], 10); keep((34, 10, 0), [(9, 8), (7, 6), (5, 4.2)], 10)
    for x0, x1, y in ((-60, 60, -30), (-60, 60, 40)): # outer walls
        base(((x0 + x1) / 2, y, -8), (x1 - x0) / 2, 2, 13, 4); k.box(((x0 + x1) / 2, y, 6.6), (x1 - x0, 1.4, 3.4), "LmPlaster"); k.roof(((x0 + x1) / 2, y, 8.2), (x1 - x0) / 2 + .8, 1.9, (x1 - x0) / 2, .15, 1.4, 0, N=1, V=2)
    for x in (-60, 60): base((x, 5, -8), 2, 35, 13, 4); k.box((x, 5, 6.6), (1.4, 70, 3.4), "LmPlaster"); k.roof((x, 5, 8.2), 1.9, 36, .15, 35, 1.4, 0, N=1, V=2)
    return k

def bridge():
    k = Kit("RedBridge"); L, H = 46, 13; at = lambda t, y, up=0: Vector((t * L, y, 1.5 + H * (1 - t * t) + up)); N = 28
    for i in range(N):
        a, b = i / N * 2 - 1, (i + 1) / N * 2 - 1
        k.add([at(a, -5), at(b, -5), at(b, 5), at(a, 5), at(a, -5, -1.4), at(b, -5, -1.4), at(b, 5, -1.4), at(a, 5, -1.4)], [(0, 1, 2, 3)], "PoleWood"); k.add([at(a, -5), at(b, -5), at(b, 5), at(a, 5), at(a, -5, -1.4), at(b, -5, -1.4), at(b, 5, -1.4), at(a, 5, -1.4)], [(4, 5, 1, 0), (6, 7, 3, 2), (7, 6, 5, 4)], "Torii")
        for y in (-5, 5):
            for up, r in ((1.0, .16), (1.7, .16), (2.4, .26)): k.tube(at(a, y, up), at(b, y, up), r, "Torii", n=6, caps=False)
            if i % 2 == 0: p = at(a, y); k.tube(p, p + Vector((0, 0, 3.0)), .36, "Torii"); k.ball(p + Vector((0, 0, 3.4)), .5, "LmGold", 8)
    for y in (-5, 5): p = at(1, y); k.tube(p, p + Vector((0, 0, 3)), .36, "Torii"); k.ball(p + Vector((0, 0, 3.4)), .5, "LmGold", 8)
    for t in (-.62, -.3, .3, .62):
        for y in (-4, 4): k.tube(at(t, y * 1.15, -12 - H), at(t, y, -1), .75, "Torii", n=10)
        for d in (-4.5, -8): k.tube(at(t, -5.4, d), at(t, 5.4, d), .42, "Torii", n=6)
    for x in (-1, 1): k.box((x * (L + 5), 0, -3), (12, 15, 9), "LmStone", taper=.9)
    return k

def bamboo(name, seed):
    k = Kit(name); r = random.Random(seed)
    for i in range(9):
        x, y = r.uniform(-3.6, 3.6), r.uniform(-2.2, 2.2); h = r.uniform(15, 22); lean = r.uniform(1.0, 4.2); side = r.uniform(-1.3, 1.3); rad = r.uniform(.13, .21); at = lambda t: Vector((x + side * t ** 2, y - lean * t ** 2.4, -1 + h * t)); S = 9
        for j in range(S): k.tube(at(j / S), at((j + 1) / S), rad * (1 - .75 * j / S), "LmBamboo", rad * (1 - .75 * (j + 1) / S), 6, False)
        for j in range(3, 26): # leaf sprays
            t = r.uniform(.36, 1.03); p = at(t); w = r.uniform(1.7, 3.3); a = r.uniform(0, 2 * pi); u = Vector((math.cos(a), math.sin(a), r.uniform(-.35, .1))).normalized(); q = Vector((-math.sin(a) * .35, math.cos(a) * .35, 1)).normalized()
            k.add([p - q * w / 2, p + u * w - q * w / 2, p + u * w + q * w / 2, p + q * w / 2], [(0, 1, 2, 3)], "LmLeaf", uv=[[(0, 0), (1, 0), (1, 1), (0, 1)]])
    return k

# ---- Warehouse Nine
def submarine():
    k = Kit("Submarine"); L = 116; r = 6.4; zc = 11.5; n = 28
    prof = [(0, .02), (.008, .34), (.025, .62), (.05, .82), (.085, .95), (.13, 1), (.70, 1), (.78, .93), (.86, .74), (.93, .46), (.98, .2), (1, .12)]
    k.rings([[(-L / 2 + t * L, math.cos(2 * pi * i / n) * r * w, zc + math.sin(2 * pi * i / n) * r * w) for i in range(n)][::-1] for t, w in prof], lambda p: "LmRust" if p.z < zc - 1.4 else "LmHull")
    def sail(z, w): return [(-16 + math.cos(2 * pi * i / 16) * 7 * w + (1.6 if math.cos(2 * pi * i / 16) > .3 else 0), math.sin(2 * pi * i / 16) * 1.5 * w, z) for i in range(16)]
    k.rings([sail(zc + 5, 1.08), sail(zc + 7, 1), sail(zc + 14, .94)], "LmHull")
    for y in (-1, 1): k.box((-19, y * 4.6, zc + 11), (3.6, 7, .4), "LmHull"); k.box((50, y * 4.4, zc), (4, 7, .5), "LmHull")
    for z in (-1, 1): k.box((50, 0, zc + z * 4.6), (4.4, .6, 7.4), "LmHull" if z > 0 else "LmRust")
    for x, h in ((-18, 9), (-15.5, 6.5), (-13, 11)): k.tube((x, 0, zc + 13), (x, 0, zc + 13 + h), .22, "HallBeam")
    for i in range(7): a = 2 * pi * i / 7; k.box((0, 0, 1.9), (.35, 1.3, 3.6), "LmGold", Matrix.Translation((L / 2 + .8, 0, zc)) @ Matrix.Rotation(a, 4, "X") @ Matrix.Rotation(.5, 4, "Z"))
    for i in range(6): k.box((-L / 2 + 6 + i * .9, 0, zc - 3 + i * .8), (.3, 12.6 * (.5 + i * .02), .3), "LineWhite") if i == 9 else None
    for x in range(-44, 45, 8): k.box((x, 0, 1.6), (2.4, 7, 7.4), "PoleWood"); k.box((x, -7.5, 3), (1, 1, 10), "SteelOrange"); k.box((x, 7.5, 3), (1, 1, 10), "SteelOrange")
    for y in (-15, 15): k.box((0, y, -1), (128, 4, 7), "BaseConcrete"); [k.box((x, y, 3), (.18, .18, 1.4), "CraneYellow") for x in range(-62, 63, 4)]; k.box((0, y, 3.6), (126, .14, .14), "CraneYellow")
    for x in (22,): # a portal crane over the hull
        for y in (-15, 15):
            for d in (-6, 6): k.tube((x + d, y, 2), (x + d * .45, y, 34), .9, "CraneYellow", .7, 4)
            for z in (10, 20): k.tube((x - 4.6, y, z), (x + 4.6, y, z), .5, "CraneYellow", n=4)
        for d in (-2.8, 2.8): k.box((x + d, 0, 35.5), (1.6, 46, 3.4), "CraneYellow")
        k.box((x, -9, 38.4), (7, 7, 3.4), "SteelOrange"); k.tube((x, -4, 34), (x, -4, 22), .16, "LmHull"); k.box((x, -4, 21.6), (1.2, 1.2, 1.6), "SteelOrange"); k.box((x, -20, 32.4), (4, 4, 3), "LmGlass")
    return k

def fueltank():
    k = Kit("FuelTank"); r, h = 19, 21; k.drum((0, 0, -3), [(r + 1.5, 0), (r + 1.5, 3.6)], "BaseConcrete", 40); k.drum((0, 0, .5), [(r, 0), (r, h)], "BaseDome", 48); k.drum((0, 0, .5 + h), [(r + .2, 0), (r * .5, 2.4), (1, 3.4)], "BaseDome", 48)
    k.drum((0, 0, h * .72), [(r + .08, 0), (r + .08, 3)], "SteelOrange", 48, False)
    for z in (h * .3, h * .55, h + .2): k.drum((0, 0, z), [(r + .35, 0), (r + .35, .5)], "HallBeam", 48, False)
    for i in range(40): # stairs that wind round it, and a rail on the roof
        a = -pi * .92 + i / 40 * pi * .85; k.box((0, -r - 1, 0), (1.9, 2, .25), "CraneYellow", Matrix.Translation((0, 0, 1 + i * h / 40)) @ Matrix.Rotation(a + pi / 2, 4, "Z")); k.box((0, -r - 1.9, .7), (1.75, .12, 1.3), "CraneYellow", Matrix.Translation((0, 0, 1 + i * h / 40)) @ Matrix.Rotation(a + pi / 2, 4, "Z")) if i % 2 == 0 else None
    for z in (.7, 1.4): k.drum((0, 0, h + .5 + z), [(r + .1, 0), (r + .1, .14)], "CraneYellow", 40, False)
    for i in range(20): a = 2 * pi * i / 20; k.tube((math.cos(a) * r, math.sin(a) * r, h + .5), (math.cos(a) * r, math.sin(a) * r, h + 2), .1, "CraneYellow", n=4)
    for x in (-3, 3): k.tube((x, -r, 2), (x, -r - 7, 2), .7, "HallBeam"); k.tube((x, -r - 7, 2), (x, -r - 7, -2), .7, "HallBeam")
    k.tube((-26, -r - 7, 1.2), (26, -r - 7, 1.2), .6, "SteelOrange"); return k

def shelter():
    k = Kit("Shelter"); W, H, D = 23, 16, 44; N = 18
    arc = lambda w, h, y: [(-math.cos(pi * i / N) * w, y, math.sin(pi * i / N) ** .8 * h - 1) for i in range(N + 1)]
    def skin(a, b, m, flip): v = a + b; n = N + 1; fs = [(i, i + 1, n + i + 1, n + i) for i in range(N)]; k.add(v, [f[::-1] for f in fs] if flip else fs, m, True)
    skin(arc(W, H, -D / 2), arc(W, H, D / 2), "BaseConcrete", True); skin(arc(W - 2.4, H - 2.2, -D / 2), arc(W - 2.4, H - 2.2, D / 2 - 2), "HallBeam", False); skin(arc(W, H, -D / 2), arc(W - 2.4, H - 2.2, -D / 2), "BaseConcrete", False)
    k.add(arc(W, H, D / 2), [tuple(range(N + 1))[::-1]], "BaseConcrete"); k.add(arc(W - 2.4, H - 2.2, D / 2 - 2), [tuple(range(N + 1))], "HallBeam")
    for y in range(-20, 21, 8): a, b = arc(W + .8, H + .7, y - .9), arc(W + .8, H + .7, y + .9); skin(a, b, "BaseConcrete", True); skin(a, arc(W, H, y - .9), "BaseConcrete", False); skin(b, arc(W, H, y + .9), "BaseConcrete", True)
    for sx in (-1, 1):
        for i in range(3): k.box((sx * (W + 1.5 + i * 5), -D / 2 - 1.5 - i * .1, 5), (4.8, 1.6, 12.5), "LmArmy"); k.box((sx * (W + 1.5 + i * 5), -D / 2 - 2.4, 5), (.5, .4, 12), "HallBeam") # the open doors
        for x in (8, 14): k.box((sx * x, -D / 2 + 6 + x, H - 4.4 - (x > 9) * 2.6), (.5, 5, .3), "HallLamp")
    k.box((0, -D / 2 - .6, H + .3), (12, .6, 3.4), "LmArmy"); k.box((0, -4, -1.7), (2 * W, D + 24, 2), "BaseConcrete"); [k.box((0, y, -.66), (.5, 6, .06), "CraneYellow") for y in range(-34, 10, 9)]; return k

def jet():
    k = Kit("Jet"); n = 14; z = 2.7
    k.rings([[(math.cos(2 * pi * i / n) * a, y, z + dz + math.sin(2 * pi * i / n) * b) for i in range(n)][::-1] for y, a, b, dz in ((-10.5, .04, .04, -.1), (-9, .36, .34, 0), (-7, .75, .72, .1), (-4.5, 1.05, 1.0, .2), (-2, 1.7, .95, .1), (2, 1.9, .95, 0), (7, 1.7, .85, 0), (9.2, 1.35, .7, 0))][::-1], "LmJet")
    k.ball((0, -5.2, z + .95), 1, "LmGlass", 14, (.62, 2.3, .85))
    for s in (-1, 1):
        def plate(p, t, m="LmJet"): q = [Vector(a) for a in p]; o = Vector(t); c = len(q); k.add([a + o for a in q] + [a - o for a in q], [tuple(range(c))[::s], tuple(range(c, 2 * c))[::-s]] + [((i, i + c, (i + 1) % c + c, (i + 1) % c))[::s] for i in range(c)], m)
        plate([(s * 1.4, -3.2, z), (s * 6.8, 3.6, z - .05), (s * 6.8, 5.2, z - .05), (s * 1.4, 5.8, z)], (0, 0, .14)); plate([(s * 1.2, 6.2, z), (s * 4.2, 8.8, z), (s * 4.2, 10, z), (s * 1.2, 9.6, z)], (0, 0, .1))
        plate([(s * 1.4, 4.6, z + .6), (s * 2.3, 7.6, z + 4.1), (s * 2.3, 9.0, z + 4.1), (s * 1.4, 8.8, z + .6)][::-1], (.09, 0, 0)); k.box((s * 1.5, -2.6, z - .25), (.9, 3, 1.3), "LmHull"); k.tube((s * .75, 9, z), (s * .75, 10.6, z), .68, "LmHull", .55, 12)
        k.tube((s * 4, 1, z - .5), (s * 4, 4.4, z - .5), .2, "LineWhite"); k.tube((s * 1.6, 2.6, z - .5), (s * 1.6, 2.6, .5), .13, "HallBeam"); k.tube((s * 1.45, 2.6, .5), (s * 1.8, 2.6, .5), .5, "LmTrack", n=12)
    k.tube((0, -6, z - .5), (0, -6, .4), .11, "HallBeam"); k.tube((-.15, -6, .4), (.15, -6, .4), .4, "LmTrack", n=12); return k

def battletank():
    k = Kit("BattleTank"); A = "LmArmy"
    k.rings([[(sx * w, y, z) for sx, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))] for y, w, z0, z1 in ((-4.0, 1.5, 1.15, 1.45), (-3.1, 1.7, .55, 1.75), (3.6, 1.7, .55, 1.85), (4.0, 1.7, .9, 1.8))][::-1], A, True, False)
    for s in (-1, 1):
        k.box((s * 1.95, 0, 1.55), (.75, 7.5, .22), A); k.box((s * 2.28, -.2, 1.15), (.1, 6.4, .75), A)
        path = [(-3.6, .95), (-2.9, .12), (2.7, .12), (3.7, .8), (3.5, 1.3), (-3.3, 1.35)]
        for (y0, z0), (y1, z1) in zip(path, path[1:] + path[:1]): c = Vector((s * 1.92, (y0 + y1) / 2, (z0 + z1) / 2)); k.box((0, 0, 0), (.62, math.hypot(y1 - y0, z1 - z0) + .12, .16), "LmTrack", Matrix.Translation(c) @ Matrix.Rotation(math.atan2(z1 - z0, y1 - y0), 4, "X"))
        for y in (-2.7, -1.75, -.8, .15, 1.1, 2.05, 2.9): k.tube((s * 1.65, y, .52), (s * 2.24, y, .52), .4, A, n=12); k.tube((s * 2.2, y, .52), (s * 2.28, y, .52), .2, "LmTrack", n=8)
    k.rings([[(-w * .72, y0, z), (w * .72, y0, z), (w, y0 + 1.5, z), (w * .9, y1, z), (-w * .9, y1, z), (-w, y0 + 1.5, z)] for z, w, y0, y1 in ((1.85, 1.6, -1.9, 2.3), (2.35, 1.7, -2.1, 2.6), (2.85, 1.3, -1.3, 2.4))], A, True, False)
    k.box((0, -2.1, 2.35), (.9, .8, .6), A); k.tube((0, -2.3, 2.38), (0, -7.6, 2.5), .13, A, .1, 10); k.tube((0, -4.6, 2.43), (0, -5.5, 2.45), .19, A, n=10); k.tube((0, -7.4, 2.5), (0, -7.75, 2.51), .16, "LmTrack", n=10)
    k.drum((-.6, .6, 2.8), [(.42, 0), (.42, .3)], A, 12); k.drum((.6, .5, 2.8), [(.36, 0), (.36, .2)], A, 12); k.tube((-.6, .3, 3.3), (-.6, -.9, 3.35), .05, "LmTrack"); k.tube((-.6, .5, 3.1), (-.6, .4, 3.35), .06, "LmTrack")
    k.box((0, 2.9, 2.35), (2.6, .7, .55), "LmTrack"); k.tube((1.1, 2, 2.8), (1.2, 2.3, 5.6), .03, "LmTrack", .015, 5); [k.box((s * 1.2, -3.4, 1.72), (.4, .3, .25), "LineWhite") for s in (-1, 1)]; k.box((0, -2.65, 1.75), (.0 + 1.6, .5, .1), A); return k

def cargoplane():
    k = Kit("CargoPlane"); A = "LmCargo"; n = 24; z = 5.2
    k.rings([[(math.cos(2 * pi * i / n) * a, y, z + dz + math.sin(2 * pi * i / n) * b) for i in range(n)][::-1] for y, a, b, dz in ((-26, .1, .1, -.8), (-25.2, 1.3, 1.2, -.7), (-23, 2.5, 2.5, -.3), (-20, 3.3, 3.4, 0), (-16, 3.5, 3.6, 0), (9, 3.5, 3.6, 0), (16, 2.7, 2.6, 1.1), (22, 1.4, 1.5, 2.4), (26, .4, .7, 3.1))][::-1], A)
    for a in range(-3, 4): k.box((0, -3.02, 0), (.78, .5, .95), "LmGlass", Matrix.Translation((0, -20.2, z + 1.75)) @ Matrix.Rotation(a * .33, 4, "Z") @ Matrix.Rotation(-.35, 4, "X"))
    def wing(ps, m=A): # corners of the front and back edge from left to right: x, y, z, thick
        for (x0, a0, b0, z0, t0), (x1, a1, b1, z1, t1) in zip(ps, ps[1:]):
            ring = lambda x, a, b, zz, t: [(x, a, zz), (x, a + (b - a) * .3, zz + t), (x, b, zz), (x, a + (b - a) * .3, zz - t * .5)]; k.rings([ring(x0, a0, b0, z0, t0), ring(x1, a1, b1, z1, t1)][::-1], m)
    wing([(-26, 3.6, 6.2, z + 2.0, .2), (-9, -2.2, 4.8, z + 3.3, .55), (0, -5.2, 4.6, z + 3.9, .8), (9, -2.2, 4.8, z + 3.3, .55), (26, 3.6, 6.2, z + 2.0, .2)]); wing([(-10, 25.4, 27.8, z + 11.6, .15), (0, 21.6, 27, z + 11.9, .35), (10, 25.4, 27.8, z + 11.6, .15)])
    k.rings([[(0 - t, b0 + (b1 - b0) * .3, zz), (0, b0, zz), (t, b0 + (b1 - b0) * .3, zz), (0, b1, zz)][::-1] for zz, b0, b1, t in ((z + 3, 15.6, 25, .5), (z + 11.9, 21.4, 27, .35))][::-1], A)
    for x, y in ((-8.6, -3.6), (8.6, -3.6), (-15.6, -.9), (15.6, -.9)):
        zz = z + 1.1 - abs(x) * .03
        k.rings([[(x + math.cos(2 * pi * i / 16) * r, y + d, zz + math.sin(2 * pi * i / 16) * r) for i in range(16)][::-1] for d, r in ((-2.6, 1.25), (-2.2, 1.45), (0, 1.45), (2.4, 1.05), (4, .5))][::-1], A); k.tube((x, y - 2.45, zz), (x, y - 2.66, zz), 1.18, "LmHull", n=16); k.box((x, y + .8, zz + 1.6), (.35, 4.2, 1.3), A)
    for s in (-1, 1):
        k.ball((s * 3.3, 1, z - 2.4), 1, A, 12, (1.5, 6, 1.5)); k.box((s * 3.55, -12, z + .9), (.1, 1.4, .1), "LmGlass")
        for y in (-2, .2, 2.4): k.tube((s * 2.9, y, .95), (s * 4.1, y, .95), .95, "LmTrack", n=14)
    k.tube((-.6, -19, .75), (.6, -19, .75), .75, "LmTrack", n=14); k.tube((0, -19, .8), (0, -19, 3), .2, "HallBeam"); k.box((0, -18.5, 2.2), (1.4, 3, .15), A); return k

def bigdome():
    k = Kit("BigDome"); import bmesh
    b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=3, radius=24); keep = [f for f in b.faces if f.calc_center_median().z > -13]
    k.drum((0, 0, -3), [(24, 0), (24, 8)], "BaseConcrete", 36); k.drum((0, 0, 5), [(22, 0), (21.4, 2.2)], "HallBeam", 36); zc = 19.5; idx = {}
    k.add([v.co + Vector((0, 0, zc)) for v in b.verts], [[v.index for v in f.verts] for f in keep], "LmDome", True)
    for e in {e for f in keep for e in f.edges}: k.tube(e.verts[0].co * 1.002 + Vector((0, 0, zc)), e.verts[1].co * 1.002 + Vector((0, 0, zc)), .17, "HallBeam", n=4, caps=False)
    for i in range(12): k.box((0, -24.1, 2.4), (2.6, .3, 2), "LmGlass" if i % 3 else "HallLamp", Matrix.Rotation(i * pi / 6 + .26, 4, "Z"))
    k.box((0, -24.6, 1.4), (5, 1.4, 4.4), "LmArmy"); k.tube((0, 0, zc + 24), (0, 0, zc + 27), .15, "HallBeam"); k.box((0, 0, zc + 27), (1, 1, 1), "Strip_Coral"); return k

obs = [f().done() for f in (pagoda, castle, bridge, submarine, fueltank, shelter, jet, battletank, cargoplane, bigdome)] + [bamboo("BambooA", 3).done(), bamboo("BambooB", 11).done()]
for o in obs: print("LM %-12s %6d triangles  %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(q, 1) for q in o.dimensions]), flush=True)
for o in obs: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Landmarks.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", use_tspace=False, bake_anim=False, path_mode="STRIP")

# ---- Pictures of plants, taken straight from the front of real little models
def save(name, a):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, name); im.file_format = "JPEG" if name.endswith("jpg") else "PNG"; im.save()
def spread(a):
    """Spreads the edge colours outwards, so that no dark rim shows from far away."""
    al = a[..., 3]; solid = al > .8; rgb = np.where(solid[..., None], a[..., :3], 0); w = solid.astype(np.float32)
    for _ in range(40):
        ss, nn = rgb * w[..., None], w.copy(); s, n = ss.copy(), nn.copy()
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): ss += np.roll(s, d, ax); nn += np.roll(n, d, ax)
        new = (w == 0) & (nn > 0); rgb[new] = ss[new] / nn[new][:, None]; w[new] = 1
    rgb[w == 0] = a[solid][:, :3].mean(0); return np.dstack([rgb, al])
class Plant:
    def __init__(s): s.v, s.f, s.c = [], [], []
    def poly(s, ps, c): o = len(s.v); s.v += ps; s.f.append(tuple(range(o, o + len(ps)))); s.c.append(c)
    def leaf(s, p, a, l, w, y, c):
        d = Vector((math.cos(a), 0, math.sin(a))); q = Vector((-d.z, 0, d.x)) * w / 2; p = Vector(p) + Vector((0, y, 0)); s.poly([p, p + d * l * .3 + q, p + d * l * .65 + q * .7, p + d * l, p + d * l * .65 - q * .7, p + d * l * .3 - q], c)
    def stem(s, a, b, w, y, c): a, b = Vector((a[0], y, a[1])), Vector((b[0], y, b[1])); q = (b - a).normalized(); q = Vector((-q.z, 0, q.x)) * w / 2; s.poly([a - q, b - q, b + q, a + q], c)
    def shoot(s, name, wide, high, px):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); at = me.attributes.new("Col", "FLOAT_COLOR", "CORNER"); i = 0; col = np.empty((len(me.loops), 4), np.float32)
        for f, c in zip(s.f, s.c): col[i:i + len(f)] = (*c, 1); i += len(f)
        at.data.foreach_set("color", col.ravel()); m = bpy.data.materials.new("paint"); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); a = t.nodes.new("ShaderNodeAttribute"); a.attribute_name = "Col"; e = t.nodes.new("ShaderNodeEmission"); o = t.nodes.new("ShaderNodeOutputMaterial"); t.links.new(a.outputs["Color"], e.inputs[0]); t.links.new(e.outputs[0], o.inputs[0]); me.materials.append(m)
        ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
        for q in sc.objects: q.hide_render = q is not ob
        cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); cam.data.type = "ORTHO"; cam.data.ortho_scale = max(wide, high); cam.location = (0, -50, high / 2); cam.rotation_euler = (pi / 2, 0, 0); cam.data.clip_end = 200; sc.camera = cam
        sc.render.engine = "CYCLES"; sc.cycles.samples = 16; sc.cycles.use_denoising = False; sc.render.film_transparent = True; sc.view_settings.view_transform = "Raw"; sc.render.resolution_x, sc.render.resolution_y = px, int(px * high / wide); sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"; sc.render.filepath = os.path.join(PRE, name + ".png"); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(sc.render.filepath); im.colorspace_settings.name = "Non-Color"; a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); save(name + ".png", spread(a.reshape(im.size[1], im.size[0], 4))); bpy.data.objects.remove(ob); print("LM picture", name, flush=True)
green = lambda dark=0: (lambda q, w: (.30 * q + .12 * w, .50 * q + .06 * w, .13 * q))((R.uniform(.65, 1.15)) * (1 - dark), R.uniform(0, 1) * (1 - dark))
p = Plant() # a spray of bamboo leaves
for _ in range(16):
    a = R.uniform(-.75, .55); l = R.uniform(.5, .95); s0 = Vector((-.5, 0, .5)); d = Vector((math.cos(a), 0, math.sin(a))); y = R.uniform(-1, 1); p.stem((s0.x, s0.z), ((s0 + d * l).x, (s0 + d * l).z), .006, y, (.33, .42, .12))
    for i in range(16): t = R.uniform(.12, 1); p.leaf(s0 + d * l * t, a + R.uniform(-.9, .6) - .25, R.uniform(.12, .24), R.uniform(.018, .032), y + R.uniform(-.1, .1), green(.25 if y > 0 else 0))
p.shoot("BambooLeaf", 1, 1, 1024)
p = Plant() # a wall of bamboo, 20 m by 20 m
for i in range(46):
    y = i * -.6 + 14; dark = max(0, .72 - i / 46 * .85); x = R.uniform(-9.7, 9.7); top = R.uniform(15.5, 19.5); lean = R.uniform(-1.2, 1.2); w = R.uniform(.16, .27); tone = R.uniform(.8, 1.15) * (1 - dark); c = (.40 * tone, .55 * tone, .20 * tone)
    for j in range(14):
        t0, t1 = j / 14, (j + 1) / 14; q = lambda t: (max(-9.9, min(9.9, x + lean * t * t)), top * t); p.stem(q(t0), q(t1), w * (1 - .6 * t0), y, c); p.stem(q(t1 - .006), q(t1), w * 1.25 * (1 - .6 * t0), y - .01, (.62 * tone, .68 * tone, .42 * tone))
    for _ in range(120): t = R.uniform(.34, 1.02) ** .8; q0 = q(min(t, 1)); p.leaf((max(-9.6, min(9.6, q0[0] + R.gauss(0, .9))), 0, min(19.4, q0[1] + R.gauss(0, .5))), R.choice((0, pi)) + R.uniform(-.9, .9), R.uniform(.5, .95), R.uniform(.09, .15), y - R.uniform(.05, .5), green(dark))
p.shoot("Bamboo", 20, 20, 1024)
def tuft(name, blue):
    p = Plant()
    for i in range(300):
        y = 10 - i * .06; near = i / 300; x = R.uniform(-1.45, 1.45); edge = 1 - abs(x / 1.5) ** 4; h = R.uniform(.35, .95 if blue else 1.25) * (.45 + .55 * edge) * (1.05 - .5 * near); g = green(.35 * (1 - near)); p.stem((x, 0), (x + R.uniform(-.08, .08), h), .012, y, g)
        for _ in range(4): p.leaf((x, 0, h * R.uniform(.05, .8)), R.uniform(.2, pi - .2), R.uniform(.08, .2), .035, y - .01, green(.35 * (1 - near)))
        t = R.uniform(.82, 1.08) * (.78 + .22 * near)
        for _ in range(1 if blue else 7): # five petals, or a head of small yellow ones
            cx, cz = (x, h) if blue else (x + R.uniform(-.07, .07), h + R.uniform(-.12, .05)); r = R.uniform(.045, .075) if blue else R.uniform(.025, .04); a0 = R.uniform(0, 2)
            for q in range(5): p.leaf((cx, 0, cz), a0 + q * 2 * pi / 5, r, r * .95, y - .02, (.36 * t, .52 * t, .93 * t) if blue else (.95 * t, .77 * t, .06 * t))
            if blue: p.poly([Vector((cx + math.cos(q * pi / 3) * r * .3, y - .03, cz + math.sin(q * pi / 3) * r * .3)) for q in range(6)], (.93, .95, .97))
    p.shoot(name, 3, 1.5, 1024)
tuft("TuftBlue", True); tuft("TuftYellow", False)
def carpet(name, blue, n=1024, count=38000):
    """The field from above: flowers over leaves, and it repeats without a seam."""
    r = np.random.default_rng(4); a = np.zeros((n, n, 3), np.float32); a[:] = (.13, .20, .07) if blue else (.42, .40, .06)
    def dab(cx, cy, rad, c, petals):
        q = int(rad + 2); yy, xx = np.mgrid[-q:q + 1, -q:q + 1]; d = np.hypot(xx, yy); lim = rad * (.72 + .28 * np.cos(np.arctan2(yy, xx) * petals + r.uniform(0, 6))) if petals else rad; on = d < lim; shade = 1 - .25 * d / rad; ys, xs = (cy + yy) % n, (cx + xx) % n
        a[ys[on], xs[on]] = np.array(c) * shade[on][:, None]
        if blue and petals: core = d < rad * .3; a[ys[core], xs[core]] = (.90, .93, .96)
    for _ in range(9000): t = r.uniform(.6, 1.3); dab(r.integers(n), r.integers(n), r.uniform(3, 8), (.20 * t, .33 * t, .09 * t) if blue else (.45 * t, .46 * t, .07 * t), 2)
    for _ in range(count): t = r.uniform(.72, 1.1); dab(r.integers(n), r.integers(n), r.uniform(4, 7.5) if blue else r.uniform(3, 6), (.34 * t, .50 * t, .92 * t) if blue else (.95 * t, .76 * t, .05 * t), 5 if blue else 4)
    save(name + ".jpg", np.dstack([a, np.ones((n, n))])); h = a.max(2); gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 1.1, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 1.1; v = np.dstack([-gx, -gy, np.ones_like(h)]); v = v / np.linalg.norm(v, axis=2, keepdims=True) * .5 + .5; save(name + "_Normal.png", np.dstack([v, np.ones((n, n))]))
carpet("FieldBlue", True); carpet("FieldYellow", False)
def stones(n=1024, cells=9):
    """A castle wall: big fitted stones."""
    r = np.random.default_rng(2); g = [((i + .5 + r.uniform(-.36, .36)) / cells, (j + .5 + r.uniform(-.36, .36)) / cells, r.uniform(.72, 1.12), r.uniform(-.04, .04)) for i in range(cells) for j in range(cells)]
    yy, xx = np.mgrid[0:n, 0:n] / n; d1 = np.full((n, n), 9.); d2 = d1.copy(); tone = np.ones((n, n)); warm = np.zeros((n, n))
    for x, y, t, w in g: dx = np.abs(xx - x); dy = np.abs(yy - y); d = np.hypot(np.minimum(dx, 1 - dx), np.minimum(dy, 1 - dy) * 1.25); new = d < d1; d2 = np.where(new, d1, np.minimum(d2, d)); tone = np.where(new, t, tone); warm = np.where(new, w, warm); d1 = np.where(new, d, d1)
    gap = np.clip((d2 - d1) / .022, 0, 1); gap = gap * gap * (3 - 2 * gap); f = np.fft.fftfreq(n) * n; sp = 1 / np.maximum(1, np.hypot(*np.meshgrid(f, f))) ** 1.2; dirt = np.real(np.fft.ifft2(np.fft.fft2(r.normal(size=(n, n))) * sp)); dirt = (dirt - dirt.mean()) / dirt.std()
    l = (.50 * tone + .035 * dirt) * (.22 + .78 * gap); save("LmStone.jpg", np.dstack([l * (1.02 + warm), l, l * (.93 - warm), np.ones((n, n))])); h = gap * .9 + dirt * .03; gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 5, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 5; v = np.dstack([-gx, -gy, np.ones_like(h)]); v = v / np.linalg.norm(v, axis=2, keepdims=True) * .5 + .5; save("LmStone_Normal.png", np.dstack([v, np.ones((n, n))]))
stones()

# ---- A picture of every model
for o in obs: o.hide_render = True
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.6, .7, .85, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sc.collection.objects.link(sun); sun.data.energy = 3; sun.rotation_euler = (.8, .2, -.5); sc.view_settings.view_transform = "Standard"; sc.render.film_transparent = False; sc.cycles.samples = 12; sc.cycles.use_denoising = False
cam = bpy.data.objects.new("v", bpy.data.cameras.new("v")); sc.collection.objects.link(cam); sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y = 640, 420; cam.data.lens = 50; cam.data.clip_end = 2000
for o in obs:
    o.hide_render = False; c = sum((Vector(q) for q in o.bound_box), Vector()) / 8; r = max(o.dimensions) * .5 + o.dimensions.z * .3; d = Vector((.75, -1.5, .32)).normalized(); cam.location = c + d * r * 3.4; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(PRE, "m_" + o.name + ".png"); bpy.ops.render.render(write_still=True); o.hide_render = True
print("LM done", flush=True)

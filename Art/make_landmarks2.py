"""The landmarks of Shibuya Crossing, Sunken Shrine and Satoyama Road. Same tools and rules as make_landmarks.py, which is read first.
Run: blender -b --factory-startup --python Art/make_landmarks2.py -- <folder for previews>
Writes LandmarksB.fbx, LmScreen.png, Sunflower.png and FieldSun.jpg to Assets/Resources/Scenery."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = open(os.path.join(HERE, "make_landmarks.py"), encoding="utf8").read()
exec(SRC[:SRC.index("# ---- Sakura Forest")]); exec(SRC[SRC.index("# ---- Pictures of plants"):SRC.index("p = Plant() # a spray")])
COL.update(LmTowerRed=(.8, .12, .03), LmTowerWhite=(.9, .8, .7), Neon_Red=(1, .05, .03), Neon_Cyan=(.05, .75, 1), Neon_Magenta=(1, .06, .45), Neon_Amber=(1, .5, .05), Neon_White=(.9, .95, 1), LmWreck=(.20, .25, .19), LmWreckDark=(.08, .10, .08), LmJelly=(1, .45, .1), LmJellyArm=(1, .75, .5),
    LmReefStone=(.33, .38, .33), LmVent=(.10, .08, .07), LmLava=(1, .25, .02), LmSmoke=(.05, .05, .05), LmSteam=(.9, .9, .9), LmCoach=(.35, .05, .05), LmThatch=(.42, .31, .16), LmWarm=(1, .6, .25), LmFoam=(.85, .92, .95), LmBalRed=(.8, .06, .04), LmBalBlue=(.03, .16, .6), LmBalYellow=(.95, .6, .04), LmBalWhite=(.9, .88, .82), LmBalGreen=(.04, .4, .16), LmScreen=(.6, .1, .5))
V3 = Vector
def loop(k, ps, r, m, n=5):
    for a, b in zip(ps, ps[1:] + ps[:1]): k.tube(a, b, r, m, n=n, caps=False)

# ---- Shibuya Crossing
def screentower():
    k = Kit("ScreenTower"); W, D = 32, 26
    k.box((0, 0, 62), (W, D, 124), "LmGlass"); k.box((0, 0, 126), (W * .7, D * .7, 5), "DarkMetal"); k.tube((0, 0, 128), (0, 0, 146), .4, "DarkMetal"); k.box((0, 0, 146), (1.2, 1.2, 1.2), "Neon_Red")
    for z in range(8, 124, 6): k.box((0, 0, z), (W + .5, D + .5, .35), "DarkMetal")
    w, d, z0, z1 = W / 2 + 1, D / 2 + 1, 16, 76 # one picture on the front and one on each side
    for c, (a, b) in enumerate((((-w, -d), (w, -d)), ((w, -d), (w, d - 4)), ((-w, d - 4), (-w, -d)))):
        k.add([(*a, z0), (*b, z0), (*b, z1), (*a, z1)], [(0, 1, 2, 3)], "LmScreen", uv=[[(c * .25 + .002, 0), (c * .25 + .248, 0), (c * .25 + .248, 1), (c * .25 + .002, 1)]])
        for z in (z0 - .5, z1 + .5): k.tube((*a, z), (*b, z), .4, "Neon_White", n=4)
    for z in range(84, 120, 5): k.box((0, 0, z), (W + 1.4, D + 1.4, .7), ("Neon_Magenta", "Neon_Cyan")[z // 5 % 2])
    for x in (-1, 1): k.box((x * (W / 2 + .3), D / 2 + .3, 62), (1, 1, 124), "Neon_Cyan" if x > 0 else "Neon_Magenta")
    k.box((0, -D / 2 - 2, 9.5), (W + 3, 6, 1), "DarkMetal"); k.box((0, -D / 2 - 5, 9.5), (W + 3, .3, .8), "Neon_Amber"); return k

def words(k, text, size, y, z, m, back=False):
    c = bpy.data.curves.new("t", "FONT"); c.body = text; c.font = bpy.data.fonts.load(os.path.join(HERE, "..", "Assets", "Resources", "Fonts", "SairaExtraCondensed-ExtraBold.ttf"), check_existing=True); c.size = size; c.align_x = "CENTER"; c.align_y = "CENTER"; c.extrude = .25; c.resolution_u = 3; c.space_character = 1.12
    o = bpy.data.objects.new("t", c); sc.collection.objects.link(o); dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh(); s = 1 if not back else -1
    k.add([(v.co.x * s, y - v.co.z * s, z + v.co.y) for v in me.vertices], [tuple(p.vertices) for p in me.polygons], m); bpy.data.objects.remove(o)

def neongate():
    k = Kit("NeonGate")
    for x in (-1, 1):
        k.box((x * 43, 0, 9), (4.4, 4.4, 62), "DarkMetal")
        for dx in (-1, 1):
            for y in (-2.4, 2.4): k.box((x * 43 + dx * 1.5, y, 17), (.5, .35, 36), "Neon_Red")
        for z in range(2, 36, 4): k.box((x * 43, 0, z), (4.9, 4.9, .5), "Neon_Amber")
    def pill(w, h, z): return [(sx * (w - h) + sx * h * math.sin(t) if 1 else 0, h * math.cos(t) * s + z) for sx, s, ts in ((1, 1, range(0, 9)), (-1, 1, range(8, -1, -1))) for t in [i * pi / 8 for i in ts]] if False else [(w - h + h * math.sin(i * pi / 10), z + h * math.cos(i * pi / 10)) for i in range(11)] + [(-w + h - h * math.sin(i * pi / 10), z - h * math.cos(i * pi / 10)) for i in range(11)]
    face = pill(45, 9, 37); n = len(face)
    for y, turn in ((-1.6, True), (1.6, False)): k.add([(x, y, z) for x, z in face], [tuple(range(n))[::1 if turn else -1]], "DarkMetal"); k.add([(x, y, z) for x, z in face], [tuple(range(n))[::-1 if turn else 1]], "DarkMetal")
    k.add([(x, y, z) for y in (-1.6, 1.6) for x, z in face], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, (i + 1) % n, i) for i in range(n)], "DarkMetal")
    for y in (-2.1, 2.1):
        for w, h, m, r in ((45, 9, "Neon_Red", .5), (43.4, 7.6, "Neon_White", .28), (42.2, 6.5, "Neon_Red", .4)): loop(k, [(x, y, z) for x, z in pill(w, h, 37)], r, m)
    for i in range(44): k.ball((-39 + i * 78 / 43, -2.0, 47.4), .5, "Neon_Amber", 6)
    words(k, "SHIBUYA", 13, -2.3, 37, "Neon_White"); words(k, "SHIBUYA", 13, 2.3, 37, "Neon_White", True)
    k.box((0, 0, 47), (82, 2, .8), "DarkMetal"); return k

def lattice():
    k = Kit("LatticeTower"); w = lambda z: 1.6 + 29 * (1 - z / 205) ** 2.1; zs = [0]
    while zs[-1] < 176: zs.append(zs[-1] + max(6, w(zs[-1]) * .62))
    for i, (a, b) in enumerate(zip(zs, zs[1:])):
        m = "LmTowerWhite" if (i // 3) % 3 == 2 else "LmTowerRed"; r = .9 - .5 * a / 180
        for q in range(4):
            M = Matrix.Rotation(q * pi / 2, 4, "Z"); wa, wb = w(a), w(b); T = lambda p: M @ V3(p)
            k.tube(T((-wa, -wa, a)), T((-wb, -wb, b)), r * 1.5, m, n=5, caps=False); k.tube(T((-wb, -wb, b)), T((wb, -wb, b)), r * .7, m, n=4, caps=False)
            if i: k.tube(T((-wa, -wa, a)), T((wb, -wb, b)), r * .55, m, n=4, caps=False); k.tube(T((wa, -wa, a)), T((-wb, -wb, b)), r * .55, m, n=4, caps=False)
    for z, s, h in ((66, 1.35, 8), (138, 1.9, 6)):
        q = w(z) * 2 * s; k.box((0, 0, z), (q, q, h), "LmTowerWhite"); k.box((0, 0, z + .4), (q + .3, q + .3, h * .36), "Neon_Amber"); k.box((0, 0, z + h * .55), (q + 1.5, q + 1.5, .6), "DarkMetal")
    k.box((0, 0, 4), (24, 24, 11), "DarkMetal"); k.box((0, 0, 5), (24.4, 24.4, 3), "Neon_White")
    k.tube((0, 0, 172), (0, 0, 190), 1.6, "LmTowerRed", 1.1); k.tube((0, 0, 190), (0, 0, 208), 1.0, "LmTowerWhite", .4); k.box((0, 0, 208), (1.6, 1.6, 1.6), "Neon_Red"); return k

def wheel(): # centred on the axle; turns in the picture plane
    k = Kit("Wheel"); R0 = 62; N = 40; at = lambda r, i, y: (math.cos(2 * pi * i / N) * r, y, math.sin(2 * pi * i / N) * r)
    for y in (-3, 3):
        for r, m, t in ((R0, "Neon_Magenta", .45), (R0 - 5, "LmTowerWhite", .35), (R0 * .62, "Neon_Cyan", .3), (R0 * .3, "Neon_White", .3)): loop(k, [at(r, i, y) for i in range(N)], t, m, 4)
        for i in range(0, N, 2): k.tube(at(4, i, y * .6), at(R0, i, y), .28, ("Neon_Cyan", "Neon_Magenta", "Neon_White", "Neon_Magenta")[i // 2 % 4], n=4, caps=False)
    for i in range(N): k.tube(at(R0, i, -3), at(R0, i, 3), .25, "LmTowerWhite", n=4, caps=False); k.tube(at(R0, i, -3), at(R0 - 5, i + 1, -3), .2, "LmTowerWhite", n=4, caps=False)
    for i in range(0, N, 2): c = at(R0 + 3.2, i, 0); k.ball(c, 2.7, "LmTowerWhite", 10); k.tube((c[0], -2.4, c[2]), (c[0], 2.4, c[2]), 1.9, "Neon_Amber", n=10)
    k.tube((0, -6, 0), (0, 6, 0), 4.6, "LmTowerWhite", n=20); k.tube((0, -6.4, 0), (0, 6.4, 0), 2.8, "Neon_Magenta", n=16); return k
def wheelstand():
    k = Kit("WheelStand")
    for y in (-1, 1):
        for x in (-1, 1): k.tube((x * 30, y * 15, -82), (0, y * 7.5, 1), 1.9, "LmTowerWhite", 1.3, n=10); k.tube((x * 15.6, y * 11.4 + y * 1.6, -42), (x * 1, y * 8.6 + y * .6, -3), .3, "Neon_Cyan", n=4)
        k.tube((-15.6, y * 11.4, -42), (15.6, y * 11.4, -42), 1, "LmTowerWhite")
    k.box((0, 0, -76), (76, 40, 9), "DarkMetal"); k.box((0, 0, -73), (76.6, 40.6, 1.2), "Neon_Magenta"); return k

def spantower():
    k = Kit("SpanTower")
    for x in (-1, 1):
        k.box((x * 43.5, 0, 0), (5, 8, 128), "LmTowerWhite", taper=.72); k.box((x * 43.4, 0, 65), (4.4, 6.6, 2.2), "Neon_Amber")
        for y in (-1, 1): k.box((x * 43.5, y * 3.6, 30), (1, .5, 62), "Neon_White")
    for z, h in ((-7, 5), (32, 5), (59, 5)): k.box((0, 0, z), (86, 5, h), "LmTowerWhite")
    for z in (32, 59):
        for y in (-1, 1): k.box((0, y * 2.7, z - 1.4), (82, .3, .7), "Neon_Cyan")
    for s in (-1, 1): k.tube((s * 40, 0, 35), (-s * 40, 0, 56), .9, "LmTowerWhite", n=6)
    return k

def skycar():
    k = Kit("SkyCar"); sec = lambda y, q: [(x * q, y, 2.6 + (z - 2.6) * q) for x, z in ((-1.9, .3), (1.9, .3), (2.2, 1.4), (2.1, 4.0), (1.5, 4.9), (-1.5, 4.9), (-2.1, 4.0), (-2.2, 1.4))]
    k.rings([sec(-9.6, .82), sec(-8.6, 1), sec(8.6, 1), sec(9.6, .82)], "LmPlaster", smooth=False)
    for x in (-1, 1): k.box((x * 2.14, 0, 2.9), (.12, 16, 1.5), "LmWarm"); k.box((x * 2.2, 0, 1.55), (.1, 17, .5), "Neon_Cyan")
    for y in (-1, 1): k.box((0, y * 9.62, 3.2), (3, .1, 1.5), "LmGlass"); k.box((0, y * 9.66, 1.6), (3, .1, .4), "Neon_White")
    k.box((0, 0, 0), (3.4, 15, 1), "DarkMetal"); return k
def skystation():
    k = Kit("SkyStation"); k.box((0, 0, 4.5), (15, 74, 14), "DarkMetal")
    for z in (-2, 11): k.box((0, 0, z), (15.6, 74.6, .8), "Neon_Cyan")
    for y in range(-32, 33, 8): k.box((0, y, 5), (15.3, 5, 4.5), "LmWarm")
    k.box((0, 0, -35), (9, 30, 66), "BaseConcrete"); return k

# ---- Sunken Shrine
def greatgate():
    k = Kit("GreatGate")
    for x in (-1, 1):
        k.rings([[(x * (45.5 - 2.2 * t) + math.cos(a) * r, math.sin(a) * r, -16 + 74 * t) for a in [i * pi / 8 for i in range(16)]] for t, r in ((0, 4.4), (.2, 3.9), (.5, 3.5), (1, 3.1))], lambda p: "SunkenWood" if p.z < 9 else "Torii"); k.drum((x * 45, 0, -4), [(5.2, 0), (5.2, 5)], "SunkenWood", 16)
        for y in (-1, 1): k.tube((x * 45, y * 15, -16), (x * 44.4, y * 13.4, 33), 1.9, "Torii", 1.6, n=12); k.box((x * 44.4, y * 13.4, 34), (6.6, 6.6, 1.3), "SunkenWood")
        for z in (9, 26): k.box((x * 44.6, 0, z), (1.6, 38, 2.4), "Torii")
    k.box((0, 0, 46), (100, 2.8, 4), "Torii"); k.box((0, 0, 52), (6.5, 2.2, 8.5), "SunkenWood"); k.box((0, -1.4, 52), (4.6, .5, 6.4), "LmGold")
    top = lambda y, z0, half, m: k.rings([[(x, dy * y, 58.5 + z0 + 5.5 * abs(x / half) ** 2.6 + dz) for dy, dz in ((-1, 0), (1, 0), (1.18, 2.4), (-1.18, 2.4))] for x in [half * (i / 10 - 1) for i in range(21)]], m, smooth=False)
    top(2.4, 0, 60, "Torii"); top(3.6, 2.5, 64, "SunkenWood"); return k

def wreck():
    k = Kit("Wreck")
    def hull(x0, x1, M, bow, stern):
        rs = []; n = 13
        for i in range(n):
            t = i / (n - 1); x = x0 + (x1 - x0) * t; q = min(1, ((x1 - x) / 24 if bow else 9) + .04, ((x - x0) / 16 if stern else 9) + .25); b = 8.6 * max(.05, q) ** .55; up = 13.5 + (3.5 * max(0, 1 - (x1 - x) / 26) if bow else 0) + (2 * max(0, 1 - (x - x0) / 20) if stern else 0)
            rs.append([(x, -b, up), (x, -b * .97, 7), (x, -b * .8, 2.2), (x, -b * .4, .3), (x, b * .4, .3), (x, b * .8, 2.2), (x, b * .97, 7), (x, b, up)])
        rs = [[M @ V3(p) for p in r] for r in rs]; flip = [r[::-1] for r in rs]; k.rings(rs, "LmWreck", False, True, False); k.rings(flip, "LmWreck", False, True, False)
        deck = [(r[0].lerp(r[1], .15), r[7].lerp(r[6], .15)) for r in rs]
        for j, ((a, b), (c, d)) in enumerate(zip(deck, deck[1:])):
            if j not in (5, 8): k.add([a, b, d, c], [(0, 1, 2, 3), (3, 2, 1, 0)], "LmWreckDark")
        for r in rs[::2]: k.tube(r[0], r[0] + V3((0, 0, 1.6)), .12, "LmWreckDark", n=4); k.tube(r[7], r[7] + V3((0, 0, 1.6)), .12, "LmWreckDark", n=4)
    A = Matrix.Translation((8, 0, -2.5)) @ Matrix.Rotation(math.radians(13), 4, "X") @ Matrix.Rotation(math.radians(-7), 4, "Y"); B = Matrix.Translation((-12, 3, -4)) @ Matrix.Rotation(math.radians(9), 4, "Z") @ Matrix.Rotation(math.radians(24), 4, "X") @ Matrix.Rotation(math.radians(6), 4, "Y")
    hull(0, 56, A, True, False); hull(-50, -4, B, False, True)
    for x in (-3, 1, 5): # bare ribs in the break
        for s in (-1, 1): k.tube((x, s * 7.5, -2), (x + 1, s * 8.8, 8), .4, "LmWreck", .25, n=5); k.tube((x + 1, s * 8.8, 8), (x + 1.4, s * 8.2, R.uniform(10, 15)), .25, "LmWreck", .15, n=5)
    k.box((16, 0, 16), (15, 11, 6), "LmWreck", A); k.box((18, 0, 20.5), (9, 9, 4), "LmWreck", A); k.box((21, 0, 23.2), (5, 13, .6), "LmWreckDark", A)
    for i in range(6):
        for y in (-1, 1): k.box((10.5 + i * 2.3, y * 5.55, 16.6), (1.2, .2, 1.5), "LmGlass", A)
    T = lambda M, p: M @ V3(p)
    k.tube(T(A, (9, 0, 16)), T(A, (7, 0, 31)), 2.6, "LmWreck", 2.5, n=14); k.tube(T(B, (-18, 0, 13)), T(B, (-24, -4, 25)), 2.6, "LmWreck", 2.3, n=14)
    for M, x, h in ((A, 38, 27), (B, -36, 22)):
        k.tube(T(M, (x, 0, 12)), T(M, (x - 1, 0, 14 + h)), .5, "LmWreckDark", .25, n=6); k.tube(T(M, (x, 0, 18)), T(M, (x + 9, -3, 28)), .3, "LmWreckDark", .2, n=5)
        for s in (-1, 1): k.tube(T(M, (x + 6, s * 7.5, 14)), T(M, (x - 1, 0, 12 + h)), .1, "LmWreckDark", n=3); k.tube(T(M, (x - 7, s * 7.5, 14)), T(M, (x - 1, 0, 12 + h)), .1, "LmWreckDark", n=3)
    for x in (13, 19, 25):
        for d in (0, .9): k.tube(T(A, (x, -7, 14)), T(A, (x + d, -9.5, 18)), .2, "LmWreckDark", n=4)
    return k

def jelly():
    k = Kit("Jelly"); n = 24
    bell = [[(math.cos(2 * pi * i / n) * r * (1 + .03 * math.cos(i * pi)), math.sin(2 * pi * i / n) * r * (1 + .03 * math.cos(i * pi)), z) for i in range(n)] for r, z in ((8.2, -1.6), (9.4, 0), (9.6, 2.2), (8.9, 5), (7.2, 7.8), (4.6, 9.8), (2, 10.7), (.2, 11))]
    k.rings(bell, "LmJelly", False); k.rings([[(p[0] * .93, p[1] * .93, p[2] * .9) for p in r] for r in bell[:5]][::-1], "LmJellyArm", False)
    for i in range(12): a = 2 * pi * i / 12; loop_ = [(math.cos(a) * r * 1.015, math.sin(a) * r * 1.015, z + .05) for r, z in ((9.6, 2.2), (8.9, 5), (7.2, 7.8), (4.6, 9.8))]; [k.tube(p, q, .16, "LmJellyArm", n=4, caps=False) for p, q in zip(loop_, loop_[1:])]
    for i in range(14): # long threads
        a = 2 * pi * i / 14; L = R.uniform(22, 36); w = R.uniform(0, 6); ps = [(math.cos(a) * (8.4 + 1.5 * math.sin(t * 7 + w) * t), math.sin(a) * (8.4 + 1.5 * math.cos(t * 6 + w) * t), -1 - L * t) for t in [j / 9 for j in range(10)]]
        for j, (p, q) in enumerate(zip(ps, ps[1:])): k.tube(p, q, .2 - .015 * j, "LmJelly", n=4, caps=False)
    for i in range(5): # frilled arms in the middle
        a = 2 * pi * i / 5; w = R.uniform(0, 6); v = []
        for j in range(15): t = j / 14; c = V3((math.cos(a) * (2.4 + t * 2.4) + 1.3 * math.sin(t * 9 + w), math.sin(a) * (2.4 + t * 2.4) + 1.3 * math.cos(t * 8 + w), 4 - 24 * t)); q = V3((math.cos(j * 1.3 + w), math.sin(j * 1.3 + w), 0)) * (1.7 * (1 - t * .8)); v += [c - q, c + q]
        fs = [(2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2) for j in range(14)]; k.add(v, fs + [f[::-1] for f in fs], "LmJellyArm", True)
    return k

def pyramid():
    k = Kit("Pyramid"); z = -10
    for i in range(8):
        w = 66 - i * 7.4; h = 17 if i == 0 else 7; k.box((0, 0, z + h / 2), (2 * w, 2 * w, h), "LmReefStone", taper=.985); k.box((0, 0, z + h - .5), (2 * w + 1.6, 2 * w + 1.6, 1.4), "LmReefStone")
        for q in range(4):
            M = Matrix.Rotation(q * pi / 2, 4, "Z")
            for _ in range(3): s = R.uniform(2, 4.6); k.box((R.uniform(-w, w), -w - 2.4, z + h * .3), (s * 1.4, s, s), "LmReefStone", M @ Matrix.Rotation(R.uniform(-.1, .1), 4, "Z"))
        z += h
    top = z
    for q in range(4): # stairs on all four sides, with lamps
        M = Matrix.Rotation(q * pi / 2, 4, "Z")
        for j in range(28): t = j / 28; k.box((0, -69.5 + 58 * t, (top + 1) * t - 3 + .9), (13, 3.2, 7), "LmReefStone", M)
        for x in (-8, 8):
            for j in range(8): t = j / 8; k.box((x, -68 + 57 * t, (top + 1) * t + 2.4), (2.6, 4.2, 4.5), "LmReefStone", M); k.box((x, -68 + 57 * t, (top + 1) * t + 5.3), (1.3, 1.3, 1.3), "LmLava", M)
    for x in (-1, 1):
        for y in (-1, 1): k.box((x * 6, y * 6, top + 5), (2.4, 2.4, 10), "LmReefStone")
    k.box((0, 0, top + 11), (19, 19, 2.4), "LmReefStone"); k.box((0, 0, top + 13.4), (13, 13, 2.6), "LmReefStone"); k.ball((0, 0, top + 4.5), 3, "LmLava", 14); return k

def vent():
    k = Kit("Vent")
    def pipe(cx, cy, h, r):
        n = 12; ps = [R.uniform(0, 6) for _ in range(3)]
        k.rings([[(cx + math.cos(2 * pi * i / n) * q + math.sin(t * 5 + ps[0]) * r * .25, cy + math.sin(2 * pi * i / n) * q + math.cos(t * 4 + ps[1]) * r * .25, -5 + (h + 5) * t) for i in range(n) for q in [r * (1.5 - .95 * t ** .6) * R.uniform(.84, 1.16)]] for t in [j / 10 for j in range(11)]], "LmVent", False, False)
        x, y = cx + math.sin(5 + ps[0]) * r * .25, cy + math.cos(4 + ps[1]) * r * .25; k.drum((x, y, h - 1.2), [(r * .58, 0), (r * .5, .9)], "LmLava", 10)
        for a in range(5): a = a * 1.26; ps2 = [(cx + math.cos(a + t * .7) * r * (1.52 - .92 * t ** .6), cy + math.sin(a + t * .7) * r * (1.52 - .92 * t ** .6), h * t) for t in (.35, .5, .65, .8, .97)]; [k.tube(p, q, .16 * r / 3, "LmLava", n=4, caps=False) for p, q in zip(ps2, ps2[1:])]
    pipe(0, 0, 30, 6); pipe(7, 3, 19, 4); pipe(-6, 4, 15, 3.6); pipe(2, -7, 10, 3); return k
def puff(name, m):
    k = Kit(name); n = 10; k.rings([[(math.cos(2 * pi * i / n) * math.cos(e) * q, math.sin(2 * pi * i / n) * math.cos(e) * q, math.sin(e) * q) for i in range(n) for q in [1 + R.uniform(-.2, .2) * math.cos(e)]] for e in [(-.49 + j / 6 * .98) * pi for j in range(7)]], m, True); return k

def loco():
    k = Kit("Loco"); k.tube((0, -6.2, 2.9), (0, 3.4, 2.9), 1.35, "LmHull", n=18); k.tube((0, -6.6, 2.9), (0, -6.2, 2.9), 1.42, "HallBeam", n=18); k.tube((0, -6.75, 2.9), (0, -6.5, 2.9), .5, "LmGold", n=12)
    k.box((0, 0, 1.35), (2.5, 14.5, .5), "LmHull"); k.box((0, 5.3, 3.1), (3, 3.6, 3.4), "LmHull"); k.box((0, 5.3, 4.95), (3.5, 4.4, .35), "LmHull")
    for x in (-1, 1): k.box((x * 1.52, 5, 3.7), (.1, 1.6, 1.1), "LmWarm"); k.box((x * 1.45, -1, 1.7), (.3, 12.5, .25), "LmRust")
    k.tube((0, -5.1, 4.1), (0, -5.1, 6.0), .42, "LmHull", .6, n=12); k.tube((0, -2.2, 4), (0, -2.2, 4.9), .6, "LmGold", .4, n=12); k.tube((0, .8, 4), (0, .8, 4.8), .55, "LmHull", .4, n=12)
    k.box((0, -7.4, 1), (2.6, .5, .9), "LmRust"); k.box((0, -6.9, 4.6), (.6, .5, .6), "LmWarm")
    for y, r in ((-5.6, .55), (-4.2, .55), (-2.2, 1), (0, 1), (2.2, 1), (4.6, .7), (6, .7)):
        for x in (-1, 1): k.tube((x * .95, y, r), (x * 1.25, y, r), r, "LmRust", n=16); k.tube((x * 1.25, y, r), (x * 1.32, y, r), r * .72, "LmHull", n=16)
    for x in (-1, 1): k.box((x * 1.42, 0, .85), (.12, 4.8, .22), "HallBeam"); k.tube((x * 1.35, -5.4, 1.2), (x * 1.35, -3.8, 1.2), .42, "LmHull", n=10)
    k.box((0, 11, 2.2), (2.8, 6.4, 2.4), "LmHull"); k.box((0, 11, 3.5), (2.4, 5.8, .8), "LmTrack")
    for y in (9, 11, 13):
        for x in (-1, 1): k.tube((x * .95, y, .6), (x * 1.25, y, .6), .6, "LmRust", n=12)
    return k
def coach():
    k = Kit("Coach"); k.box((0, 0, 2.7), (2.9, 17, 3), "LmCoach"); k.rings([[(math.cos(a) * 1.6, y, 4.15 + math.sin(a) * .7) for a in [i * pi / 8 for i in range(9)]] for y in (8.7, -8.7)], "HallBeam", True, True, False)
    for x in (-1, 1): k.box((x * 1.46, 0, 1.75), (.08, 17, .2), "LmGold"); [k.box((x * 1.46, y, 3.2), (.08, 1.25, 1.1), "LmWarm") for y in [-7 + i * 2 for i in range(8)]]
    k.box((0, 0, 1), (2.4, 16.5, .4), "LmHull")
    for y in (-6.6, -5, 5, 6.6):
        for x in (-1, 1): k.tube((x * .95, y, .5), (x * 1.2, y, .5), .5, "LmHull", n=12)
    return k

# ---- Satoyama Road
def arch(name, span, pier, spring, crown, deck, deep, foot, N):
    """One stone arch along x, from the middle of one pier to the middle of the next. Zero is the road underneath."""
    k = Kit(name); h = (span - pier) / 2; y = deep / 2; pts = [(-h * math.cos(pi * i / N), spring + (crown - spring) * math.sin(pi * i / N)) for i in range(N + 1)]
    for s in (-1, 1):
        for (a, za), (b, zb) in zip(pts, pts[1:]):
            q = [(a, s * y, za), (b, s * y, zb), (b, s * y, deck), (a, s * y, deck)]; k.add(q, [(0, 1, 2, 3)[::-s]], "LmStone"); r = [(a, s * (y + .5), za), (b, s * (y + .5), zb), (b * .985, s * (y + .5), zb + 1.7), (a * .985, s * (y + .5), za + 1.7)]; k.add(r, [(0, 1, 2, 3)[::-s]], "LmPlaster")
        k.box((s * (h + pier / 4), 0, (deck + foot) / 2), (pier / 2, deep, deck - foot), "LmStone"); k.box((s * (h + pier / 4), 0, spring - .5), (pier / 2 + 1, deep + 1.4, 1.2), "LmPlaster")
        k.box((0, s * (y - .2), deck + .9), (span, .8, 1.8), "LmStone"); k.box((0, s * y, deck - .2), (span, 1, .7), "LmPlaster")
    k.add([(a, s * y, z) for a, z in pts for s in (-1, 1)], [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1)[::-1] for i in range(N)], "LmStone", True)
    k.box((0, 0, deck), (span, deep - .4, .4), "BaseConcrete"); return k
def turbine():
    k = Kit("Turbine"); k.drum((0, 0, -8), [(3.2, 0), (2.9, 8), (2.3, 45), (1.7, 92)], "LmBalWhite", 18); k.box((0, .8, 85), (4, 10, 4.2), "LmBalWhite"); k.box((0, 5, 87.6), (.8, .8, 1), "Neon_Red"); k.drum((0, 0, -3), [(5, 0), (4.6, 3.4)], "BaseConcrete", 18); return k
def rotor():
    k = Kit("Rotor"); k.ball((0, -.6, 0), 2.2, "LmBalWhite", 12, (1, 1.3, 1))
    for q in range(3):
        M = Matrix.Rotation(q * 2 * pi / 3, 4, "Y"); rs = []
        for t, w, th in ((.02, 1.5, 1.3), (.1, 2.2, 1.1), (.22, 4, .8), (.5, 2.8, .5), (.8, 1.8, .32), (1, .6, .15)): rs.append([M @ V3((x * w - w * .15, y * th - .3, 41 * t)) for x, y in ((-.5, 0), (-.2, -.5), (.25, -.4), (.62, 0), (.25, .4), (-.2, .5))])
        k.rings(rs, "LmBalWhite"); k.rings([[r[i].lerp(rs[4][i], u) * 1.0 + (r[i] - sum(r, V3()) / 6) * .06 for i in range(6)] for r, u in ((rs[5], 0), (rs[5], .55))], "LmBalRed")
    return k
def dam():
    k = Kit("Dam"); N = 24; back = lambda x: 26 * (1 - (x / 104) ** 2); xs = [-104 + 208 * i / N for i in range(N + 1)]; H = 62
    face = lambda x, z: back(x) - 3 - 17 * (1 - z / H) ** 1.6; zs = [-16, 0, 12, 24, 36, 48, 56, 62]
    k.rings([[(x, face(x, max(0, z)), z) for x in xs] for z in zs], "BaseConcrete", False, True, False)
    k.rings([[(x, back(x) + d, z) for x in xs] for d, z in ((-3, H), (-4.4, H), (-4.4, H + 1.6), (4.4, H + 1.6), (4.4, H - 16))], "BaseConcrete", False, False, False)
    for x in xs[::2]: k.box((x, back(x) - 3.9, H / 2 + 18), (1.6, 3, 28), "BaseConcrete"); k.box((x, back(x) - 4, H + 5.4), (.3, .3, 7), "HallBeam"); k.box((x, back(x) - 5, H + 9), (.8, 2.2, .4), "HallLamp")
    for x in (-62, 62): k.box((x, back(x), H + 8), (13, 13, 16), "BaseConcrete"); k.box((x, back(x), H + 16.6), (15, 15, 1.4), "HallBeam"); k.box((x, back(x) - 6.6, H + 9), (8, .3, 4), "LmWarm")
    for cx in (-34, 0, 34): # three gates, each with a long jet of white water
        top = 45; k.box((cx, face(cx, top) - .6, top + 2.5), (17, 5, 9), "HallBeam"); y0 = face(cx, top) - 2
        for lay in range(3):
            n = 9; M = 16; v = []
            for j in range(M + 1):
                t = j / M; w = (6 + 7.5 * t) * (1 - lay * .16)
                for i in range(n): u = i / (n - 1) * 2 - 1; v.append((cx + u * w + R.uniform(-.5, .5) * t * 2, y0 - 46 * t - lay * 1.3 + 1.8 * u * u + R.uniform(-1, 1) * (.3 + 2.2 * t), top - (top + 2) * t * t + lay * 1.2 + R.uniform(-1, 1) * (.2 + 2.4 * t)))
            fs = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(M) for i in range(n - 1)]; k.add(v, fs + [f[::-1] for f in fs], "LmFoam", True)
    return k
def gassho():
    k = Kit("Gassho"); w, d, h = 6.5, 10, 4.2; H = 14.5
    k.box((0, 0, h / 2 - 1), (2 * w, 2 * d, h + 2), "LmPlaster")
    for y in (-d, d):
        for x in (-w, -w / 2, 0, w / 2, w): k.box((x, y, h / 2), (.5, .5, h), "PoleWood")
        k.box((0, y, h), (2 * w + .6, .6, .6), "PoleWood"); k.add([(-w, y, h), (w, y, h), (0, y, H - 1)], [(0, 1, 2) if y < 0 else (2, 1, 0)], "PoleWood")
        for z, q in ((h + 1.9, 3), (h + 5, 1.7)): k.box((0, y * 1.012, z), (2 * q, .3, 1.7), "LmWarm"); [k.box((x * q / 2, y * 1.03, z), (.18, .2, 1.8), "PoleWood") for x in (-2, -1, 0, 1, 2)]; k.box((0, y * 1.02, z - 1.2), (2 * q + 3, .5, .35), "PoleWood")
    k.box((0, -d - .1, 1.6), (3, .3, 3), "LmWarm")
    for y in (-6, -2, 2, 6):
        for x in (-w - .1, w + .1): k.box((x, y, 2.3), (.3, 2.2, 1.7), "LmWarm")
    e = d + 1.9
    for s in (-1, 1): # thick straw, steep as praying hands
        a, b = V3((s * (w + 2.1), 0, h - 1.4)), V3((0, 0, H + .8)); o = V3((-s * 1.1, 0, -.1)); c = [a, b, b + V3((0, 0, -1.6)), a + V3((-s * 1.5, 0, 0))]; v = [p + V3((0, y, 0)) for y in (-e, e) for p in c]
        fs = [(0, 1, 5, 4), (2, 3, 7, 6), (3, 0, 4, 7), (0, 3, 2, 1), (4, 5, 6, 7)]; k.add(v, fs if s < 0 else [f[::-1] for f in fs], "LmThatch")
        k.add(v, [f[::-1] for f in (fs if s < 0 else [f[::-1] for f in fs])][:0] or [(0, 1, 5, 4)], "LmThatch") if False else None
    k.tube((0, -e - .3, H + .8), (0, e + .3, H + .8), .75, "LmThatch", n=8); [k.box((0, y, H + 1.2), (2.4, .4, .5), "PoleWood") for y in range(-10, 11, 4)]; return k
def balloon(name, colours, style):
    k = Kit(name); n = 24; prof = [(1.6, 0), (3.2, 2.4), (6.4, 7), (9.6, 12.5), (11.2, 17.5), (10.8, 22), (8.4, 26), (4.4, 28.6), (.3, 29.4)]
    def m(p):
        g = int((math.atan2(p.y, p.x) / (2 * pi) % 1) * n); return colours[(g // 2 if style == 0 else int(p.z // 5.2) if style == 1 else (g // 2 + int(p.z // 5.2))) % len(colours)]
    k.rings([[(math.cos(2 * pi * i / n) * r, math.sin(2 * pi * i / n) * r, z) for i in range(n)] for r, z in prof], m, False); k.drum((0, 0, 0), [(1.55, 0), (1.55, .1)], "LmWarm", 12)
    k.box((0, 0, -6), (2.8, 2.8, 2), "PoleWood", taper=1.1)
    for x in (-1, 1):
        for y in (-1, 1): k.tube((x * 1.3, y * 1.3, -5), (x * 1.1, y * 1.1, .2), .08, "HallBeam", n=3)
    k.tube((0, 0, -3), (0, 0, -.6), .5, "Neon_Amber", .1, n=6); return k

obs = [f().done() for f in (screentower, neongate, lattice, wheel, wheelstand, spantower, skycar, skystation, greatgate, wreck, jelly, pyramid, vent, loco, coach, turbine, rotor, dam, gassho)]
obs += [k.done() for k in (puff("PuffDark", "LmSmoke"), puff("PuffWhite", "LmSteam"), arch("ArchBig", 96, 8, 4, 31, 36, 9, -34, 28), arch("ArchSmall", 24, 5, 17, 29, 36, 9, -34, 12), balloon("BalloonA", ("LmBalRed", "LmBalWhite"), 0), balloon("BalloonB", ("LmBalBlue", "LmBalYellow", "LmBalWhite"), 1), balloon("BalloonC", ("LmBalGreen", "LmBalYellow", "LmBalRed", "LmBalYellow"), 2))]
for o in obs: print("LM %-12s %6d triangles  %s" % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(q, 1) for q in o.dimensions]), flush=True)
for o in obs: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "LandmarksB.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", use_tspace=False, bake_anim=False, path_mode="STRIP")

# ---- Pictures
p = Plant() # sunflowers, 6 m wide and 4 m high
for i in range(46):
    y = 10 - i * .2; near = i / 46; x = R.uniform(-2.6, 2.6); h = R.uniform(2.3, 3.5) * (1.06 - .42 * near) * (1 - .3 * abs(x / 2.7) ** 3); d = .42 * (1 - near); p.stem((x, 0), (x + R.uniform(-.1, .1), h), .07, y, green(d))
    for _ in range(9): p.leaf((x, 0, h * R.uniform(.12, .85)), R.choice((.5, pi - .5)) + R.uniform(-.5, .4), R.uniform(.4, .62), R.uniform(.24, .36), y - .02, green(d))
    r = R.uniform(.30, .40); t = R.uniform(.9, 1.1) * (1 - d * .7); a0 = R.uniform(0, 1)
    for q in range(17): p.leaf((x, 0, h), a0 + q * 2 * pi / 17, r, r * .42, y - .04, (.97 * t, .70 * t * R.uniform(.9, 1.1), .04 * t))
    p.poly([V3((x + math.cos(q * pi / 6) * r * .44, y - .06, h + math.sin(q * pi / 6) * r * .44)) for q in range(12)], (.20 * t, .10 * t, .03 * t)); p.poly([V3((x + math.cos(q * pi / 6) * r * .22, y - .07, h + math.sin(q * pi / 6) * r * .22)) for q in range(12)], (.32 * t, .19 * t, .05 * t))
p.shoot("Sunflower", 6, 4, 1024)

def field(n=1024): # sunflowers from above, without a seam
    r = np.random.default_rng(9); a = np.zeros((n, n, 3), np.float32); a[:] = (.16, .24, .06)
    def dab(cx, cy, rad, c, petals):
        q = int(rad + 2); yy, xx = np.mgrid[-q:q + 1, -q:q + 1]; d = np.hypot(xx, yy); on = d < rad * (.8 + .2 * np.cos(np.arctan2(yy, xx) * petals)); a[((cy + yy) % n)[on], ((cx + xx) % n)[on]] = np.array(c) * (1 - .2 * d / rad)[on][:, None]
    for _ in range(9000): t = r.uniform(.6, 1.3); dab(r.integers(n), r.integers(n), r.uniform(4, 10), (.20 * t, .34 * t, .08 * t), 2)
    for _ in range(9500): t = r.uniform(.85, 1.08); x, y, q = r.integers(n), r.integers(n), r.uniform(7, 11); dab(x, y, q, (.97 * t, .68 * t, .04 * t), 11); dab(x, y, q * .36, (.24, .12, .03), 0)
    save("FieldSun.jpg", np.dstack([a, np.ones((n, n))]))
field()

p = Plant() # four moving pictures for the giant screens, next to each other
def quad(x0, z0, x1, z1, c, y): p.poly([V3((x0, y, z0)), V3((x1, y, z0)), V3((x1, y, z1)), V3((x0, y, z1))], c)
def disc(x, z, r, c, y, n=48): p.poly([V3((x + math.cos(2 * pi * i / n) * r, y, z + math.sin(2 * pi * i / n) * r)) for i in range(n)], c)
def fade(x0, x1, a, b): [quad(x0, i / 24 * 4, x1, (i + 1) / 24 * 4, tuple(u + (v - u) * i / 23 for u, v in zip(a, b)), 9) for i in range(24)]
def say(text, x, z, size, c, y):
    k = Kit("w"); words(k, text, size, 0, 0, "x"); [p.poly([V3((k.v[i][0] + x, y, k.v[i][2] + z)) for i in f], c) for f in k.f if all(abs(k.v[i][1] - k.v[f[0]][1]) < 1e-4 for i in f) and k.v[f[0]][1] < 0]
fade(0, 2, (.95, .12, .45), (.16, .02, .35)); disc(1, 2.35, .8, (1, .72, .12), 8); [quad(.1, 1.62 + i * .17, 1.9, 1.62 + i * .17 + .075 - i * .007, (.62, .06, .42), 7) for i in range(6)]; [p.stem((1 + i * .09, 1.35), (1 + i * .55, 0) if abs(i) < 2 else (1 + math.copysign(1, i), 1.35 * (1 - (1 / abs(i) - .09) / .46)), .025, 6, (.2, .95, 1)) for i in range(-8, 9)]; [p.stem((0, 1.35 * (1 - (j / 7) ** 1.7)), (2, 1.35 * (1 - (j / 7) ** 1.7)), .025, 6, (.2, .95, 1)) for j in range(7)]; say("NEXT LAP", 1, 3.5, .62, (1, 1, 1), 5)
fade(2, 4, (.02, .10, .45), (.02, .75, .85)); [p.poly([V3((2, 8, z)), V3((4, 8, z + .8)), V3((4, 8, z + 1)), V3((2, 8, z + .2))], c) for z, c in ((-.2, (1, .85, .1)), (.25, (1, .3, .1)), (.7, (1, 1, 1)))]; p.poly([V3((x, 6, z)) for x, z in ((2.25, 1.9), (3.1, 1.75), (3.8, 1.95), (3.75, 2.1), (3.3, 2.2), (2.95, 2.5), (2.6, 2.48), (2.4, 2.2))], (.97, .97, 1)); p.poly([V3((x, 5.9, z)) for x, z in ((2.72, 2.2), (3.2, 2.2), (2.95, 2.42), (2.68, 2.4))], (.03, .05, .12)); say("HOVER", 3, 3.4, .85, (1, 1, 1), 5)
fade(4, 6, (1, .82, .1), (1, .35, .05)); [disc(5, 2, r, c, 8 - i * .1) for i, (r, c) in enumerate(((.95, (1, 1, 1)), (.8, (.9, .05, .12)), (.62, (1, 1, 1)), (.45, (.9, .05, .12)), (.26, (1, .85, .15))))]; say("BOOST", 5, 3.45, .8, (.12, .02, .2), 5); say("NOW", 5, .55, .9, (.12, .02, .2), 5)
fade(6, 8, (.03, .02, .10), (.25, .03, .40)); [p.stem((6.1 + i * .2, .3), (6.1 + i * .2, .3 + .5 + 1.9 * abs(math.sin(i * 1.9 + .7))), .13, 7, ((.1, 1, .85), (1, .15, .6), (1, .8, .1))[i % 3]) for i in range(10)]; say("CITY", 7, 3.5, .7, (.1, 1, .85), 5); say("SOUND", 7, 2.95, .55, (1, .15, .6), 5)
for i, q in enumerate(p.v): p.v[i] = V3((q[0] - 4, q[1], q[2]))
p.shoot("LmScreen", 8, 4, 2048)

for q in sc.objects: q.hide_render = True
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.8, .2, .6); sc.collection.objects.link(sun); sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.55, .65, .8, 1)
sc.cycles.samples = 12; sc.render.film_transparent = False; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 480, 320; cam = bpy.data.objects.new("c2", bpy.data.cameras.new("c2")); sc.collection.objects.link(cam); cam.data.lens = 50; cam.data.clip_end = 3000; sc.camera = cam
for o in obs if "quick" not in sys.argv else []:
    bb = [V3(b) for b in o.bound_box]; c = sum(bb, V3()) / 8; r = (bb[6] - bb[0]).length / 2; o.hide_render = False; d = V3((.7, -1.5, .32)).normalized(); cam.location = c + d * r * 3.1; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(PRE, "b_" + o.name + ".png"); bpy.ops.render.render(write_still=True); o.hide_render = True
print("LM done")

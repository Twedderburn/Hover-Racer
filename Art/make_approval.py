# Builds the approval pictures in Art/Approval. Run:  python Art/make_approval.py <scratch folder> [picture names]
import base64, csv, os, re, subprocess, sys

SCRATCH = os.path.abspath(sys.argv[1])
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Art", "Approval")
os.makedirs(OUT, exist_ok=True)
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"


def url(*p): return "file:///" + os.path.join(*p).replace("\\", "/").replace(" ", "%20")
def skin(n, v): return url(SCRATCH, "skins", "view_%s_%s.png" % (n, v))
def track(n): return url(SCRATCH, "tracks", n + ".png")
def log(n): return url(ROOT, "Logs", n)


CARS = [("Original", "White and red. The first car."), ("Akatsuki", "Dawn fade, gold nose to violet tail"), ("Wangan", "Deep metallic navy, silver flashes"),
        ("Kitsune", "Fox orange, cream belly, black marks"), ("Sakura", "Pale pink with scattered petals"), ("Matcha", "Matt tea green, cream panels"),
        ("Koi", "White, orange and ink patches"), ("Raijin", "Thunder yellow, black bolts"), ("Oni", "Matt black, red face-paint strokes"),
        ("Seigaiha", "Indigo with white wave scales"), ("Kintsugi", "White ceramic, gold-filled cracks"), ("Vapor", "Hot pink nose, violet body, cyan tail"),
        ("Ronin", "Bare brushed metal, one red stripe")]
COURSES = [("shibuya-3", "Shibuya Crossing", "渋谷", "Square city corners, a hairpin, a loop, a wall ride and a 1.8 km drop.", log("auto-1-0.png")),
           ("sakura-3", "Sakura Forest", "桜の森", "Climbing S-bends, one hairpin, and a bridge over your own road.", track("sakura")),
           ("undersea-3", "Sunken Shrine", "海底神社", "Dives 66 m to a banked hairpin, a loop and one huge left.", track("underwater")),
           ("warehouse-3", "Warehouse Nine", "九番倉庫", "Hard braking, a hairpin, then a 1.1 km blast to the last chicane.", track("warehouse")),
           ("satoyama-3", "Satoyama Road", "里山", "A steep climb, a long ridge straight and five quick bends.", track("countryside"))]
LENGTH = dict.fromkeys([c[1] for c in COURSES], 0)
for line in open(os.path.join(ROOT, "Logs", "courses.txt"), encoding="utf-8"):
    m = re.match(r"([A-Za-z ]+?)  length (\d+)", line)
    if m: LENGTH[m[1].title()] = int(m[2]) / 1000


def outline(cid, size, stroke, colour="#fff", dot=None):
    pts = [(float(r[0]), -float(r[2])) for r in csv.reader(open(os.path.join(ROOT, "Logs", "course-%s.csv" % cid)))]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts); y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    k = (size - stroke * 3) / max(x1 - x0, y1 - y0)
    q = [((p[0] - (x0 + x1) / 2) * k + size / 2, (p[1] - (y0 + y1) / 2) * k + size / 2) for p in pts]
    d = "M" + "L".join("%.1f %.1f" % p for p in q) + "Z"
    s = "<svg width=%d height=%d viewBox='0 0 %d %d'><path d='%s' fill=none stroke='%s' stroke-width=%s stroke-linejoin=round />" % (size, size, size, size, d, colour, stroke)
    s += "<circle cx=%.1f cy=%.1f r=%s fill='#ff2e84' />" % (*q[0], stroke * 1.5)
    if dot is not None: s += "<circle cx=%.1f cy=%.1f r=%s fill='#3fe0ff' />" % (*q[int(dot * len(q))], stroke * 1.7)
    return s + "</svg>"


HEAD = """<!doctype html><meta charset=utf-8>
<link href="https://fonts.googleapis.com/css2?family=Barlow+Condensed:ital,wght@0,500;0,600;1,600;1,700;1,800&family=Zen+Kaku+Gothic+New:wght@700;900&display=swap" rel=stylesheet>
<style>*{box-sizing:border-box;margin:0}body{background:#080a10;color:#fff;font:500 28px 'Barlow Condensed';overflow:hidden;position:relative}
.a{position:absolute}.i{font-style:italic}.k{font-family:'Zen Kaku Gothic New';font-weight:900}.dim{color:#b9c2d6}
h1{font:italic 800 120px/0.92 'Barlow Condensed';text-transform:uppercase}.full{position:absolute;inset:0;width:1920px;height:1080px;object-fit:cover}
.key{display:inline-block;border:2px solid #ffffff88;border-radius:6px;padding:0 12px;margin:0 10px 0 34px;font-weight:600}
.card{position:relative;overflow:hidden;transform:skewX(-10deg);background:#111522;border-bottom:6px solid #ffffff33}.card img{transform:skewX(10deg) scale(1.22);width:100%;height:100%;object-fit:cover;display:block}
.on{border-bottom-color:#3fe0ff;outline:4px solid #3fe0ff}.on:after{content:'';position:absolute;inset:0;box-shadow:inset 0 0 40px #3fe0ff66}
</style>"""


def shot(name, w, h, body, css=""):
    if "ui" in sys.argv[2:]: return # only the dial art
    if sys.argv[2:] and name not in sys.argv[2:]: return
    f = os.path.join(SCRATCH, name + ".html")
    open(f, "w", encoding="utf-8").write(HEAD + "<style>body{width:%dpx;height:%dpx}%s</style>" % (w, h, css) + body)
    out = os.path.join(OUT, name + ".png")
    if os.path.exists(out): os.remove(out)
    subprocess.run([EDGE, "--headless=new", "--hide-scrollbars", "--allow-file-access-from-files", "--user-data-dir=" + os.path.join(SCRATCH, "edge"),
                    "--virtual-time-budget=8000", "--window-size=%d,%d" % (w, h), "--screenshot=" + out, url(f)], capture_output=True, timeout=90)
    print(name, os.path.getsize(out) if os.path.exists(out) else "MISSING")


def keys(*p): return "<div class=a style='left:110px;bottom:34px;margin-left:-34px;font-size:26px'>" + "".join("<span class=key>%s</span>%s" % x for x in p) + "</div>"


# 1-2  car sheets
for view in ("front", "rear"):
    cells = "".join("<div><img src='%s'><p class=i><b>%d</b>%s</p><span class=dim>%s</span></div>" % (skin(n, view), i, n, t) for i, (n, t) in enumerate(CARS) if i)
    shot("1_cars_" + view, 2400, 1500, "<div class=g>%s</div>" % cells,
         ".g{padding:40px;display:grid;grid-template-columns:repeat(4,1fr);gap:26px 24px}.g img{width:100%;height:336px;object-fit:cover;display:block}.g p{font:italic 700 42px/1.1 'Barlow Condensed';margin-top:8px}.g b{color:#3fe0ff;margin-right:14px}")

# 3  track board
cells = "".join("<div><img src='%s'><div class=m>%s</div><p class=i>%s <span class=k>%s</span></p><span class=dim>%s %.1f km.</span></div>" % (img, outline(c, 250, 7), n, k, t, LENGTH[n]) for c, n, k, t, img in COURSES[1:])
shot("2_tracks", 2400, 1610, "<div class=g>%s</div>" % cells,
     ".g{padding:40px;display:grid;grid-template-columns:1fr 1fr;gap:28px 32px}.g>div{position:relative}.g img{width:100%;height:640px;object-fit:cover;display:block}.m{position:absolute;right:18px;top:18px;background:#080a10cc;padding:14px;line-height:0}.g p{font:italic 700 52px/1.1 'Barlow Condensed';margin-top:10px}.g .k{font-size:36px;color:#ff5a9e;font-style:normal;margin-left:12px}")

# 4  main menu
logo = url(ROOT, "Assets", "Resources", "UI", "Logo.png")
items = "".join("<div style='%s'>%s</div>" % ("color:#3fe0ff;font-size:104px;border-left:10px solid #3fe0ff;padding-left:26px;margin-left:-36px" if i == 0 else "color:#ffffffd0;font-size:64px", t) for i, t in enumerate(("Race", "Cars", "Settings", "Quit")))
shot("3_ui_main_menu", 1920, 1080, "<img class=full src='%s'><div class=full style='background:linear-gradient(90deg,#05070df2 0,#05070dcc 28%%,#05070d00 62%%)'></div>"
     "<div class=a style='left:70px;top:80px;width:720px;height:420px;background:url(%s) 0 -20px/720px auto no-repeat'></div>"
     "<div class='a i' style='left:110px;top:500px;font-weight:800;text-transform:uppercase;line-height:1.12'>%s</div>%s" % (log("auto-1-0.png"), logo, items, keys(("Enter", "Select"), ("↑ ↓", "Move"))))

# 5  course selection (Sunken Shrine picked)
P = 2
c, n, k, t, img = COURSES[P]
cards = "".join("<div class='card %s' style='width:300px;height:170px'><img src='%s'></div>" % ("on" if i == P else "", x[4]) for i, x in enumerate(COURSES))
shot("4_ui_course_select", 1920, 1080, "<img class=full src='%s'><div class=full style='background:linear-gradient(90deg,#04101cf0 0,#04101ca0 34%%,#04101c00 60%%),linear-gradient(0deg,#04101cf5 8%%,#04101c00 42%%)'></div>"
     "<div class='a i dim' style='left:110px;top:64px;font-size:40px;font-weight:600'>Choose a course</div>"
     "<div class='a k' style='left:110px;top:190px;font-size:54px;color:#ff5a9e'>%s</div><h1 class=a style='left:106px;top:262px;width:640px'>%s</h1>"
     "<div class=a style='left:110px;top:510px;width:520px;font-size:34px;line-height:1.25'>%s</div>"
     "<div class='a i' style='left:110px;top:640px;display:flex;gap:56px;font-weight:700;font-size:54px;line-height:1'><div>%.1f km<div class=dim style='font:500 26px Barlow Condensed;margin-top:6px'>Length</div></div><div>--<div class=dim style='font:500 26px Barlow Condensed;margin-top:6px'>Your best lap</div></div></div>"
     "<div class=a style='right:90px;top:80px;background:#04101cb8;padding:26px;line-height:0'>%s</div>"
     "<div class=a style='left:128px;bottom:118px;display:flex;gap:30px'>%s</div>%s"
     % (img, k, n, t, LENGTH[n], outline(c, 330, 9), cards, keys(("← →", "Choose"), ("Enter", "Pick a car"), ("Esc", "Back"))))

# 6  car selection (Koi picked)
P = 6
hero = url(SCRATCH, "skins", "view_Koi_hero.png")
cards = "".join("<div class='card %s' style='width:118px;height:112px'><img src='%s' style='object-position:50%% 55%%'></div>" % ("on" if i == P else "", skin(x[0], "front")) for i, x in enumerate(CARS))
shot("5_ui_car_select", 1920, 1080, "<img class=full src='%s'><div class=full style='background:linear-gradient(90deg,#05070dd0 0,#05070d00 40%%),linear-gradient(0deg,#05070df0 10%%,#05070d00 34%%)'></div>"
     "<div class='a i dim' style='left:110px;top:64px;font-size:40px;font-weight:600'>Choose a car</div>"
     "<h1 class=a style='left:106px;top:180px;font-size:190px'>%s</h1><div class=a style='left:112px;top:366px;font-size:34px;width:430px;line-height:1.25'>%s</div>"
     "<div class='a dim' style='left:112px;top:470px;font-size:26px;width:380px'>All cars drive the same.</div>"
     "<div class='a i' style='right:110px;top:64px;font-size:40px;font-weight:600'>%d <span class=dim>/ %d</span></div>"
     "<div class=a style='left:122px;bottom:116px;display:flex;gap:14px'>%s</div>%s" % (hero, CARS[P][0], CARS[P][1], P + 1, len(CARS), cards, keys(("← →", "Choose"), ("Enter", "Start race"), ("Esc", "Back"))))


# 7  race display: a car dashboard with five round instruments
import math


def at(cx, cy, r, deg):  # 0 = up, clockwise
    a = math.radians(deg); return cx + r * math.sin(a), cy - r * math.cos(a)


def arc(cx, cy, r, a, b, col, w, extra=""):
    x0, y0 = at(cx, cy, r, a); x1, y1 = at(cx, cy, r, b)
    return "<path d='M%.1f %.1fA%s %s 0 %d 1 %.1f %.1f' fill=none stroke='%s' stroke-width=%s %s/>" % (x0, y0, r, r, abs(b - a) > 180, x1, y1, col, w, extra)


def tick(cx, cy, r0, r1, deg, col, w):
    return "<path d='M%.1f %.1fL%.1f %.1f' stroke='%s' stroke-width=%s />" % (*at(cx, cy, r0, deg), *at(cx, cy, r1, deg), col, w)


def txt(x, y, s, size, col="#eef2fa", weight=700, extra=""):
    return "<text x=%.1f y=%.1f fill='%s' font-size=%s font-weight=%s text-anchor=middle dominant-baseline=central %s>%s</text>" % (x, y, col, size, weight, extra, s)


def face(cx, cy, r):  # see-through glass: a light tint so the marks stay readable, and a thin rim
    return "<circle cx=%s cy=%s r=%s fill='#05070b' fill-opacity=.38 stroke='#fff' stroke-opacity=.55 stroke-width=2.5 />" % (cx, cy, r)


def needle(cx, cy, r, deg, col="#ff5a36", tail=22, w=7, hub=15):
    t = at(cx, cy, r, deg); b = at(cx, cy, tail, deg + 180); l = at(cx, cy, w / 2, deg - 90); q = at(cx, cy, w / 2, deg + 90)
    return ("<g filter='url(#lift)'><path d='M%.1f %.1fL%.1f %.1fL%.1f %.1fL%.1f %.1fZ' fill='%s' /></g><circle cx=%s cy=%s r=%s fill='#1b2029' stroke='#4a5362' stroke-width=2 />"
            % (*t, *q, *b, *l, col, cx, cy, hub))


PINK, CYAN = "#ff2e84", "#3fe0ff"


def dash(kmh, nitro, burn, delta, lap, time, best, brakes, spot):
    """The instruments, for the bottom right corner: 560 x 440."""
    s = "<svg width=560 height=440 viewBox='0 0 560 440' style='display:block;overflow:visible' font-family='Barlow Condensed'>"
    s += ("<defs><filter id=lift x=-50% y=-50% width=200% height=200%><feDropShadow dx=0 dy=2 stdDeviation=2 flood-opacity=.7 /></filter>"
          "<filter id=read x=-10% y=-10% width=120% height=120%><feDropShadow dx=0 dy=1 stdDeviation=2.5 flood-opacity=.85 /></filter>"
          "<filter id=glow x=-60% y=-60% width=220% height=220%><feGaussianBlur stdDeviation=6 /></filter></defs>")
    # speed: 0 to 700 over 240 degrees. Past 486 the car needs a pad or nitro, so that part is pink.
    X, Y, r = 396, 276, 160; a = lambda v: -120 + 240 * v / 700
    s += face(X, Y, r) + "<g filter='url(#read)'>" + arc(X, Y, r - 13, a(486), a(700), PINK, 7)
    for v in range(0, 701, 20):
        big = v % 100 == 0
        s += tick(X, Y, r - (30 if big else 21), r - 10, a(v), "#fff" if big else "#cfd6e2", 4 if big else 2)
        if big: s += txt(*at(X, Y, r - 47, a(v)), v, 26, "#ff9cc4" if v >= 500 else "#fff")
    s += "</g>" + needle(X, Y, r - 24, a(kmh), tail=-64, w=9, hub=0)
    s += "<g filter='url(#read)'>" + txt(X, Y - 6, kmh, 76, "#fff", 800) + txt(X, Y + 38, "km/h", 22, "#dfe5ef", 600) + "</g>"
    # airbrakes light up like indicators, in the gap at the bottom of the dial
    for d, on in ((-1, brakes[0]), (1, brakes[1])):
        p = "<path d='M%s %sl%s -14v8h%sv12h%sv8z' fill='%s' fill-opacity=%s %s/>"
        shape = lambda extra: p % (X + 44 * d, Y + 100, -17 * d, -15 * d, 15 * d, "#ffb02e" if on else "#fff", 1 if on else .3, extra)
        s += (shape("filter='url(#glow)'") if on else "") + shape("")
    # nitro: a tank gauge
    x, y, r = 122, 336, 94; a = lambda v: -120 + 240 * v
    col = PINK if burn else CYAN if nitro >= .1 else "#aab3c2"
    s += face(x, y, r) + arc(x, y, r - 14, -120, 120, "#ffffff38", 9)
    if burn: s += arc(x, y, r - 14, -120, a(nitro), col, 14, "filter='url(#glow)'")
    s += arc(x, y, r - 14, -120, a(nitro), col, 9) + "<g filter='url(#read)'>"
    for i in range(11): s += tick(x, y, r - (33 if i % 5 == 0 else 28), r - 22, a(i / 10), "#fff", 3 if i % 5 == 0 else 2)
    s += txt(*at(x, y, r - 43, -120), "E", 21, "#fff") + txt(*at(x, y, r - 43, 120), "F", 21, "#fff") + txt(x, y + 40, "Nitro", 24, "#ff9cc4" if burn else "#fff")
    s += "<rect x=%s y=%s width=52 height=22 rx=5 fill=none stroke='#fff' stroke-opacity=.7 stroke-width=1.5 />" % (x - 26, y + 55) + txt(x, y + 67, "Shift", 16, "#fff", 600) + "</g>"
    s += needle(x, y, r - 25, a(nitro), tail=16, hub=11)
    # lap clock: the ring is how far round the lap you are; the gap to your best lap is green when ahead
    x, y = 168, 118; r = 98
    s += face(x, y, r) + arc(x, y, r - 11, 0, 359.9, "#ffffff38", 7) + "<g filter='url(#read)'>" + arc(x, y, r - 11, 0, 360 * spot, "#fff", 7)
    s += txt(x, y - 45, "Lap %d" % lap, 22, "#dfe5ef", 600) + txt(x, y - 10, time, 50, "#fff", 800)
    s += txt(x, y + 27, "%+.2f" % delta, 30, "#66ffa0" if delta < 0 else "#ff9a90", 800) + txt(x, y + 55, "Best " + best, 19, "#dfe5ef", 600) + "</g>"
    return s + "</svg>"


def hud(img, cid, spot, *state):
    return ("<div style='position:relative;width:1920px;height:1080px;overflow:hidden'><img class=full src='%s'>"
            "<div class=a style='right:36px;bottom:28px'>%s</div><div class=a style='left:52px;bottom:48px;line-height:0;opacity:.9;filter:drop-shadow(0 1px 3px #000) drop-shadow(0 0 8px #0008)'>%s</div></div>"
            % (img, dash(*state, spot), outline(cid, 250, 7, dot=spot)))


shot("6_ui_race_hud", 1920, 2180, hud(log("auto-2-0.png"), "shibuya-3", .62, 486, .72, False, -.32, 2, "0:24.61", "0:40.89", (0, 0)) + "<div style='height:20px'></div>"
     + hud(track("countryside"), "satoyama-3", .55, 664, .45, True, .18, 3, "0:31.07", "0:55.60", (0, 1)))

# 8  layout plans: where each idea came from. Points are x and -z in metres.
IDEAS = {
    'shibuya-2': [(75, -887, 'Square city corners', 'Baku, turns 1 to 3'), (690, -1090, 'Hairpin, about 215 km/h', 'Monaco, the old Loews hairpin'), (990, -708, 'Double left', 'Singapore'), (1400, -753, 'The loop', 'Ours. No F1 track has one'), (1690, -300, 'Wall ride', 'Ours'), (820, -30, '1.8 km flat out, downhill', 'Baku, the castle to the line'), (410, 60, 'Last chicane and corner', 'Baku and Monaco')],
    'sakura-2': [(173, -1134, 'Tightening right', 'Suzuka, turns 1 and 2'), (359, -604, 'Climbing S-bends', 'Suzuka, the S Curves'), (714, 67, 'Bridge over your own road', 'Suzuka, the crossover'), (926, 616, 'Hairpin, about 215 km/h', 'Suzuka'), (1821, 127, 'Double left', 'Suzuka, Spoon'), (807, -362, 'Fast left under the bridge', 'Suzuka, 130R'), (388, 26, 'Last chicane', 'Suzuka, the final chicane')],
    'undersea-2': [(-330, -534, 'Plunging left, right, left', 'Interlagos, the Senna S'), (-1000, 579, 'Banked hairpin', 'Zandvoort, turn 3'), (-690, 945, 'The loop', 'Ours. No F1 track has one'), (-470, 1365, 'One left, four apexes', 'Istanbul, turn 8'), (-216, 788, 'Left, right, left uphill', 'Spa, Eau Rouge'), (-31, 165, 'Last chicane', '')],
    'warehouse-2': [(-51, -618, 'First chicane', 'Montreal'), (405, -711, 'Square corners', 'Street circuits'), (1483, -261, 'Hairpin, about 210 km/h', 'Montreal, turn 10'), (878, -22, '1.1 km straight', 'Montreal, the back straight'), (276, 142, 'Chicane against the wall', 'Montreal, the Wall of Champions')],
    'satoyama-2': [(43, -744, 'Hairpin, about 230 km/h', 'Spa, La Source'), (694, -477, 'Steep left, right, left', 'Spa, Eau Rouge and Raidillon'), (1460, -400, '1.1 km ridge straight', 'Spa, Kemmel'), (2136, -276, 'Right, left, right', 'Spa, Les Combes'), (1670, -208, 'Fast double left', 'Spa, Pouhon'), (1150, 570, 'Five quick bends', 'Silverstone, Maggotts and Becketts'), (76, 276, 'Last chicane', 'Spa, the Bus Stop')],
}


def plan(cid, w, h, stroke):
    pts = [(float(r[0]), -float(r[2])) for r in csv.reader(open(os.path.join(ROOT, "Logs", "course-%s.csv" % cid)))]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts); y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    k = min((w - 110) / (x1 - x0), (h - 110) / (y1 - y0))
    f = lambda x, y: ((x - (x0 + x1) / 2) * k + w / 2, (y - (y0 + y1) / 2) * k + h / 2)
    s = "<svg width=%d height=%d font-family='Barlow Condensed'><path d='M%sZ' fill=none stroke=#fff stroke-width=%d stroke-linejoin=round />" % (w, h, "L".join("%.1f %.1f" % f(*p) for p in pts), stroke)
    x, y = f(*pts[0]); s += "<circle cx=%.1f cy=%.1f r=11 fill='#ff2e84' />" % (x, y)
    for i, (px, py, _, _) in enumerate(IDEAS.get(cid, [])):
        x, y = f(px, py); s += "<circle cx=%.1f cy=%.1f r=20 fill='#3fe0ff' />" % (x, y) + txt(x, y + 1, i + 1, 27, "#05070b", 800)
    return s + "</svg>"


cells = "".join("<div><h2>%s <b>%s</b> <i>%.1f km</i></h2><div class=row>%s<ol>%s</ol></div></div>" % (n, k, LENGTH[n], plan(c, 640, 600, 9),
        "".join("<li><em>%d</em><div>%s<small>%s</small></div></li>" % (i + 1, t, o) for i, (_, _, t, o) in enumerate(IDEAS.get(c, [])))) for c, n, k, _, _ in COURSES[1:])
shot("7_track_layouts", 2400, 1480, "<div class=grid>" + cells + "</div>", ".grid{display:grid;grid-template-columns:1fr 1fr;gap:24px 40px;padding:40px}.row{display:flex;gap:28px;align-items:center;background:#10131b;border-radius:14px;padding:0 28px 0 0}"
     "h2{font:italic 700 48px/1.2 Barlow Condensed;margin:0 0 12px}h2 b{color:#ff5c9e;font:700 30px Zen Kaku Gothic New;margin-left:10px}h2 i{font:600 32px Barlow Condensed;color:#a4afc1;margin-left:14px}"
     "ol{list-style:none;margin:0;padding:0;font-size:32px;font-weight:600;line-height:1.1}li{display:flex;gap:16px;margin:18px 0}em{font:800 26px/38px Barlow Condensed;width:38px;height:38px;border-radius:50%;background:#3fe0ff;color:#05070b;text-align:center;flex:none}small{display:block;font-size:26px;font-weight:500;color:#a4afc1;margin-top:4px}")


# 8-10  the four new bodies
import json
BODIES = json.load(open(os.path.join(ROOT, "Assets", "Resources", "Car", "bodies.json"), encoding="utf-8"))["bodies"]
def body(b, i, v): return url(SCRATCH, "bodies", "%s_%d_%s.png" % (b["id"], i, v))
G = ".g{padding:40px;display:grid;gap:26px 24px}.g img{width:100%;object-fit:cover;display:block}.g p{font:italic 700 60px/1.1 'Barlow Condensed';margin-top:8px}.g .k{font-size:40px;color:#ff5a9e;font-style:normal;margin-left:14px}.g b{color:#3fe0ff;margin-right:14px}"
cells = "".join("<div><div style='display:flex;gap:6px'><img src='%s' style='width:50%%'><img src='%s' style='width:50%%'></div><p>%s <span class=k>%s</span></p><span class=dim style='font-size:32px'>%s</span></div>" % (body(b, 0, "front"), body(b, 0, "rear"), b["name"], b["kanji"], b["about"]) for b in BODIES[1:])
shot("8_new_bodies", 2400, 1160, "<div class=g style='grid-template-columns:1fr 1fr'>%s</div>" % cells, G)
for b in BODIES[1:]:
    cells = "".join("<div><img src='%s' style='height:320px'><p style='font-size:42px'><b>%d</b>%s</p></div>" % (body(b, i, "front"), i + 1, c["name"]) for i, c in enumerate(b["colours"]))
    shot("9_colours_" + b["id"], 2400, 1330, "<h1 style='margin:36px 40px -14px;font-size:90px'>%s <span class=k style='font-size:56px;color:#ff5a9e;font-style:normal'>%s</span></h1><div class=g style='grid-template-columns:repeat(4,1fr)'>%s</div>" % (b["name"], b["kanji"], cells), G)

P, C = 1, 5
b = BODIES[P]
rows = "".join("<div style='%s'>%s</div>" % ("font-size:150px;line-height:1;border-left:10px solid #3fe0ff;padding-left:26px;margin:10px 0 0 -36px" if i == P else "color:#ffffffa8;font-size:50px;line-height:1.2", x["name"]) +
               ("<div style='font:500 32px/1.25 Barlow Condensed;text-transform:none;width:430px;margin:4px 0 18px'>%s</div>" % x["about"] if i == P else "") for i, x in enumerate(BODIES))
cards = "".join("<div class='card %s' style='width:128px;height:112px'><img src='%s' style='object-position:50%% 55%%'></div>" % ("on" if i == C else "", body(b, i, "front")) for i in range(12))
shot("10_ui_car_select", 1920, 1080, "<img class=full src='%s'><div class=full style='background:linear-gradient(90deg,#05070de8 0,#05070d00 44%%),linear-gradient(0deg,#05070df0 10%%,#05070d00 36%%)'></div>"
     "<div class='a i dim' style='left:110px;top:64px;font-size:40px;font-weight:600'>Choose a car</div>"
     "<div class='a i' style='left:110px;top:150px;font-weight:800'>%s</div>"
     "<div class='a i' style='left:110px;bottom:244px;font-size:46px;font-weight:700'>%s <span class=dim style='margin-left:16px;font-size:34px'>%d / %d</span></div>"
     "<div class=a style='left:122px;bottom:116px;display:flex;gap:14px'>%s</div>%s"
     % (url(SCRATCH, "bodies", "Hayate_hero.png"), rows, b["colours"][C]["name"], C + 1, 12, cards, keys(("↑ ↓", "Car"), ("← →", "Colour"), ("Enter", "Start race"), ("Esc", "Back"))))


shot("11_shibuya_layout", 1400, 740, "<div style='padding:36px'><h2>Shibuya Crossing <b>渋谷</b> <i>%.1f km</i></h2><div class=row>%s<ol>%s</ol></div></div>" % (LENGTH["Shibuya Crossing"], plan("shibuya-3", 720, 600, 9),
     "".join("<li><em>%d</em><div>%s<small>%s</small></div></li>" % (i + 1, t, o) for i, (_, _, t, o) in enumerate(IDEAS.get("shibuya-3", [])))),
     ".row{display:flex;gap:28px;align-items:center;background:#10131b;border-radius:14px}h2{font:italic 700 48px/1.2 Barlow Condensed;margin:0 0 12px}h2 b{color:#ff5c9e;font:700 30px Zen Kaku Gothic New;margin-left:10px}h2 i{font:600 32px Barlow Condensed;color:#a4afc1;margin-left:14px}"
     "ol{list-style:none;margin:0;padding:0;font-size:32px;font-weight:600;line-height:1.1}li{display:flex;gap:16px;margin:16px 0}em{font:800 26px/38px Barlow Condensed;width:38px;height:38px;border-radius:50%;background:#3fe0ff;color:#05070b;text-align:center;flex:none}small{display:block;font-size:26px;font-weight:500;color:#a4afc1;margin-top:4px}")


# The parts of the dials that never move, as see-through pictures for the game (twice the size). Run with: ui
if "ui" in sys.argv[2:]:
    plain = txt
    def txt(x, y, t, size, *more): return plain(x, y, t, round(size * 1.15), *more) # a narrow font looks small
    DEFS = ("<defs><filter id=lift x=-50% y=-50% width=200% height=200%><feDropShadow dx=0 dy=2 stdDeviation=2 flood-opacity=.7 /></filter>"
            "<filter id=read x=-10% y=-10% width=120% height=120%><feDropShadow dx=0 dy=1 stdDeviation=2.5 flood-opacity=.85 /></filter></defs>")
    SAIRA = "<style>" + "".join("@font-face{font-family:Saira;font-weight:%s;src:url('%s')}" % (w, url(ROOT, "Assets", "Resources", "Fonts", "SairaExtraCondensed-%s.ttf" % n)) for w, n in (("100 699", "SemiBold"), ("700 900", "ExtraBold"))) + "</style>"
    def part(name, w, h, s):
        f = os.path.join(SCRATCH, "ui_%s.html" % name)
        open(f, "w", encoding="utf-8").write(HEAD + SAIRA + "<style>html,body{background:transparent!important;width:%dpx;height:%dpx}</style><svg width=%d height=%d viewBox='0 0 %d %d' style='display:block' font-family='Saira'>%s%s</svg>" % (w * 2, h * 2, w * 2, h * 2, w, h, DEFS, s))
        out = os.path.join(ROOT, "Assets", "Resources", "UI", name + ".png")
        subprocess.run([EDGE, "--headless=new", "--hide-scrollbars", "--default-background-color=00000000", "--allow-file-access-from-files", "--user-data-dir=" + os.path.join(SCRATCH, "edge"),
                        "--virtual-time-budget=8000", "--window-size=%d,%d" % (w * 2, h * 2), "--screenshot=" + out, url(f)], capture_output=True, timeout=90)
        print(name, os.path.getsize(out))
    X, Y, r = 396, 276, 160; a = lambda v: -120 + 240 * v / 700
    s = face(X, Y, r) + "<g filter='url(#read)'>" + arc(X, Y, r - 13, a(486), a(700), PINK, 7)
    for v in range(0, 701, 20):
        big = v % 100 == 0
        s += tick(X, Y, r - (30 if big else 21), r - 10, a(v), "#fff" if big else "#cfd6e2", 4 if big else 2)
        if big: s += txt(*at(X, Y, r - 47, a(v)), v, 26, "#ff9cc4" if v >= 500 else "#fff")
    s += txt(X, Y + 38, "km/h", 22, "#dfe5ef", 600) + "</g>"
    x, y, r = 122, 336, 94; a = lambda v: -120 + 240 * v
    s += face(x, y, r) + "<g filter='url(#read)'>"
    for i in range(11): s += tick(x, y, r - (33 if i % 5 == 0 else 28), r - 22, a(i / 10), "#fff", 3 if i % 5 == 0 else 2)
    s += txt(*at(x, y, r - 43, -120), "E", 21, "#fff") + txt(*at(x, y, r - 43, 120), "F", 21, "#fff") + txt(x, y + 40, "Nitro", 24, "#fff")
    s += "<rect x=%s y=%s width=52 height=22 rx=5 fill=none stroke='#fff' stroke-opacity=.7 stroke-width=1.5 />" % (x - 26, y + 55) + txt(x, y + 67, "Shift", 16, "#fff", 600) + "</g>"
    s += face(168, 118, 98)
    part("Dials", 560, 440, s)
    part("NeedleSpeed", 20, 320, needle(10, 160, 136, 0, tail=-64, w=9, hub=0))
    part("NeedleNitro", 40, 188, needle(20, 94, 69, 0, tail=16, hub=11))
    part("Brake", 40, 40, "<path d='M29 6l-17 14v0l17 14v-8h0v-12h0z' fill='#fff' />")

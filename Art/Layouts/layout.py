"""Reads the layouts from Courses.cs, draws them with piece numbers, and closes new ones.
<Blender>/5.2/python/bin/python.exe layout.py <out.png> [file.txt]   file.txt holds changed layouts in the same C# lines; ?123 marks a length to solve (two per lap)."""
import re, sys, math
import numpy as np
import json, os, subprocess
KEYS = ["Shibuya", "Sakura", "Undersea", "Warehouse", "Satoyama"]
def parse(text):
    out = {}; key = None
    for l in text.split("\n"):
        m = re.search(r"static Track (\w+)\(\)", l)
        if m and m[1] in KEYS: key = m[1]; out[key] = []
        m = re.match(r"\s*(?:return )?t\.(Straight|Turn|Loop|Finish)\(([^)]*)\)", l)
        if m and key:
            a = m[2].split(","); free = a[0].strip().startswith("?"); v = [float(x.strip().strip("?").rstrip("f")) for x in a]
            out[key].append([m[1], v, free, l[l.index("//"):].strip() if "//" in l else ""])
    return out
def walk(p, step=20):
    pos = np.zeros(2); h = 0.0; pts = [pos.copy()]; own = [0]; ends = []
    for n, (k, v, *_ ) in enumerate(p):
        if k == "Straight":
            d = np.array([math.sin(h), math.cos(h)]); m = max(1, round(v[0] / step))
            for i in range(1, m + 1): pts.append(pos + d * v[0] * i / m); own.append(n)
            pos = pos + d * v[0]
        elif k == "Turn":
            r, a = v[0], math.radians(v[1]); s = 1 if a > 0 else -1; c = pos + np.array([math.cos(h), -math.sin(h)]) * r * s; m = max(2, round(r * abs(a) / step))
            for i in range(1, m + 1): b = h + a * i / m; pts.append(c - np.array([math.cos(b), -math.sin(b)]) * r * s); own.append(n)
            h += a; pos = pts[-1].copy()
        elif k == "Loop": pos = pos + np.array([math.cos(h), -math.sin(h)]) * v[1]; pts.append(pos.copy()); own.append(n)
        ends.append((pos.copy(), h))
    return np.array(pts), np.array(own), pos, h
def length(p): return sum(v[0] if k == "Straight" else v[0] * abs(math.radians(v[1])) if k == "Turn" else 2 * math.pi * v[0] if k == "Loop" else 0 for k, v, *_ in p)
def close(p):
    _, _, e, h = walk(p); turn = math.degrees(h)
    free = [i for i, q in enumerate(p) if q[2]]
    if free:
        A = []
        for i in free:
            q = [[a, list(v), *r] for a, v, *r in p]; q[i][1][0] += 1; A.append(walk(q)[2] - e)
        x = np.linalg.lstsq(np.array(A).T, -e, rcond=None)[0]
        for i, d in zip(free, x): p[i][1][0] = round(p[i][1][0] + d, 1)
    return turn, np.linalg.norm(walk(p)[2])
def near(p):
    pts, own, *_ = walk(p); n = len(pts); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]; L = s[-1]; hits = []
    for i in range(n):
        d = np.linalg.norm(pts - pts[i], axis=1); g = np.abs(s - s[i]); g = np.minimum(g, L - g); d[g < 260] = 1e9; j = d.argmin(); hits.append((d[j], own[i], own[j]))
    best = {}
    for d, a, b in hits:
        k = (min(a, b), max(a, b)); best[k] = min(best.get(k, 1e9), d)
    return sorted((round(v), k) for k, v in best.items() if v < 105)
if __name__ == "__main__":
    base = parse(open(__file__.replace("\\", "/").rsplit("/", 1)[0] + "/../../Assets/Scripts/Core/Courses.cs", encoding="utf-8-sig").read()) if len(sys.argv) < 3 else parse(open(sys.argv[2], encoding="utf-8").read())
    maps = []
    for k, p in base.items():
        t, gap = close(p); pts, own, *_ = walk(p)
        labels = [[*pts[own == i][len(pts[own == i]) // 2].tolist(), str(i)] for i in range(len(p) - 1)]
        maps.append({"title": f"{k}  {length(p):.0f} m", "pts": pts.ravel().tolist(), "labels": labels})
        print(k, round(length(p)), "m  turn", round(t, 2), " closes to", round(gap, 1), " free", [(i, q[1][0]) for i, q in enumerate(p) if q[2]], " near", near(p))
    here = os.path.dirname(os.path.abspath(__file__)); f = sys.argv[1] + ".json"; open(f, "w").write(json.dumps(maps))
    subprocess.run(["powershell", "-ExecutionPolicy", "Bypass", "-File", os.path.join(here, "draw.ps1"), f, sys.argv[1]])
    os.remove(f)
    if len(sys.argv) > 3:
        for k, p in base.items():
            print(k); [print("            " + ("return " if q[0] == "Finish" else "") + "t." + q[0] + "(" + ", ".join(f"{v:g}f" for v in q[1]) + ");" + ("  " + q[3] if q[3] else "")) for q in p]

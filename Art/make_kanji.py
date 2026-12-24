# Japanese names as white pictures, 120 pixels high; the game colours them. Run: python Art/make_kanji.py <scratch folder>
import json, os, subprocess, sys
SCRATCH = sys.argv[1]; ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
def url(*p): return "file:///" + os.path.join(*p).replace("\\", "/").replace(" ", "%20")
from concurrent.futures import ThreadPoolExecutor
NAMES = {"shibuya": "渋谷", "sakura": "桜の森", "undersea": "海底神社", "warehouse": "九番倉庫", "satoyama": "里山"}
NAMES.update({b["id"]: b["kanji"] for b in json.load(open(os.path.join(ROOT, "Assets", "Resources", "Car", "bodies.json"), encoding="utf-8"))["bodies"]})
def kanji(k):
    t = NAMES[k]; f = os.path.join(SCRATCH, "kanji_%s.html" % k); w = 100 * len(t) + 20
    open(f, "w", encoding="utf-8").write("<meta charset=utf-8><body style='margin:0;overflow:hidden'><div style=\"width:%dpx;height:120px;font:600 100px/120px 'Yu Gothic UI','Yu Gothic';color:#fff;white-space:nowrap\">%s</div>" % (w, t))
    out = os.path.join(ROOT, "Assets", "Resources", "UI", "Kanji", k + ".png")
    subprocess.run([EDGE, "--headless=new", "--hide-scrollbars", "--default-background-color=00000000", "--user-data-dir=" + os.path.join(SCRATCH, "edge_" + k), "--window-size=%d,120" % w, "--screenshot=" + out, url(f)], capture_output=True, timeout=60)
with ThreadPoolExecutor(3) as pool: list(pool.map(kanji, NAMES))

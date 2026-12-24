# Eight menu font ideas on two sheets. Run: python Art/make_fonts8.py <scratch folder>
import os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
S = sys.argv[1]; ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
url = lambda p: "file:///" + p.replace("\\", "/").replace(" ", "%20")
# name, Google axis, bold weight, text weight, size factor, true italic
F = [("Chakra Petch", "ital,wght@0,600;1,700", 700, 600, .84, 1), ("Exo 2", "ital,wght@0,600;1,800", 800, 600, .86, 1),
     ("Kanit", "ital,wght@0,500;1,700", 700, 500, .82, 1), ("Sofia Sans Extra Condensed", "ital,wght@0,700;1,800", 800, 700, 1.16, 1),
     ("Saira Extra Condensed", "wght@600;800", 800, 600, 1.02, 0), ("Rajdhani", "wght@600;700", 700, 600, 1.02, 0),
     ("Oxanium", "wght@600;800", 800, 600, .86, 0), ("Tektur", "wght@600;800", 800, 600, .82, 0)]
def card(i):
    n, _, b, t, k, it = F[i]
    return f"""<section><h3>{i+1}. {n}<small>{'True italic' if it else 'No italic of its own; slanted here'}</small></h3>
<div style="font-family:'{n}',monospace;--b:{b};--n:{t};--k:{k}"><div class=l><div class=on>Race</div><div class=it>Time trial</div><div class=it>Cars</div><div class=it>Settings</div></div>
<div class=r><div class=big>Sakura Forest</div><p>Climbing S-bends, one hairpin, and a bridge over your own road.</p>
<div class=row><span class=pl>7<i> / 12</i></span><span class=sp>477<i> km/h</i></span></div><div class=t>1&nbsp; You <b>2:47.63</b></div><div class=t>2&nbsp; Hana <b>+0.08</b></div></div></div></section>"""
def sheet(s):
    ids = range(s * 4, s * 4 + 4)
    link = "&".join("family=%s:%s" % (F[i][0].replace(" ", "+"), F[i][1]) for i in ids)
    html = f"""<meta charset=utf-8><link rel=stylesheet href="https://fonts.googleapis.com/css2?{link}&display=block">
<style>body{{margin:0;color:#fff;width:1920px;height:1080px;display:grid;grid-template:540px 540px/960px 960px;background:#0a0d16}}
section{{position:relative;padding:28px 44px;box-sizing:border-box;overflow:hidden;border:1px solid #2a3145;background:linear-gradient(#080b14d0,#080b14d0),url("{url(os.path.join(ROOT,'Assets','Resources','UI','Courses','shibuya.jpg'))}") center/cover}}
h3{{font:600 26px 'Segoe UI';margin:0 0 22px}}small{{font:400 18px 'Segoe UI';color:#a9b4cc;margin-left:16px}}
.l{{position:absolute;left:44px;width:290px}}.r{{position:absolute;left:350px;right:44px}}
.on,.it,.big,.pl,.sp{{font-weight:var(--b);white-space:nowrap}}.on,.it,.big,.pl{{font-style:italic}}
.on{{font-size:calc(74px*var(--k));line-height:90px;color:#2fc4ff}}.it{{font-size:calc(46px*var(--k));line-height:60px}}.big{{font-size:calc(78px*var(--k));line-height:90px}}
p{{font-size:calc(26px*var(--k));line-height:32px;margin:0 0 6px;font-weight:var(--n)}}.row{{display:flex;gap:60px;align-items:baseline}}.pl,.sp{{font-size:calc(84px*var(--k));line-height:104px}}.row i{{font-size:calc(34px*var(--k));color:#b8c2dd}}
.t{{font-size:calc(28px*var(--k));line-height:40px;border-top:1px solid #53607c;font-weight:var(--n)}}.t b{{float:right;font-weight:inherit}}</style><body>{''.join(map(card, ids))}"""
    f = os.path.join(S, "fonts8_%d.html" % s); open(f, "w", encoding="utf-8").write(html)
    subprocess.run([EDGE, "--headless=new", "--hide-scrollbars", "--virtual-time-budget=8000", "--user-data-dir=" + os.path.join(S, "edge_f8_%d" % s), "--window-size=1920,1080", "--screenshot=" + os.path.join(ROOT, "Art", "Approval", "13_menu_fonts_%s.png" % "ab"[s]), url(f)], capture_output=True, timeout=60)
with ThreadPoolExecutor(2) as p: list(p.map(sheet, range(2)))

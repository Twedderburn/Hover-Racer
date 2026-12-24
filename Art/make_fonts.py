# Menu font samples. Run: python Art/make_fonts.py <scratch folder>
import os, subprocess, sys
S = sys.argv[1]; ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
url = lambda p: "file:///" + p.replace("\\", "/").replace(" ", "%20")
def col(name, note, css):
    return f"""<section style="{css}"><h3>{name}<small>{note}</small></h3>
<div class=on>Race</div><div class=it>Time trial</div><div class=it>Cars</div><div class=it>Settings</div>
<div class=big>Sakura Forest</div><p>Climbing S-bends, one hairpin, and a bridge over your own road.</p>
<div class=row><span class=pl>7<i> / 12</i></span><span class=sp>477<i> km/h</i></span></div>
<div class=t>1&nbsp; You <b>2:47.63</b></div><div class=t>2&nbsp; Hana <b>+0.08</b></div></section>"""
html = f"""<meta charset=utf-8><link rel=stylesheet href="https://fonts.googleapis.com/css2?family=Barlow+Condensed:ital,wght@0,600;1,700&display=block">
<style>@font-face{{font-family:Osw;src:url("{url(os.path.join(ROOT,'Art','Fonts','Oswald-Bold.ttf'))}")}}
body{{margin:0;background:#0a0d16;color:#fff;display:flex;width:1600px;height:900px}}section{{flex:1;padding:44px 60px;box-sizing:border-box}}section+section{{border-left:2px solid #2a3145}}
h3{{font:600 26px 'Segoe UI';margin:0 0 26px}}small{{display:block;font:400 18px 'Segoe UI';color:#9aa6c0;margin-top:4px}}
.on{{font-size:74px;line-height:84px;color:#2fc4ff;font-style:italic;font-weight:var(--b)}}.it{{font-size:46px;line-height:56px;font-style:italic;font-weight:var(--b)}}
.big{{font-size:80px;line-height:100px;font-style:italic;font-weight:var(--b);margin-top:10px}}p{{font-size:26px;margin:0 0 12px;font-weight:var(--n)}}
.row{{display:flex;gap:70px;align-items:baseline}}.pl,.sp{{font-size:88px;line-height:110px;font-weight:var(--b)}}.pl{{font-style:italic}}.row i{{font-size:34px;color:#b8c2dd}}
.t{{font-size:28px;line-height:42px;border-top:1px solid #2a3145;font-weight:var(--n)}}.t b{{float:right;font-weight:inherit}}</style><body>
{col('A. Barlow Condensed','In the pictures you approved. Needs a download.',"font-family:'Barlow Condensed',monospace;--b:700;--n:600")}
{col('B. Oswald Bold','In the game now.',"font-family:Osw,monospace;--b:400;--n:400")}"""
f = os.path.join(S, "fonts.html"); open(f, "w", encoding="utf-8").write(html)
subprocess.run([EDGE, "--headless=new", "--hide-scrollbars", "--allow-file-access-from-files", "--virtual-time-budget=8000", "--user-data-dir=" + os.path.join(S, "edge_fonts"), "--window-size=1600,900", "--screenshot=" + os.path.join(ROOT, "Art", "Approval", "12_menu_fonts.png"), url(f)], capture_output=True, timeout=60)

"""Makes long.txt: today's layouts from old.txt with the new sections put in. n: index of a piece in old.txt."""
import sys; sys.argv = ["", ""]
from layout import parse
old = parse(open("old.txt", encoding="utf-8-sig").read())
S = lambda l, h, *pad, c="", free=False: ["Straight", [l, h, *pad], free, c]
T = lambda r, a, h, *b, c="": ["Turn", [r, a, h, *b], False, c]
def put(k, edits):
    out = []
    for i, p in enumerate(old[k]):
        e = edits.get(i)
        if e is None: out.append(p)
        elif isinstance(e, list): out += e
        else: q = [p[0], list(p[1]), p[2], p[3]]; e(q); out.append(q)
    return out
def ln(v, free=False):
    def f(q): q[1][0] = v; q[2] = free
    return f
free = ln
new = {}
new["Shibuya"] = put("Shibuya", {
    0: ln(1106, True), 12: ln(300, True),
    14: [S(860, 56, -10, c="// The long drop"), T(130, 90, 50, 8, c="// Round the block: four square corners between the towers"), S(400, 44, 9), T(120, -90, 38, -8), S(280, 34), T(120, -90, 32, -8), S(400, 28, -9), T(130, 90, 27, 8), S(560, 26, 10, c="// Down to the last chicane")]})
new["Sakura"] = put("Sakura", {
    17: ln(850),
    21: [S(480, 31, 10, c="// Back straight"), T(180, 75, 32, 10, c="// The upper garden: a slow climb away from the lap and back"), S(200, 34, -9), T(170, -85, 35, -10), T(230, -75, 34, -10), S(330, 32, 9, free=True), T(190, 85, 30, 10), S(200, 30, free=True)]})
new["Undersea"] = put("Undersea", {
    4: ln(1000, True), 6: ln(500, True),
    15: [S(230, -63), T(170, 90, -62, 10, c="// The trench: out along one wall and back along the other"), S(380, -60, 9), T(130, -180, -58, -14), S(380, -56, -9), T(170, 90, -54, 10), S(230, -52)]})
new["Warehouse"] = put("Warehouse", {
    0: ln(644, True), 5: ln(560),
    9: [S(420, 18, 10), T(130, -90, 18, -6, c="// The loading bays: out round the hall and back"), S(200, 17), T(120, 90, 16, 6), S(300, 15, -9), T(120, 90, 15, 6), S(200, 16), T(130, -90, 17, -6), S(420, 18, 10)],
    14: [S(760, 3, -10, c="// The long aisle"), T(115, 90, 3, 8, c="// The stacks: down one aisle, round a hairpin and back up the next"), S(480, 3, 9), T(100, -180, 4, -10), S(480, 5, -9), T(115, 90, 2, 8), S(620, 1, 10, free=True)]})
new["Satoyama"] = put("Satoyama", {
    6: ln(old["Satoyama"][6][1][0] + 640),
    22: [S(180, 10, 9), T(170, -70, 11, -8, c="// Round the village: left, right, right, left"), S(110, 13), T(150, 75, 14, 8), T(150, 70, 14, 8), S(220, 12, free=True), T(170, -75, 10, -8), S(260, 10, free=True)]})
def line(q): return "            " + ("return " if q[0] == "Finish" else "") + "t." + q[0] + "(" + ", ".join(("?" if q[2] and i == 0 else "") + f"{v:g}f" for i, v in enumerate(q[1])) + ");" + ("  " + q[3] if q[3] else "")
open("long.txt", "w", encoding="utf-8").write("\n".join("static Track " + k + "()\n" + "\n".join(line(q) for q in p) for k, p in new.items()))

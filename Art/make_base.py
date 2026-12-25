"""Pictures for the military base round Warehouse Nine: sunset sky with a skyline, wall and ground surfaces, doors and windows.

Run with Blender's Python (it has numpy and OpenImageIO):
  python -I Art/make_base.py <folder with the CC0 downloads> Assets/Resources/Scenery
Downloads (all CC0): ambientcg.com Concrete046, CorrugatedSteel009, Ground081, PaintedMetal006 (2K-JPG, in cc0/), polyhaven.com belfast_sunset_puresky (sky/belfast.hdr)
"""
import sys, glob
import numpy as np, OpenImageIO as oi
SRC, OUT = sys.argv[1].rstrip('/\\'), sys.argv[2].rstrip('/\\')
rng = np.random.default_rng(9)

def load(path, size=None):
    b = oi.ImageBuf(path)
    if size: b = oi.ImageBufAlgo.resize(b, roi=oi.ROI(0, size[0], 0, size[1], 0, 1, 0, b.nchannels))
    a = b.get_pixels(oi.FLOAT)
    return np.repeat(a, 3, 2) if a.shape[2] == 1 else a[:, :, :3]
def save(name, a, quality=93):
    a = np.clip(a, 0, 1).astype(np.float32)
    b = oi.ImageBuf(oi.ImageSpec(a.shape[1], a.shape[0], a.shape[2], oi.UINT8)); b.set_pixels(b.roi, a)
    b.specmod().attribute("Compression", "jpeg:%d" % quality if name.endswith("jpg") else "zip")
    if not b.write(OUT + "/" + name): raise SystemExit(b.geterror())
def grey(a): return a @ np.array([.3, .59, .11], np.float32)
def smooth(a, k):
    b = oi.ImageBuf(oi.ImageSpec(a.shape[1], a.shape[0], 1 if a.ndim == 2 else a.shape[2], oi.FLOAT)); b.set_pixels(b.roi, a.astype(np.float32).reshape(a.shape[0], a.shape[1], -1).copy())
    return oi.ImageBufAlgo.convolve(b, oi.ImageBufAlgo.make_kernel("gaussian", k, k)).get_pixels(oi.FLOAT).reshape(a.shape)
def normal(h, power):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * power; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * power
    n = np.dstack([-gx, gy, np.ones_like(h)]); return n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5
def noise(n, count, seed):
    """Loops round: a sum of waves that fit the width."""
    r = np.random.default_rng(seed); x = np.arange(n) / n * 2 * np.pi; a = np.zeros(n)
    for k in range(1, count): a += np.sin(x * k + r.uniform(0, 7)) / k ** .8 * r.uniform(.4, 1)
    return (a - a.min()) / (a.max() - a.min())

# ---- Surfaces: colour, relief, and a mask (metal, shade, detail, shine)
def surface(name, source, size=1024, turn=False, colour=None):
    d = "%s/cc0/%s/%s_2K-JPG_" % (SRC, source, source); s = (size, size)
    c, n, r = load(d + "Color.jpg", s), load(d + "NormalGL.jpg", s), load(d + "Roughness.jpg", s)[:, :, 0]
    f = glob.glob(d + "Metalness.jpg"); m = load(f[0], s)[:, :, 0] if f else np.zeros(s)
    f = glob.glob(d + "AmbientOcclusion.jpg"); o = load(f[0], s)[:, :, 0] if f else np.ones(s)
    if turn: # quarter turn, so that ribs run up and down
        c, r, m, o = [np.rot90(q).copy() for q in (c, r, m, o)]
        n = np.rot90(n); n = np.dstack([1 - n[:, :, 1], n[:, :, 0], n[:, :, 2]])
    if colour: c = colour(c)
    save(name + ".jpg", c); save(name + "_Normal.png", n); save(name + "_Mask.png", np.dstack([m, o, np.ones(s), 1 - r]))
def pale(c): # weathered white paint, takes any tint
    g = grey(c); g = np.clip(.72 + (g - g.mean()) * 1.1, .2, 1)
    rust = np.clip(c[:, :, 0] - c[:, :, 2] - .06, 0, 1) * 3
    return np.dstack([g, g * (1 - .25 * rust), g * (1 - .45 * rust)])
surface("BaseConcrete", "Concrete046")
surface("BaseRib", "CorrugatedSteel009", turn=True, colour=pale)
surface("BaseEarth", "Ground081", colour=lambda c: c * np.array([.80, .74, .70]))
def olive(c):
    g = grey(c); paint = np.clip((c[:, :, 1] - c[:, :, 0]) * 6, 0, 1)[:, :, None]
    return paint * (np.dstack([g * 1.10, g * 1.06, g * .74]) * 1.05) + (1 - paint) * c
surface("BasePaint", "PaintedMetal006", colour=olive)

# ---- Doors, windows and signs: sixteen pictures of 512
C = 512; N = 4 * C
col = np.zeros((N, N, 3)); hgt = np.zeros((N, N)); shi = np.full((N, N), .3); met = np.zeros((N, N)); lit = np.zeros((N, N, 3))
dirt = grey(load("%s/cc0/Concrete046/Concrete046_2K-JPG_Color.jpg" % SRC, (N, N))); dirt = dirt / dirt.mean()
class Cell:
    def __init__(s, i): s.x, s.y = i % 4 * C, i // 4 * C
    def r(s, x0, y0, x1, y1, c=None, h=None, sh=None, m=None, e=None): # in 0-512, from the top left
        q = (slice(s.y + int(y0), s.y + int(y1)), slice(s.x + int(x0), s.x + int(x1)))
        if c is not None: col[q] = c
        if h is not None: hgt[q] = h
        if sh is not None: shi[q] = sh
        if m is not None: met[q] = m
        if e is not None: lit[q] = e
OLIVE, SAND, STEEL, DARK = (.23, .25, .15), (.55, .47, .34), (.36, .37, .36), (.07, .07, .07)
def slats(k, x0, y0, x1, y1, c, step):
    for y in range(y0, y1, step): k.r(x0, y, x1, y + step, c, .4, .42, .3); k.r(x0, y, x1, y + 3, np.array(c) * .45, 0); k.r(x0, y + 3, x1, y + 6, np.array(c) * 1.25, .55)
LETTERS = load(__file__.replace("\\", "/").rsplit("/", 1)[0] + "/base_signs.png")[:, :, :1] # stencil lettering, white on black
def text(i, colour):
    q = (slice(i // 4 * C, i // 4 * C + C), slice(i % 4 * C, i % 4 * C + C)); col[q] = col[q] * (1 - LETTERS[q]) + np.array(colour) * LETTERS[q]
def stripes(k, x0, y0, x1, y1):
    yy, xx = np.mgrid[y0:y1, x0:x1]; a = ((xx + yy) // 32 % 2)[:, :, None]; col[k.y + y0:k.y + y1, k.x + x0:k.x + x1] = a * np.array([.75, .47, .05]) + (1 - a) * np.array(DARK)
for i, c in ((0, OLIVE), (1, STEEL)): # roller doors
    k = Cell(i); k.r(0, 0, C, C, np.array(STEEL) * .8, .8, .35); slats(k, 24, 30, 488, 512, c, 26); k.r(24, 30, 488, 44, DARK, 0)
    if i: stripes(k, 24, 440, 488, 512)
k = Cell(2); k.r(0, 0, C, C, OLIVE, .4, .4, .2) # a leaf of a hangar door
for x in range(0, C, 64): k.r(x, 0, x + 8, C, np.array(OLIVE) * .7, .8)
for y in (0, 170, 340, 500): k.r(0, y, C, y + 12, np.array(OLIVE) * .7, .8)
for x in range(12, C, 64): k.r(x, 196, x + 48, 256, (.05, .05, .05), 0, .9, 0, (1, .60, .27))
k = Cell(3); k.r(0, 0, C, C, STEEL, .9); k.r(40, 120, 472, 512, OLIVE, .4, .45, .2); k.r(252, 120, 260, 512, DARK, 0); k.r(210, 300, 240, 330, (.6, .6, .6), .9, .7, 1); k.r(150, 40, 362, 84, (.9, .8, .6), 1, .5, 0, (1.6, 1.15, .7))
for i in (4, 5): # windows, lit and dark
    k = Cell(i); k.r(0, 0, C, C, STEEL, .9, .4)
    for x in (24, 270):
        for y in (24, 190, 356): k.r(x, y, x + 218, y + 132, (.03, .035, .04), .1, .93, 0, None if i == 5 else np.array([1, .66, .33]) * rng.uniform(.55, 1.1))
    if i == 4: k.r(24, 24, 242, 90, (.03, .03, .03), .1, .5, 0, (.35, .22, .11))
k = Cell(6); k.r(0, 0, C, C, STEEL, .9, .4) # band of glass
for j, x in enumerate(range(12, C, 100)): k.r(x, 60, x + 88, 450, (.03, .035, .04), .1, .93, 0, np.array([1, .70, .38]) * (0, .9, .7, 0, 1)[j])
k = Cell(7); k.r(0, 0, C, C, STEEL, .8); slats(k, 40, 40, 472, 472, (.2, .2, .19), 36)
def plate(i, c): k = Cell(i); k.r(0, 0, C, C, np.array(c) * .6, .2); k.r(14, 14, 498, 498, c, .6, .4); return k
plate(8, (.72, .70, .64)); Cell(8).r(14, 14, 498, 130, (.62, .07, .04)); text(8, (.06, .06, .06))
for i in (9, 10, 15): plate(i, SAND); text(i, (.10, .10, .08))
plate(11, OLIVE); text(11, (.75, .72, .60))
k = Cell(12); k.r(0, 0, C, C, DARK, .5); stripes(k, 0, 0, C, C)
k = Cell(13); k.r(0, 0, C, C, (.42, .41, .38), .9, .2); k.r(56, 56, 456, 512, OLIVE, .3, .45, .4) # blast door
for y in (110, 250, 390): k.r(56, y, 456, y + 40, np.array(OLIVE) * .8, .9)
for x in (90, 390): k.r(x, 90, x + 34, 480, STEEL, 1, .5, .6)
stripes(k, 56, 470, 456, 512)
k = Cell(14); k.r(0, 0, C, C, (.55, .55, .52), .7, .4) # air conditioner
yy, xx = np.mgrid[0:C, 0:C]; rr = np.hypot(xx - 256, yy - 256)
q = (slice(k.y, k.y + C), slice(k.x, k.x + C)); fan = rr < 210
col[q][fan] = .06; hgt[q][fan] = 0; ring = fan & ((rr // 18 % 2) < 1); col[q][ring] = .33; hgt[q][ring] = .6
drip = np.clip(1 - .35 * smooth(rng.random((64, N)).repeat(32, 0), 7) * (np.arange(N) % C / C)[:, None], 0, 1)
col *= (np.clip(dirt, .5, 1.3) ** 1.4 * drip)[:, :, None]
save("BaseParts.png", col ** (1 / 2.2)); save("BaseParts_Normal.png", normal(smooth(hgt, 3), 3.0)); save("BaseParts_Emissive.jpg", lit.clip(0, 1) ** (1 / 2.2))
save("BaseParts_Mask.png", np.dstack([met, np.ones((N, N)), np.ones((N, N)), np.clip(shi * np.where(shi > .8, 1, dirt), 0, 1)]))

# ---- The sky: a photograph of a sunset from the horizon up, mountains and a far skyline in front of it
W, UP, DOWN = 8192, 90, 8; DEG = W / 360; H = int((UP + DOWN) * DEG) // 4 * 4
hdr = load(SRC + "/sky/belfast.hdr"); h2 = hdr.shape[0] // 2
sun = np.unravel_index(hdr.sum(2).argmax(), hdr.shape[:2])[1] / hdr.shape[1]
hdr = np.roll(hdr[:h2], int((.5 - sun) * hdr.shape[1]), 1) # the sun goes to the middle
b = oi.ImageBuf(oi.ImageSpec(hdr.shape[1], h2, 3, oi.FLOAT)); b.set_pixels(b.roi, hdr.copy()); hz = int(UP * DEG)
sky = oi.ImageBufAlgo.resize(b, roi=oi.ROI(0, W, 0, hz, 0, 1, 0, 3)).get_pixels(oi.FLOAT)
low = np.exp(-(UP - np.arange(hz) / DEG) / 17)[:, None, None] # golden near the horizon
sky = np.maximum(sky, 0) * .34 * (np.array([1.0, .84, .80]) * (1 - low) + np.array([1.85, .92, .40]) * low)
sky = 1 - np.exp(-sky) # film: the sun may burn out, the clouds may not
haze = smooth(np.tile(sky[int(hz - 3 * DEG):hz].mean(0)[None], (8, 1, 1)), 7)[4]; haze = np.stack([np.convolve(np.r_[haze[-200:, i], haze[:, i], haze[:200, i]], np.ones(401) / 401, "valid") for i in range(3)], 1)
haze = haze * np.array([.62, .46, .36]) # the land is darker than the air
img = np.concatenate([sky, np.tile(haze[None] * .55, (H - hz, 1, 1))])
el = UP - np.arange(H) / DEG
def layer(top, mix, dark):
    m = np.clip((top[None] - el[:, None]) * DEG, 0, 1)[:, :, None]; c = haze * (1 - mix) + np.array(dark) * mix
    img[:] = img * (1 - m) + c[None] * m
layer(1.2 + 2.6 * noise(W, 60, 1) ** 1.3 + .12 * noise(W, 900, 2), .38, (.16, .12, .17))
layer(.6 + 1.5 * noise(W, 90, 3) + .10 * noise(W, 900, 4), .60, (.12, .085, .10))
top = np.full(W, .28) + .1 * noise(W, 300, 5); lamps = []
def bump(x, w, h):
    i = np.arange(int(x), int(x + w)) % W; top[i] = np.maximum(top[i], h)
for x in np.arange(0, W, 26):
    if rng.random() < .72: bump(x + rng.uniform(0, 14), rng.uniform(12, 60), rng.uniform(.5, 1.3))
for _ in range(46): x = rng.uniform(0, W); h = rng.uniform(1.8, 4.2); bump(x, rng.uniform(4, 8), h); lamps.append((x + 2, h, (1, .12, .06))) # chimneys
for _ in range(22): x = rng.uniform(0, W); h = rng.uniform(1.8, 3.4); bump(x, 3, h * 1.15); bump(x - 7, 17, h * .92); lamps.append((x, h * 1.15, (1, .12, .06))) # masts, towers
for _ in range(16): # radar domes
    x, r = rng.uniform(0, W), rng.uniform(18, 38)
    for j in range(-int(r), int(r)): bump(x + j, 1, .75 + np.sqrt(r * r - j * j) / DEG)
for _ in range(14): # cranes
    x, h, w = rng.uniform(0, W), rng.uniform(2.0, 3.2), rng.uniform(50, 100); bump(x, 4, h)
    m = (np.arange(int(x - w * .3), int(x + w)) % W)[None], (hz - int(h * .9 * DEG) + np.arange(2))[:, None]; img[m[1], m[0]] = haze[m[0]] * .3
layer(top, .84, (.055, .042, .05))
for _ in range(900): lamps.append((rng.uniform(0, W), rng.uniform(.08, .6), (1, .62, .30)))
for x, h, c in lamps: y = int(hz - h * DEG); img[y:y + 2, int(x) % W] = c
g = np.exp(-((np.arange(W) - W / 2) / DEG / 16) ** 2)[None] * np.exp(-((el - 2) / 4.5) ** 2)[:, None] # the glow spills over the skyline
img = 1 - (1 - img) * (1 - g[:, :, None] * np.array([.40, .19, .05]))
save("Sunset.jpg", np.clip(img, 0, 1) ** (1 / 2.2), 94)
print("sky", W, H, "from", -DOWN, "to", UP)

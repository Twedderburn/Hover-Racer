# Normal and mask maps (metal, ambient occlusion, detail, smoothness) for every picture that has none, and the shared procedural noise.
# Blender: blender -b --factory-startup --python Art/make_realism.py
import bpy, os, zlib, struct, numpy as np
R = 'D:/Cowork/HoverRacer/Assets/Resources/'

def load(p):
    i = bpy.data.images.load(p); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'
    w, h = i.size; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i)
    return a.reshape(h, w, 4)

def save(p, a):  # rows run from the bottom up, as in Blender
    b = (np.clip(a[::-1], 0, 1) * 255 + .5).astype(np.uint8); h, w, c = b.shape
    raw = np.concatenate([np.zeros((h, 1), np.uint8), b.reshape(h, w * c)], 1).tobytes()
    k = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(p, 'wb').write(b'\x89PNG\r\n\x1a\n' + k(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6 if c == 4 else 2, 0, 0, 0)) + k(b'IDAT', zlib.compress(raw, 6)) + k(b'IEND', b''))

def blur(a, s):
    fy = np.fft.fftfreq(a.shape[0])[:, None]; fx = np.fft.rfftfreq(a.shape[1])[None]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * s) ** 2 * (fx * fx + fy * fy)), a.shape)

def noise(n, seed, slope=1.6, low=2, high=400, w=None):  # repeats without a seam
    w = w or n; rng = np.random.default_rng(seed); fy = np.fft.fftfreq(n)[:, None] * n; fx = np.fft.rfftfreq(w)[None] * w
    f = np.hypot(fx, fy); g = np.where((f >= low) & (f <= high), 1 / np.maximum(f, 1) ** slope, 0)
    a = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((n, w))) * g, (n, w)); return a / a.std()

def slope(h, k):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    m = np.sqrt(dx * dx + dy * dy); s = np.tanh(m) / np.maximum(m, 1e-6); return dx * s, dy * s  # no cliffs at the edge of a painted patch

def normal(h, k):
    dx, dy = slope(h, k); l = np.sqrt(dx * dx + dy * dy + 1)
    return np.stack([.5 - .5 * dx / l, .5 - .5 * dy / l, .5 + .5 / l], 2)

# name: strength of the relief
S = {'Sakura/': dict(Bark=5, Blossom=3, Bush=3, Tree=3, Lantern=3.5, Petals=2, Floor_Base=0),
     'Scenery/': dict(Asphalt=0, Boxes=2.5, Cedar=3, Coral=4, CoralB=4, CoralC=4, Fish=1.5, Forklift=2, Grass=0, Hazard=1, Kelp=2.5, Minka=4, Pallet=3.5, Reef=4,
                      Sand=0, Shrine=4, Shutter=2, Stacker=2, Steel=0, Truck=1.6, Van=1.2, Whale=2.5, WorkerA=2, WorkerB=2),
     'Car/': dict(Hayate_Rest=1.2, Kuma_Rest=1.2, Tetsu_Rest=1.2, Tsubame_Rest=1.2)}
for folder, names in S.items():
    for name, k in names.items():
        a = load(R + folder + name + '.png'); lum = a[..., :3] @ np.array([.3, .59, .11], np.float32); alpha = a[..., 3]
        if alpha.min() < .5:  # cut-outs: spread the colour under the see-through part, so its edge is not a ridge
            w = (alpha > .5).astype(np.float32); f = blur(lum * w, 6) / np.maximum(blur(w, 6), 1e-3); lum = np.where(w > 0, lum, f)
        fine = blur(lum, .8); mid = blur(lum, 5); wide = blur(lum, 18); out = name.replace('_Base', '').replace('_Rest', '')
        height = (fine - mid) + .7 * (mid - wide)
        if k: save(R + folder + out + '_Normal.png', normal(height, k * 2.2))
        if folder == 'Car/': continue
        ao = np.clip(1 - 2.6 * np.clip(wide - fine, 0, 1) - 1.6 * np.clip(mid - fine, 0, 1), 0, 1)
        grain = noise(lum.shape[0], len(name) * 7 + int(k * 10), 1.1, 3, 300, lum.shape[1])
        smooth = np.clip(.5 + .13 * grain + 1.4 * (fine - wide), 0, 1)
        save(R + folder + out + '_Mask.png', np.stack([np.zeros_like(ao), ao, np.ones_like(ao), smooth], 2)); print('OK', out, round(ao.mean(), 2), round(smooth.std(), 2), flush=True)

os.makedirs(R + 'Noise', exist_ok=True)
n = 1024; big = noise(n, 1, 1.5, 3, 60); small = noise(n, 2, .6, 40, 420); h = .5 * big + .5 * small
dx, dy = slope(h, .22)
# HDRP detail map: colour, normal y, smoothness, normal x
save(R + 'Noise/Noise_Detail.png', np.stack([.5 + .07 * big + .035 * small, .5 - .5 * dy, .5 + .10 * big + .06 * small, .5 - .5 * dx], 2))
patch = noise(n, 3, 1.9, 1, 200); wear = noise(n, 4, 1.0, 6, 400)
save(R + 'Noise/Noise_Mask.png', np.stack([np.ones((n, n)), np.clip(.93 + .05 * patch, 0, 1), np.ones((n, n)), np.clip(.5 + .15 * patch + .08 * wear, 0, 1)], 2))
save(R + 'Noise/Noise_Normal.png', normal(noise(n, 5, 1.7, 3, 260), .10))
ring = noise(n, 6, 2.2, 5, 60); save(R + 'Noise/Water_Normal.png', normal(ring, .9)); print('OK noise')

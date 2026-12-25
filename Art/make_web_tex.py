# The cars' textures at web size. Per body: surface (metal, rough, shade), normal, glow, zones, rest. Per skin of the first car: base, surface.
import bpy, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, "..", "Assets", "Resources", "Car", "Show"); OUT = r"D:\Cowork\portfolio\img\hr\3d"
def load(path, n=1024):
    im = bpy.data.images.load(path); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4); bpy.data.images.remove(im)
    k = w // n; return a.reshape(n, k, n, k, 4).mean((1, 3)) if k > 1 else a
def save(name, rgb, q):
    h, w = rgb.shape[:2]; im = bpy.data.images.new("o", w, h); im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(np.dstack((rgb, np.ones((h, w), np.float32))).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, name + ".webp"); im.file_format = "WEBP"; im.save(quality=q); bpy.data.images.remove(im)
def surface(p): a = load(p); return np.dstack((a[..., 0], 1 - a[..., 3], a[..., 1]))
for ID in ("Car", "Hayate", "Tetsu", "Tsubame", "Kuma"):
    k = ID.lower(); f = lambda s: os.path.join(RES, ("Ryusei" if ID == "Car" else ID) + s + ".png")
    save(k + "-surface", surface(f("_Mask")), 82); save(k + "-normal", load(f("_Normal"), 2048)[..., :3], 84); save(k + "-glow", load(f("_Emissive"), 512)[..., :3], 80)
    if ID == "Car": save("car-0", load(f("_Base"), 2048)[..., :3], 82)
    else: save(k + "-zones", load(f("_Zones"), 2048)[..., :3], 82); save(k + "-rest", load(f("_Rest"), 2048)[..., :3], 78)
for s in ("Akatsuki", "Wangan", "Kitsune", "Sakura", "Matcha", "Koi", "Raijin", "Oni", "Seigaiha", "Kintsugi", "Vapor", "Ronin"):
    save("skin-" + s.lower(), load(os.path.join(RES, "Skins", s + "_Base.png"), 2048)[..., :3], 80); save("skin-" + s.lower() + "-surface", surface(os.path.join(RES, "Skins", s + "_Mask.png")), 80)

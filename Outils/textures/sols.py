"""Couches de sol du terrain à partir de matières Poly Haven (CC0) en 4K : couleur retouchée, relief, masque HDRP.
usage : sols.py <Resources/Textures> <cache>"""
import sys, os, json, io, urllib.request
import numpy as np
from PIL import Image
OUT, CACHE = sys.argv[1:3]
Image.MAX_IMAGE_PIXELS = None
# couche: (matière, saturation, teinte rvb, gamma, contraste)
SOLS = {
    "prairie": ("forrest_ground_01", .62, (1.02, .97, .84), 1.25, 1.1),
    "forest": ("forest_leaves_02", .6, (.92, .95, .9), 1.3, 1.1),
    "leaves": ("forest_leaves_03", .9, (1.08, 1.0, .92), 1.0, 1.05),
    "rock": ("rock_face_03", .38, (.96, 1.0, 1.03), 1.05, 1.15),
    "snow": ("snow_03", .7, (1.0, 1.0, 1.02), .8, 1.0),
}
def lire(u):
    return urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "asset-fetch/1.0"}), timeout=300).read()
def carte(a, j, k, res):
    p = f"{CACHE}/{a}_{k}_{res}.jpg"
    if not os.path.exists(p): open(p, "wb").write(lire(j[k][res]["jpg"]["url"]))
    return Image.open(p).convert("RGB")
os.makedirs(CACHE, exist_ok=True)
for nom, (a, sat, teinte, gam, con) in SOLS.items():
    j = json.loads(lire("https://api.polyhaven.com/files/" + a))
    c = np.asarray(carte(a, j, "Diffuse", "4k")).astype("f4") / 255
    if nom == "snow":       # neige : les creux de terre restent, le blanc est unifié
        g = c.mean(2); t = np.clip((g - .42) / .25, 0, 1)[..., None]
        c = c * (1 - t) + (.8 + .2 * g[..., None]) * t
    l = c @ np.array([.3, .59, .11], "f4")
    c = l[..., None] + (c - l[..., None]) * sat
    c = np.clip(c * np.array(teinte, "f4"), 0, 1) ** gam
    m = c.mean((0, 1)); c = np.clip(m + (c - m) * con, 0, 1)
    print(nom, a, "moyenne", (c.mean((0, 1)) * 255).round())
    Image.fromarray((c * 255).astype("u1")).save(f"{OUT}/T_{nom}.jpg", quality=93, subsampling=0); del c, l
    carte(a, j, "nor_gl", "4k").save(f"{OUT}/T_{nom}_nor.jpg", quality=95, subsampling=0)
    arm = np.asarray(carte(a, j, "arm", "2k")); h = np.asarray(carte(a, j, "Displacement", "2k").convert("L")).astype("f4")
    lo, hi = np.percentile(h, (1, 99)); h = np.clip((h - lo) / max(1, hi - lo) * 255, 0, 255).astype("u1")
    Image.fromarray(np.dstack([arm[..., 2] * 0, arm[..., 0], h, 255 - arm[..., 1]]), "RGBA").save(f"{OUT}/T_{nom}_mask.png")

"""Bardages et toitures à partir de matières Poly Haven (CC0) en 2K : couleur retouchée, relief, masque HDRP.
usage : facades.py <Resources/Textures> <cache>"""
import sys, os, json, urllib.request
import numpy as np
from PIL import Image
OUT, CACHE = sys.argv[1:3]; os.makedirs(CACHE, exist_ok=True)
def lire(u): return urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "asset-fetch/1.0"}), timeout=300).read()
M = {"W_bardage": ("weathered_plank_siding", 1.25, .85), "W_bardage_use": ("weathered_brown_planks", .95, .7), "R_bardeaux": ("grey_roof_01", .85, .9), "R_tuiles_mousse": ("roof_07", .85, .8)}
for nom, (a, gain, sat) in M.items():
    j = json.loads(lire("https://api.polyhaven.com/files/" + a))
    def carte(k):
        p = f"{CACHE}/{a}_{k}_2k.jpg"
        if not os.path.exists(p): open(p, "wb").write(lire(j[k]["2k"]["jpg"]["url"]))
        return Image.open(p).convert("RGB")
    c = np.asarray(carte("Diffuse")).astype("f4") / 255
    l = (c @ np.array([.3, .59, .11], "f4"))[..., None]
    c = np.clip((l + (c - l) * sat) * gain, 0, 1)
    print(nom, (c.mean((0, 1)) * 255).round())
    Image.fromarray((c * 255).astype("u1")).save(f"{OUT}/{nom}.jpg", quality=92, subsampling=0)
    carte("nor_gl").save(f"{OUT}/{nom}_nor.jpg", quality=94, subsampling=0)
    arm = np.asarray(carte("arm"))
    Image.fromarray(np.dstack([arm[..., 2] * 0, arm[..., 0], arm[..., 0] * 0 + 128, 255 - arm[..., 1]]), "RGBA").save(f"{OUT}/{nom}_mask.png")

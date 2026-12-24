"""Tôles peintes et rouille à partir de matières Poly Haven (CC0) en 2K : la peinture change de couleur, la rouille reste.
usage : metaux.py <Resources/Textures> <cache>"""
import sys, os, json, urllib.request
import numpy as np
from PIL import Image
OUT, CACHE = sys.argv[1:3]; os.makedirs(CACHE, exist_ok=True)
def lire(u): return urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "asset-fetch/1.0"}), timeout=300).read()
def carte(a, k):
    p = f"{CACHE}/{a}_{k}_2k.jpg"
    if not os.path.exists(p): open(p, "wb").write(lire(json.loads(lire("https://api.polyhaven.com/files/" + a))[k]["2k"]["jpg"]["url"]))
    return Image.open(p).convert("RGB")
def sortir(nom, a, c, rouille, metal):
    Image.fromarray((np.clip(c, 0, 1) * 255).astype("u1")).save(f"{OUT}/{nom}.jpg", quality=92, subsampling=0)
    carte(a, "nor_gl").save(f"{OUT}/{nom}_nor.jpg", quality=94, subsampling=0)
    arm = np.asarray(carte(a, "arm")).astype("f4") / 255
    m = np.dstack([metal * (1 - rouille), arm[..., 0], np.ones_like(rouille) * .5, np.clip(1 - arm[..., 1], .05, .8)])
    Image.fromarray((m * 255).astype("u1"), "RGBA").save(f"{OUT}/{nom}_mask.png")
a = "rusty_metal_sheet"
c = np.asarray(carte(a, "Diffuse")).astype("f4") / 255
s = (c.max(2) - c.min(2)) / c.max(2).clip(.01)
chaud = (c[..., 0] - c[..., 2]) / c.max(2).clip(.01)
r = np.clip((chaud - .4) / .28, 0, 1)
g = c.mean(2); g = g / g.mean()
for nom, teinte, metal in (("M_metal", (.5, .51, .5), .75), ("M_peint_rouge", (.36, .075, .05), 0), ("M_peint_blanc", (.72, .71, .66), 0), ("M_peint_jaune", (.62, .4, .07), 0), ("M_peint_vert", (.17, .23, .16), 0)):
    p = np.array(teinte, "f4") * (g[..., None] ** 1.3)
    # poussière claire là où la tôle d'origine est usée
    use = np.clip((g - 1.08) / .3, 0, 1)[..., None] * .3
    p = p * (1 - use) + use * np.array((.55, .52, .46))
    rou = np.array((.31, .165, .085), "f4") * (g[..., None] ** 1.6)
    sortir(nom, a, p * (1 - r[..., None]) + rou * r[..., None], r, metal)
a = "rust_coarse_01"
c = np.asarray(carte(a, "Diffuse")).astype("f4") / 255
sortir("M_rouille", a, c * np.array((.95, .92, .95)), np.ones(c.shape[:2], "f4"), 0)
# conteneurs : tôle ondulée peinte, coulures de rouille d'origine, trois couleurs de peinture
a = "rusty_painted_metal"
c = np.asarray(carte(a, "Diffuse")).astype("f4") / 255
g = c.mean(2); p = np.clip((c[..., 0] - c[..., 2] - .12) / .12, 0, 1)[..., None]      # 1 = peinture
g = g[..., None] / g.mean()
for nom, t in (("M_cont_rouge", (.4, .15, .1)), ("M_cont_bleu", (.12, .22, .29)), ("M_cont_vert", (.2, .27, .19))):
    sortir(nom, a, (np.array(t, "f4") * g) * p + c * np.array((.8, .75, .72)) * (1 - p), 1 - p[..., 0], 0)

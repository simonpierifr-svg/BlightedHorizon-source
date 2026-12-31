"""taches24.py : retire les grosses taches qui se répètent (tôles peintes, métal).
Deux zones sont recouvertes par un morceau calme de la même image, au même endroit dans la couleur, le relief et le masque."""
import sys, os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
T = sys.argv[1]
def lire(f): im = Image.open(f); return np.asarray(im).astype("f4"), im.mode
def ecrire(f, a, m):
    kw = dict(quality=95, subsampling=0) if f.endswith("jpg") else {}
    Image.fromarray(np.clip(a + .5, 0, 255).astype("u1"), m).save(f, **kw)
def bruit(n, s, g): a = gaussian_filter(np.random.default_rng(g).standard_normal((n, n)).astype("f4"), s, mode="wrap"); return a / a.std()
def ellipse(n, cx, cy, rx, ry, g):
    y, x = np.mgrid[:n, :n] / n; dx = (x - cx + .5) % 1 - .5; dy = (y - cy + .5) % 1 - .5
    return np.clip((1.12 + .06 * bruit(n, n / 40, g) - np.hypot(dx / rx, dy / ry)) / .22, 0, 1)
def fichiers(b): return [f for q in ("", "_nor", "_mask") for e in ("jpg", "png") if os.path.exists(f := f"{T}/{b}{q}.{e}")]
for b in ("M_metal", "M_peint_blanc", "M_peint_jaune", "M_peint_rouge", "M_peint_vert", "M_tole_grise", "M_tole_verte"):
    for f in fichiers(b):
        a, m = lire(f); n = a.shape[0]
        # (centre, rayons, décalage de la source) : le décalage est un multiple du pas des ondes pour les tôles
        for k, (cx, cy, rx, ry, sx, sy) in enumerate(((.84, .165, .21, .16, 0, .5), (.17, .15, .2, .15, .0, .42))):
            w = ellipse(n, cx, cy, rx, ry, k); w = w[..., None] if a.ndim == 3 else w
            a = a * (1 - w) + np.roll(a, (-int(sy * n), -int(sx * n)), (0, 1)) * w
        ecrire(f, a, m)
    print(b, [os.path.basename(f) for f in fichiers(b)])

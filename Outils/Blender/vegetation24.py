"""Écorce du pin mort : bois gris fendu dans le fil, avec de l'écorce encore accrochée par larges plaques.
Remplace en place pin_mort_trunk_diff.png et pin_mort_trunk_nor.png (256 x 1024, mêmes noms, mêmes .meta).
Les plaques viennent de l'écorce du pin sylvestre déjà dans le projet ; le reste est calculé et se raccorde sur les quatre bords.
Usage : /home/user/bpyenv/bin/python vegetation24.py </dev/null"""
import os
import numpy as np
from PIL import Image

V = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Vegetation')
L, H = 256, 1024
g = np.random.default_rng(24)
fu, fv = np.meshgrid(np.fft.fftfreq(L), np.fft.fftfreq(H))


def bruit(su, sv):
    """Bruit périodique, flou de su pixels en largeur et sv dans le fil ; moyenne 0, écart type 1."""
    n = np.fft.ifft2(np.fft.fft2(g.standard_normal((H, L))) * np.exp(-2 * np.pi ** 2 * ((fu * su) ** 2 + (fv * sv) ** 2))).real
    return (n - n.mean()) / n.std()


def lisse(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


fil = 0.75 * bruit(0.6, 22) + 0.5 * bruit(1.3, 50) + 0.35 * bruit(5, 110)     # le tronc ne reçoit qu'une soixantaine de pixels de tour : traits larges et francs
# fentes : lignes de niveau d'un bruit très étiré, plus ou moins ouvertes selon l'endroit
ouvert = lisse(-0.6, 1.4, bruit(14, 60))
fente = np.zeros((H, L))
for su, sv, e in ((3.2, 80, 0.2), (2, 45, 0.16)):
    n = bruit(su, sv)
    fente = np.maximum(fente, (1 - lisse(0.3, 1, np.abs(n) / (e * (0.35 + ouvert)))) * (0.25 + 0.75 * ouvert))
gros = bruit(26, 70)
bois = np.array([113, 104, 92.]) * (1 + 0.15 * fil + 0.13 * bruit(1.1, 3.5) + 0.06 * gros)[..., None]
bois += np.array([9, 1, -9.]) * bruit(18, 40)[..., None]                      # zones plus rousses ou plus grises
bois *= (1 - 0.74 * fente)[..., None]
# trous d'insectes et piqûres
trou = np.zeros((H, L))
for _ in range(70):
    x, y, r = g.integers(L), g.integers(H), g.uniform(0.7, 1.7)
    dx = np.abs(np.arange(L) - x); dy = np.abs(np.arange(H) - y)
    trou = np.maximum(trou, 1 - lisse(r * 0.7, r * 1.3, np.hypot(np.minimum(dx, L - dx)[None], np.minimum(dy, H - dy)[:, None] * 0.7)))
bois *= (1 - 0.6 * trou)[..., None]

photo = Image.open(os.path.join(V, 'pin_sylvestre', 'pin_sylvestre_trunk_diff.png')).convert('RGB').resize((L, H // 4), Image.LANCZOS)
ecorce = np.tile(np.asarray(photo, float), (4, 1, 1)) * (0.92 + 0.1 * bruit(30, 70))[..., None]
relief = ecorce.mean(2) - np.asarray(Image.fromarray(ecorce.mean(2)).resize((8, 32), Image.BOX).resize((L, H), Image.BICUBIC)); relief = (relief - relief.mean()) / relief.std()
m = bruit(9, 48) + 0.42 * bruit(3, 7) - 0.12 * relief
plaque = lisse(-0.72, -0.6, m)
ombre = lisse(-1.05, -0.72, m) * (1 - plaque)                                    # le bois est plus sombre au bord des plaques
c = bois * (1 - 0.35 * ombre)[..., None] * (1 - plaque)[..., None] + (ecorce * 0.62 + np.array([52, 43, 36.])) * (1 + 0.16 * relief)[..., None] * plaque[..., None]
h = (0.32 * fil + 0.4 * bruit(1.1, 4) - 2.3 * fente - 1.3 * trou) * (1 - plaque) + (2.6 + 0.85 * relief) * plaque
Image.fromarray(np.dstack([np.clip(c, 0, 255), np.full((H, L), 255.)]).round().astype(np.uint8), 'RGBA').save(os.path.join(V, 'pin_mort', 'pin_mort_trunk_diff.png'), optimize=True)
du = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2
dv = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) / 2 * 0.7
n = np.dstack([-0.95 * du, -0.95 * dv, np.ones((H, L))]); n /= np.linalg.norm(n, axis=2)[..., None]
Image.fromarray(np.dstack([n * 127.5 + 127.5, np.full((H, L), 255.)]).round().astype(np.uint8), 'RGBA').save(os.path.join(V, 'pin_mort', 'pin_mort_trunk_nor.png'), optimize=True)
print('écorce du pin mort refaite')

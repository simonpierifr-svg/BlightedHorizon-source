# F_concrete : cœur de béton cassé (gravats, chapes, tranches des murs en ruine), d'après la photo CC0 « concrete_debris ».
# Usage : python beton_casse.py <couleur.jpg> <normale_gl.jpg> <dossier Textures>
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
c = np.asarray(Image.open(sys.argv[1]).convert('RGB').resize((1024, 1024), Image.LANCZOS)).astype('f4')
n = np.asarray(Image.open(sys.argv[2]).convert('RGB').resize((1024, 1024), Image.LANCZOS)).astype('f4') / 127.5 - 1
g = c.mean(2, keepdims=True); c = g + (c - g) * .45                       # briques rouges éteintes
f = gaussian_filter(g[..., 0], 110, mode='wrap'); c *= (f.mean() / f)[..., None] ** .8     # pas de grande tache répétée
c = (c - c.mean((0, 1))) * 1.25 + np.array([107, 104, 96])
n[..., :2] = (n[..., :2] - n[..., :2].mean((0, 1))) * 1.3; q = np.hypot(n[..., 0], n[..., 1]); n[..., :2] *= np.minimum(1, .9 / (q + 1e-6))[..., None]; n[..., 2] = np.sqrt(1 - (n[..., :2] ** 2).sum(2))
a = np.full((1024, 1024, 1), 255.)
for nom, v in (('F_concrete', c), ('F_concrete_nor', n * 127.5 + 127.5)):
    Image.fromarray(np.clip(np.concatenate([v, a], 2) + .5, 0, 255).astype('u1'), 'RGBA').save(f'{sys.argv[3]}/{nom}.png')

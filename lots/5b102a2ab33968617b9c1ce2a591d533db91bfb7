"""Tenues unies à partir des uniformes camouflés : le motif est effacé, les plis, coutures et l'usure restent.
tenues.py <Resources/Characters>"""
import sys, numpy as np
from PIL import Image
from scipy import ndimage as nd
P = sys.argv[1]
TENUES = {  # variante : (modèle, couleur tissu, couleur sangles/cuir, usure)
 "noir": ("Soldat_Mercenaire", (34, 35, 38), (24, 24, 26), .25),
 "brun": ("Soldat_Mercenaire", (76, 65, 54), (52, 40, 30), .8),
 "gris": ("Soldat_Mercenaire", (84, 88, 92), (46, 44, 42), .7),
 "bleu": ("Soldat_Garde", (54, 57, 62), (50, 42, 34), .8),
 "ocre": ("Soldat_Garde", (96, 84, 66), (58, 44, 32), .8),
 "vert": ("Soldat_Garde", (66, 70, 56), (54, 46, 34), .6),
 "terre": ("Soldat_Garde", (80, 62, 48), (48, 38, 30), .8),
 "ardoise": ("Soldat_Garde", (72, 74, 76), (44, 40, 36), .7)}
if len(sys.argv) > 2: TENUES = {k: TENUES[k] for k in sys.argv[2].split(",")}
PEAU = {"Soldat_Garde": ("m1", "m5"), "Soldat_Mercenaire": ("m1",)}
MATS = {"Soldat_Garde": ("m0", "m2", "m3", "m4"), "Soldat_Mercenaire": ("m0", "m2", "m3")}
r = np.random.RandomState(4)
def bruit(n, s): a = nd.gaussian_filter(r.randn(n, n), s, mode="wrap"); return (a - a.min()) / np.ptp(a)
for v, (mod, tissu, cuir, usure) in TENUES.items():
    for m in MATS[mod]:
        a = np.asarray(Image.open(f"{P}/{mod}_{m}_diff.png").convert("RGB")).astype("f4") / 255; n = a.shape[0]
        L = a.max(2) * .5 + a.mean(2) * .5
        sat = (a.max(2) - a.min(2)) / (a.max(2) + 1e-3)
        # taches noires du camouflage : rebouchées par le tissu voisin
        dur = nd.gaussian_filter(((sat < .34) & (nd.uniform_filter(L, 41) < .17)).astype("f4"), 4)
        ferme = nd.gaussian_filter(nd.grey_closing(L, 31), 3)
        tache = nd.binary_opening((nd.uniform_filter(L, 5) < .6 * ferme) & (dur < .45), iterations=4)  # les coutures, fines, restent
        t = nd.gaussian_filter(nd.binary_dilation(tache, iterations=7).astype("f4"), 1.5) * (0 if mod == "Soldat_Garde" and m == "m2" else 1)
        L = L * (1 - t) + ferme * .8 * t
        fond = nd.median_filter(L[::4, ::4], 15); fond = nd.zoom(nd.gaussian_filter(fond, 2), 4, order=1)[:n, :n]
        moy = nd.uniform_filter(L, 9)
        # camouflage : on divise par la teinte locale (motif) ; sangles et cuir : zones peu saturées et sombres
        detail = np.clip(L / (moy + .02), .45, 1.6) ** .8
        grand = np.clip((fond + .06) / (np.median(fond) + .06), .55, 1.35) ** .5
        sombre = nd.gaussian_filter(((sat < .34) & (fond < .2)).astype("f4"), 3)[..., None].clip(0, 1)
        c = np.array(tissu) / 255 * (1 - sombre) + np.array(cuir) / 255 * sombre
        o = c * detail[..., None] * grand[..., None] * 1.05
        sale = bruit(n, 38) * .6 + bruit(n, 9) * .4
        k = (np.clip((sale - .5) * 4, 0, 1) * .35 * usure)[..., None]
        o = o * (1 - k) + np.array((.16, .125, .09)) * k
        o *= 1 + (nd.gaussian_filter(r.randn(n, n), .7)[..., None]) * .05
        Image.fromarray((o.clip(0, 1) * 255).astype("u1")).save(f"{P}/{mod}_{m}_diff_{v}.jpg", quality=90)
    print(v, mod)

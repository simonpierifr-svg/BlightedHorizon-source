"""Matières refaites : toit, intérieurs, murs, salissures. Couleur, relief et masque sortent ensemble et se raccordent.
  murs24.py <photos> <sortie> nom...     photos : dossier des images Poly Haven CC0 (<nom>_<d|n|a>_<1k|2k>.jpg)
Masque : rouge métal (0 partout), vert occlusion, alpha lissé. Unités : mètres. La taille couverte est donnée dans chaque fonction."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, distance_transform_edt, map_coordinates
Image.MAX_IMAGE_PIXELS = None
PH = OUT = None
ICI = os.path.dirname(os.path.abspath(__file__)); TEX = os.path.join(ICI, "../../Assets/Resources/Textures")

# ---------------------------------------------------------------- outils
def flou(a, s): return gaussian_filter(a, (s, s) + (0,) * (a.ndim - 2) if np.isscalar(s) else s, mode="wrap")
def pente(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
def mel(a, b, k): return a * (1 - k) + b * k
def V(*c): return np.array(c, "f4")

def nuage(n, cyc, g, oct=5, gain=.55, h=None):
    """bruit doux raccordable, moyenne 0, écart type 1 ; cyc : motifs par côté (x, y)"""
    cx, cy = (cyc, cyc) if np.isscalar(cyc) else cyc; h = h or n; r = np.random.default_rng(g); s = np.zeros((h, n), "f4"); a = 1.
    for o in range(oct):
        kx, ky = max(1, round(cx * 2 ** o)), max(1, round(cy * 2 ** o))
        if kx > n or ky > h: break
        G = r.random((ky, kx), dtype="f4"); p = 3; G = np.pad(G, p, mode="wrap"); W, H = round(n * (kx + 2 * p) / kx), round(h * (ky + 2 * p) / ky)
        q = np.asarray(Image.fromarray(G).resize((W, H), Image.BICUBIC)); x, y = round(p * n / kx), round(p * h / ky); s += a * (q[y:y + h, x:x + n] - .5); a *= gain
    s -= s.mean(); return s / s.std()

def grain(n, g, s=.7, h=None): a = flou(np.random.default_rng(g).standard_normal((h or n, n)).astype("f4"), s); return a / a.std()

def relief(h, L, f=1.):
    """pentes xy (convention OpenGL) d'une hauteur en mètres sur L mètres"""
    d = L / h.shape[1]; return np.stack([-(np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * d) * f, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * d) * f], -1).astype("f4")

def photo(n, c, t=None):
    p = next(q for q in (f"{PH}/{n}_{c}_2k.jpg", f"{PH}/{n}_{c}_1k.jpg") if os.path.exists(q)); im = Image.open(p).convert("RGB")
    if t: im = im.resize((t, t), Image.LANCZOS)
    return np.asarray(im).astype("f4") / 255

def refaire(n, m, L, N, g, graine, plat=.8, net=2.6, veto=0., miroir=True, grand=1.):
    """recompose une photo de m mètres sur L mètres avec des morceaux pris partout : couleur 3, pentes 2, occlusion, rugosité"""
    t = max(8, round(m * grand / L * N)); a = photo(n, "d", t); b = photo(n, "n", t) * 2 - 1; k = photo(n, "a", t); r = np.random.default_rng(graine)
    if plat: l = flou(a.mean(2), t * .08); a = a * (l.mean() / l)[..., None] ** plat
    b = b[..., :2] / np.maximum(b[..., 2:], .3); b -= b.mean((0, 1)); S = np.concatenate([a, b, k[..., :2]], 2).astype("f4"); q8 = np.asarray(Image.fromarray(a.mean(2)).resize((96, 96), Image.BOX)); ec = np.abs(q8 - np.median(q8)) / (q8.std() + 1e-4)
    som = np.zeros((N, N, 7), "f4"); po = np.full((N, N), 1e-12, "f4"); pas = N / g; w = int(1.5 * pas); u = np.arange(-w, w).astype("f4"); D = nuage(N, g * 3, graine + 1, 4) * pas * .13
    for j in range(g * g):
        cx, cy = int((j % g + .5 + r.uniform(-.35, .35)) * pas), int((j // g + .5 + r.uniform(-.35, .35)) * pas); best = None
        for o in r.integers(0, t, (24 if veto else 1, 2)):
            i, jj = ((o[1] + u[::16]) * 96 / t).astype(int) % 96, ((o[0] + u[::16]) * 96 / t).astype(int) % 96; e = ec[np.ix_(i, jj)]; z = (e ** 3).mean()
            if best is None or z < best[0]: best = (z, o)
        ox, oy = best[1]; mi = miroir and r.random() < .5; sx = ((-u if mi else u) + ox).astype(int) % t; sy = (u + oy).astype(int) % t; v = S[np.ix_(sy, sx)]
        if mi: v = v * V(1, 1, 1, -1, 1, 1, 1)
        G = np.ix_((cy + u.astype(int)) % N, (cx + u.astype(int)) % N); d2 = (u[None] + D[G]) ** 2 + (u[:, None] + D[G].T[:1] * 0 + np.roll(D, 97, 0)[G]) ** 2
        p = np.exp(-net * d2 / pas ** 2 * 1.6 + 3 * (v[..., :3].mean(2) - .5)) * np.clip((w - np.sqrt(d2)) / 12, 0, 1); som[G] += v * p[..., None]; po[G] += p
    som /= po[..., None]; return som[..., :3], som[..., 3:5], som[..., 5], som[..., 6]

def ton(c, moy, sat=1., con=1.):
    """ramène la couleur moyenne à moy (0-255) ; sat : couleur gardée ; con : contraste"""
    g = c.mean(2, keepdims=True); c = g + (c - g) * sat; return np.clip((c - c.mean((0, 1))) * con + V(*moy) / 255, .01, 1)

def lignes(n, L, traits, larg=2):
    """distance (m) et largeur (m) à des traits [(points m, largeur m)], sur le tore"""
    im = Image.new("F", (n, n), 0); d = ImageDraw.Draw(im); k = n / L
    for pts, w in traits:
        q = np.array(pts) * k; o = np.floor(q.min(0) / n).astype(int), np.floor(q.max(0) / n).astype(int)
        for x in range(o[0][0], o[1][0] + 1):
            for y in range(o[0][1], o[1][1] + 1): d.line([(a - x * n, b - y * n) for a, b in q], fill=float(w), width=1)
    a = np.asarray(im); B = min(n // 4, 160); p = np.pad(a, B, mode="wrap"); D, (i, j) = distance_transform_edt(p <= 0, return_indices=True); return (D * L / n)[B:-B, B:-B].astype("f4"), p[i, j][B:-B, B:-B].astype("f4")

def fissure(r, x, y, a, lg, w, pas=.012, tourne=.5, fourche=.012, prof=0):
    p = [(x, y)]; T = []; c = a
    for i in range(int(lg / pas)):
        if i % 8 == 0: c = a + r.normal(0, tourne)
        q = c + r.normal(0, .3); x += pas * math.cos(q); y += pas * math.sin(q); p.append((x, y))
        if prof < 2 and r.random() < fourche: T += fissure(r, x, y, a + r.choice([-1, 1]) * r.uniform(.5, 1.2), lg * r.uniform(.15, .4), w * .65, pas, tourne, fourche, prof + 1)
    return T + [(p, w)]

def aureoles(n, L, r, liste, g, bruit=.35, cyc=9):
    """taches d'eau séchée : (voile intérieur, liseré), le liseré est net dehors, fondu dedans, plus ou moins marqué"""
    v = np.zeros((n, n), "f4"); l = np.zeros((n, n), "f4"); y, x = np.mgrid[:n, :n].astype("f4") * L / n
    for i, (cx, cy, R) in enumerate(liste):
        dx = (x - cx + L / 2) % L - L / 2; dy = (y - cy + L / 2) % L - L / 2; b = nuage(n, cyc, g + i, 5) * bruit * .5; f = np.hypot(dx * r.uniform(.8, 1.25), dy) / R + b * .5; force = pente(nuage(n, cyc * .5, g + 50 + i, 3), -1.2, .8)
        for k, e in ((1., 1.), (r.uniform(.62, .8), .5), (r.uniform(.35, .5), .3)):
            s = (k - f) * R; l = np.maximum(l, e * force * np.exp(np.where(s > 0, -s / .018, s / .003))); v = np.maximum(v, e * pente(s, -.002, .006) * .5 * (.5 + .5 * np.exp(-np.maximum(s, 0) / .12)))
    return v, l

def ecrire(nom, coul, nxy, ao=None, lisse=None, ext="png", rgba=False, rgba_nor=None, taille_masque=None):
    u8 = lambda x: np.clip(np.asarray(x) * 255 + .5, 0, 255).astype("u1"); h, w = coul.shape[:2]; q = np.sqrt((nxy ** 2).sum(2, keepdims=True)); nxy = nxy - nxy.mean((0, 1)); z = 1 / np.sqrt(1 + (nxy ** 2).sum(2)); nor = np.stack([nxy[..., 0] * z, nxy[..., 1] * z, z], -1) * .5 + .5; op = np.full((h, w, 1), 255, "u1")
    c = u8(coul); nn = u8(nor); rgba_nor = rgba if rgba_nor is None else rgba_nor; os.makedirs(OUT, exist_ok=True)
    kw = dict(quality=93, subsampling=0) if ext == "jpg" else {}
    Image.fromarray(np.concatenate([c, op], 2) if rgba else c).save(f"{OUT}/{nom}.{ext}", **kw); Image.fromarray(np.concatenate([nn, op], 2) if rgba_nor else nn).save(f"{OUT}/{nom}_nor.{ext}", **kw)
    if lisse is not None: Image.fromarray(np.stack([np.zeros((h, w), "u1"), u8(ao), np.zeros((h, w), "u1"), u8(lisse)], -1), "RGBA").save(f"{OUT}/{nom}_mask.png")
    print(nom, coul.shape[:2], "moyenne", (coul.mean((0, 1)) * 255).round(), "pente", nxy.std().round(3), flush=True)

# ---------------------------------------------------------------- intérieurs
def I_lino(L=3.0, N=2048, n=10):
    """dalles de vinyle de 30 cm en damier, cire jaunie, traînées de semelles, coins cassés"""
    r = np.random.default_rng(4); y, x = np.mgrid[:N, :N].astype("f4") / N * n; i, j = x.astype(int), y.astype(int); u, v = x - i, y - j; sens = r.random((n, n)) < .5; S = sens[j, i]
    dam = ((i + j) % 2).astype("f4"); val = (1 + r.normal(0, .045, (n, n)))[j, i].astype("f4"); dec = r.integers(0, N, (n, n))
    A = nuage(N, (26, 90), 1, 4, .7); vein = np.where(S, A, A.T); A2 = nuage(N, (90, 300), 2, 3, .8); fin = np.where(S, A2, A2.T)
    c = mel(V(.585, .555, .48), V(.36, .385, .345), dam[..., None]) * val[..., None]
    c = c * (1 + .035 * vein + .035 * fin)[..., None]; ecl = pente(vein * .6 + fin * .8, 1.1, 1.9)[..., None]; c = mel(c, mel(V(.68, .65, .58), V(.52, .54, .49), dam[..., None]), ecl * .4); c = mel(c, c * .72, pente(-vein * .4 - fin * .8, 1.2, 2.1)[..., None] * .6)
    b = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)) * L / n  # distance au joint, m
    gros = nuage(N, 9, 5, 6); moy = nuage(N, 23, 6, 5); pt = grain(N, 7, .8)
    # coins et bords cassés : colle noire
    cas = np.full((N, N), -1., "f4")
    for k in range(11):
        cx, cy = r.integers(0, n, 2); cu, cv = r.integers(0, 2, 2); a = r.uniform(.6, 1.7); R = r.uniform(.06, .24); d = np.abs(u - cu) * a + np.abs(v - cv) / a  # éclat droit, en coin
        cas = np.maximum(cas, np.where((i == cx) & (j == cy), R + .014 * moy + .006 * pt * .3 - d, -1))
    trou = pente(cas, 0, .008); colle = V(.13, .115, .095) * (1 + .3 * moy + .15 * pt)[..., None]; colle = mel(colle, V(.34, .32, .28), pente(moy + .5 * gros, .4, 1.4)[..., None] * .8)
    # fentes dans quelques dalles
    T = []
    for k in range(9): cx, cy = r.uniform(0, L, 2); T += fissure(r, cx, cy, r.uniform(0, 6.3), r.uniform(.1, .3), .0011, tourne=.25)
    d, w = lignes(N, L, T); fen = np.exp(-(d / np.maximum(w, 1e-4)) ** 2) * (w > 0)
    # crasse : dans les joints, en plaques fines, passage usé
    joint = np.exp(-(b / .0011) ** 2); bord = np.exp(-b / .012) * pente(moy + .4 * gros, -1., 1.2)
    sale = pente(gros * .7 + moy * .45 + pt * .22, .1, 2.1); us = pente(-gros * .8 + moy * .3, .3, 1.8)
    c = mel(c, c.mean(2, keepdims=True) * V(1.04, 1.01, .95), .25); c = mel(c, c * V(.9, .8, .6), (.3 + .25 * pente(gros, -.5, 2))[..., None]); c = mel(c, V(.2, .175, .14), (.4 * sale + .5 * bord * .8)[..., None] * .75); c = mel(c, c * 1.13, us[..., None] * .8)
    tr = np.zeros((N, N), "f4")  # semelles : arcs sombres
    im = Image.new("L", (N, N), 0); D = ImageDraw.Draw(im)
    for k in range(46):
        cx, cy = r.uniform(0, N, 2); a = r.uniform(0, 6.3); lg = r.uniform(40, 170); cb = r.uniform(-.004, .004); P = [(cx + math.cos(a + cb * s) * s, cy + math.sin(a + cb * s) * s) for s in np.linspace(0, lg, 14)]
        for ox in (0, -N):
            for oy in (0, -N): D.line([(p + ox, q + oy) for p, q in P], fill=int(r.uniform(60, 190)), width=int(r.integers(1, 6)))
    tr = flou(np.asarray(im).astype("f4") / 255, .9) * pente(grain(N, 9, 1.6) + .7, -.8, 1.2); c = mel(c, V(.1, .09, .08), tr[..., None] * .6)
    c = mel(c, V(.085, .075, .06), np.maximum(joint * .9, fen * .8)[..., None]); c = mel(c, colle, trou[..., None]); om = np.exp(-np.maximum(-cas * L / n, 0) / .004) * (cas < 0); c *= (1 - .35 * om * (cas > -.9))[..., None]
    poussiere = pente(pt, 2.6, 3.4) * .5; c = mel(c, V(.55, .52, .46), poussiere[..., None])
    h = -.0025 * trou - .0008 * joint - .0006 * fen + .0002 * vein * .3 + (r.normal(0, .0003, (n, n)))[j, i] + .00006 * pt; lis = np.clip(.62 - .4 * sale - .28 * us - .15 * pt * .3 - .1 * moy * .4, .08, .7) * (1 - trou * .85) * (1 - .7 * np.maximum(joint, tr * .5))
    ecrire("I_lino", c, relief(h, L), np.clip(1 - .5 * joint - .25 * trou, 0, 1), lis)

def I_dalles_plafond(L=3.6, N=2048, n=6):
    """faux plafond de dalles minérales de 60 cm : fissures et piqûres d'usine, auréoles, dalles affaissées, rails piqués"""
    r = np.random.default_rng(12); y, x = np.mgrid[:N, :N].astype("f4") / N * n; i, j = x.astype(int) % n, y.astype(int) % n; u, v = x - np.floor(x), y - np.floor(y); b = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)) * L / n
    S = (r.random((n, n)) < .5)[j, i]; A = nuage(N, (300, 760), 21, 2, .7); B = nuage(N, (80, 110), 22, 3); ver = pente(np.where(S, A, A.T) + .5 * B, 1.6, 2.1); pi = grain(N, 23, .75); piq = pente(pi, 2.05, 2.5); moy = nuage(N, 13, 24, 5); gros = nuage(N, 3, 25, 5); pt = grain(N, 26, .7)
    val = r.normal(0, .035, (n, n)); val[r.integers(0, n, 3), r.integers(0, n, 3)] += .04; val[r.integers(0, n, 4), r.integers(0, n, 4)] -= .07; c = V(.66, .635, .565) * (1 + val[j, i] + .025 * moy + .02 * pt)[..., None]; c = c * (1 - V(.03, .055, .11) * pente(gros + r.normal(0, .8, (n, n))[j, i], -1, 2)[..., None])
    c *= (1 - .5 * ver - .55 * piq)[..., None]
    rail = b < .012; pose = pente(b, .012, .016)
    # eau : chaque dalle boit à sa façon
    L1 = [(r.uniform(0, L), r.uniform(0, L), q) for q in (.42, .33, .36, .27, .24, .2, .3, .17, .15, .12, .1, .2)]; vo, li = aureoles(N, L, r, L1, 60, .5); boit = r.uniform(.35, 1.1, (n, n)); boit = boit[j, i]
    c = mel(c, c * V(.74, .6, .4), np.clip(vo * boit * .4, 0, .4)[..., None]); c = mel(c, V(.27, .185, .1), np.clip(li * boit * .17, 0, .2)[..., None])
    moi = pente(moy * .5 + pi * .55 + vo * boit * 2.2, 2.0, 2.9); c = mel(c, V(.13, .13, .105), moi[..., None] * .75)  # moisissure dans l'humide
    cr = np.exp(-np.maximum(b - .012, 0) / .02) * pente(moy + gros * .5, -.8, 1.6); c = mel(c, V(.3, .275, .22), cr[..., None] * .5); c *= (1 - .5 * np.exp(-np.maximum(b - .012, 0) / .003))[..., None]
    # coins cassés : vide noir
    trou = np.zeros((N, N), "f4")
    for k in range(4):
        a, q = r.integers(0, n, 2); cu, cv = r.integers(0, 2, 2); d = np.hypot(np.abs(u - cu), np.abs(v - cv)) + .02 * moy + .012 * pt * .4; trou = np.maximum(trou, ((i == a) & (j == q)) * pente(r.uniform(.12, .2) - d, 0, .01) * 1.)
    ep = np.zeros_like(trou); c = mel(c, V(.035, .033, .03), (trou * ~rail)[..., None])
    met = V(.6, .585, .54) * (1 + .03 * moy)[..., None]; ro = pente(moy + .5 * grain(N, 31, 2.5) + vo * 2.5, 1.3, 2.4); met = mel(met, V(.33, .19, .1), ro[..., None] * .85); met = mel(met, V(.36, .33, .27), pente(gros + moy * .6, .2, 2.)[..., None] * .5); c = np.where(rail[..., None], met * (1 - .25 * np.exp(-np.maximum(.012 - b, 0) / .0015))[..., None], c)
    af = np.zeros((n, n)); af[r.integers(0, n, 9), r.integers(0, n, 9)] = r.uniform(.004, .014, 9); bombe = af[j, i] * (np.sin(np.pi * u) * np.sin(np.pi * v)) ; h = np.where(rail, .003, bombe + .0) - .0012 * ver - .001 * piq + .00012 * pt - .01 * trou * ~rail; h = flou(h.astype("f4"), .7)
    ecrire("I_dalles_plafond", c, relief(h, L, .8), np.clip(1 - .4 * ver - .35 * piq - .45 * np.exp(-np.abs(b - .013) / .005) - .6 * trou, .15, 1), np.where(rail, .45 - .3 * ro, .1))

def I_parpaing(L=2.0, N=2048):
    """parpaings bruts de 50 x 20 cm, joints de mortier gris clair en retrait, coins épaufrés, salpêtre et coulures"""
    r = np.random.default_rng(31); nx, ny = 4, 10; y, x = np.mgrid[:N, :N].astype("f4") / N; pt = grain(N, 1, .8); mi = nuage(N, 60, 2, 4, .75); moy = nuage(N, 14, 3, 5); gros = nuage(N, 3, 4, 5)
    x1, y1 = x + .00035 * mi + .00025 * moy, y + .00035 * np.roll(mi, 311, 0) + .0003 * np.roll(moy, 200, 1); j = np.floor(y1 * ny).astype(int); xx = x1 * nx + .5 * (j % 2); i = np.floor(xx).astype(int); u, v = xx - i, y1 * ny - j; i %= nx; j %= ny
    bx, by = np.minimum(u, 1 - u) * L / nx, np.minimum(v, 1 - v) * L / ny; q = .006; b = np.where((bx < q) & (by < q), q - np.hypot(q - bx, q - by), np.minimum(bx, by)); b = b - .0045 * pente(moy + .4 * mi, 1.4, 2.4)
    bloc = pente(b, .0045, .0075); ph, nb, ao, _ = refaire("rough_concrete", 1.23, L, N, 5, 5, .9); g = ph.mean(2); g = (g - g.mean()) / g.std()
    val = r.normal(0, .06, (ny, nx)); chaud = r.normal(0, .005, (ny, nx)); pores = pente(-mi * .8 - pt * .5 + .3 * r.normal(0, 1, (ny, nx))[j, i], 1.5, 2.3); cail = pente(grain(N, 9, 1.5), 1.9, 2.5)
    cb = V(.505, .50, .475) * (1 + val[j, i] + .07 * g + .035 * moy + .035 * pt)[..., None] + chaud[j, i][..., None] * V(1, .3, -.8); cb = mel(cb, cb * .42, pores[..., None] * .9); cb = mel(cb, cb * 1.28, cail[..., None] * .6)
    cm = V(.63, .62, .585) * (1 + .06 * nuage(N, 40, 6, 4) + .05 * pt + .06 * moy)[..., None]; c = mel(cm, cb, bloc[..., None]); c *= (1 - .38 * np.exp(-((b - .0058) / .0016) ** 2) * pente(mi + 1.2, -1, 1))[..., None]  # ombre au bord du joint
    bave = pente(moy + .5 * mi, 1.25, 1.9) * np.exp(-np.maximum(b - .006, 0) / .010) * bloc; c = mel(c, cm * 1.02, bave[..., None] * .9)
    sal = pente(gros * .8 + moy * .5 + .35 * mi, 1.15, 2.5); c = mel(c, V(.68, .67, .63), sal[..., None] * .5)
    col = nuage(N, (30, 1.2), 8, 3, .6); cou = pente(col, .6, 2.2) * pente(nuage(N, (4, 1), 10, 2), -.2, 1.4); c *= (1 - .13 * cou - .10 * pente(gros, -1, 2.2))[..., None] * V(1, .985, .95)
    h = .0032 * bloc + .0011 * (g * .28 + mi * .22) * bloc + .0005 * (1 - bloc) * nuage(N, 30, 6, 4) - .0016 * pores * bloc + .002 * bave + .00022 * pt + r.normal(0, .0007, (ny, nx))[j, i] * bloc
    ecrire("I_parpaing", c, relief(h, L, .75) + nb * .25, np.clip(.55 + .45 * bloc - .4 * pores - .2 * np.exp(-((b - .0058) / .002) ** 2), .2, 1), .12 + .1 * cou + .02 * pt)

def motif_damas(w, h, s=4):
    """ramages symétriques d'un lé en niveaux de gris : tige, volutes feuillues, palmette et bouton, en quinconce"""
    W, H = w * s, h * s; im = Image.new("L", (W, H), 0); d = ImageDraw.Draw(im); U = W
    def poly(P, g):
        for ox in (-W, 0, W):
            for oy in (-H, 0, H): d.polygon([(p + ox, q + oy) for p, q in P], fill=g)
    def feuille(cx, cy, a, lg, la, g, courbe=0., nerv=True):
        t = np.linspace(0, 1, 16); axe = np.stack([t * lg, courbe * lg * t * t], 1); l = la * lg * np.sin(np.pi * t ** .75) * (1 + .16 * np.sin(t * 19)); P = np.concatenate([axe + np.stack([0 * t, l], 1), (axe - np.stack([0 * t, l], 1))[::-1]]); c, q = math.cos(a), math.sin(a); M = np.array([[c, q], [-q, c]]); poly([tuple(k) for k in P @ M + (cx, cy)], g)
        if nerv: P = np.concatenate([axe + np.stack([0 * t, .012 * lg * (1 - t)], 1), (axe - np.stack([0 * t, .012 * lg * (1 - t)], 1))[::-1]]); poly([tuple(k) for k in P @ M + (cx, cy)], max(0, g - 110))
    def volute(cx, cy, sg, R, a0, g):
        """spirale qui s'amincit, feuilles dehors, bouton au centre"""
        tt = np.linspace(0, 1, 60); P = []
        for t in tt: r = R * (1 - .86 * t); a = a0 + sg * t * 7.2; P.append((cx + r * math.cos(a), cy + r * math.sin(a)))
        for k in range(59):
            e = .030 * U * R / (.17 * U) * (1 - .75 * tt[k]) * (.5 + .5 * min(1, 6 * tt[k])); (x, y), (x2, y2) = P[k], P[k + 1]; n = math.hypot(x2 - x, y2 - y) + 1e-6; nx, ny = -(y2 - y) / n * e, (x2 - x) / n * e; poly([(x + nx, y + ny), (x2 + nx, y2 + ny), (x2 - nx, y2 - ny), (x - nx, y - ny)], g)
        for k, lg in ((4, .62), (10, .56), (16, .5), (22, .42), (29, .34), (36, .24)): x, y = P[k]; a = a0 + sg * tt[k] * 7.2; feuille(x, y, a + sg * .75, lg * R, .2, g, .28 * sg)
        x, y = P[-1]; e = .15 * R; poly([(x + e * math.cos(q), y + e * math.sin(q)) for q in np.linspace(0, 6.28, 14)], 255)
    for x0, y0 in ((.5, .25), (0., .75)):
        X, Y = x0 * W, y0 * H
        for sg in (-1, 1):
            volute(X + sg * .175 * U, Y + .10 * H, sg, .135 * U, math.pi / 2 - sg * math.pi / 2 + math.pi + 0., 190); volute(X + sg * .115 * U, Y - .075 * H, -sg, .085 * U, math.pi / 2 + sg * .6, 175)
            for a, lg, la in ((.0, .21, .17), (.42, .19, .16), (.85, .165, .16), (1.3, .13, .17)): feuille(X, Y - .075 * H, -math.pi / 2 + sg * a, lg * U, la, 215, .15 * sg)
            feuille(X, Y + .19 * H, math.pi / 2 - sg * .5, .15 * U, .18, 200, .25 * sg); feuille(X, Y + .19 * H, math.pi / 2 - sg * 1.1, .12 * U, .18, 180, .3 * sg); feuille(X + sg * .30 * U, Y + .0 * H, -math.pi / 2 + sg * .5, .1 * U, .2, 150, .3 * sg)
        feuille(X, Y - .09 * H, -math.pi / 2, .23 * U, .2, 255); feuille(X, Y + .19 * H, math.pi / 2, .19 * U, .13, 235); poly([(X + .011 * U * k, Y + q * H) for k, q in ((-1, -.08), (1, -.08), (.7, .2), (-.7, .2))], 200)
    return np.asarray(im.resize((w, h), Image.LANCZOS)).astype("f4") / 255

def I_wallpaper(L=2.6, N=1024):
    """papier peint à ramages en lés de 52 cm, jauni, joints qui bâillent, déchirures sur le plâtre"""
    r = np.random.default_rng(8); K = 2; n = N * K; lw, lh = n / 5, n / 4; y, x = np.mgrid[:n, :n].astype("f4"); lé = (x / lw).astype(int) % 5; m = motif_damas(410, 512); dec = r.integers(-3, 4, 5)[lé]
    M = map_coordinates(m, [((y + dec) / lh * 512) % 512, (x % lw) / lw * 410], order=1, mode="wrap").astype("f4"); pt = grain(n, 1, .9); fib = nuage(n, (260, 40), 2, 3, .8); mi = nuage(n, 40, 3, 5, .65); moy = nuage(n, 9, 4, 6); gros = nuage(n, 2.5, 5, 5)
    fond = V(.56, .53, .445); enc = V(.33, .335, .285); us = np.clip(.95 - .22 * pente(moy + .4 * gros, .2, 2.) - .15 * pente(mi, .5, 2.), .3, 1); c = mel(fond, enc, (M * us * .85)[..., None]); c = c * (1 + .025 * fib + .02 * pt + .03 * r.normal(0, 1, 5)[lé])[..., None]
    raie = .5 + .5 * np.cos(2 * np.pi * x / lw * 26); c *= (1 - .035 * raie)[..., None]
    c = mel(c, c * V(.90, .80, .62), pente(gros + .5 * moy, -.6, 2.4)[..., None] * .65); vo, li = aureoles(n, L, r, [(r.uniform(0, L), r.uniform(0, L), q) for q in (.3, .24, .2, .16)], 70, .8); c = mel(c, c * V(.86, .75, .58), vo[..., None] * .8); c = mel(c, V(.24, .17, .1), li[..., None] * .25)
    col = pente(nuage(n, (40, 1.5), 9, 3), .9, 2.3) * pente(gros, -.6, 1.5); c *= (1 - .28 * col)[..., None]
    bj = np.minimum(x % lw, lw - x % lw) * L / n; ouvre = pente(nuage(n, (5, 7), 11, 3) + .3 * mi, .1, 1.6)
    # déchirures : aux joints surtout ; liseré de papier blanc, plâtre dessous
    f = nuage(n, (7, 5), 12, 6, .6) + 1.1 * np.exp(-bj / .035) * ouvre + .12 * mi; s1 = 1.8; pl = pente(f, s1, s1 + .03); bl = pente(f, s1 - .16 - .1 * pente(mi, -1, 1), s1 - .12) * (1 - pl)
    dessous = V(.505, .475, .415) * (1 + .06 * mi + .04 * pt + .05 * moy)[..., None]; dessous = mel(dessous, V(.36, .31, .23), pente(mi + .6 * fib, .6, 2.2)[..., None] * .55)
    c = mel(c, V(.62, .585, .5) * (1 + .05 * fib)[..., None], bl[..., None] * .9); c *= (1 - .45 * np.exp(-np.maximum(f - s1, 0) / .09) * pl)[..., None]; c = mel(c, dessous * (1 - .3 * np.exp(-np.maximum(f - s1, 0) / .06))[..., None], pl[..., None])
    jo = np.exp(-(bj / .0016) ** 2) * (1 - pl); c *= (1 - (.18 + .45 * ouvre) * jo)[..., None]
    h = .0005 * M * .3 - .0011 * pl - .0004 * bl + .0009 * ouvre * np.exp(-bj / .012) * (1 - pl) - .0007 * jo + .00012 * fib + .00025 * mi + .0011 * nuage(n, (9, 5), 14, 4) * .5 * (1 - pl) + .0002 * pl * mi; nx = relief(h, L, 1.)
    red = lambda a: np.stack([np.asarray(Image.fromarray(a[..., k].astype("f4")).resize((N, N), Image.BOX)) for k in range(a.shape[2])], -1); ecrire("I_wallpaper", red(c), red(nx), rgba=True)

def I_moquette(L=2.0, N=2048, n=4):
    """dalles de moquette bouclée de 50 cm posées en quart de tour, gris bleu passé, taches et miettes"""
    r = np.random.default_rng(17); t = round(.6 / L * N); a = photo("dirty_carpet", "d", t); b = photo("dirty_carpet", "n", t) * 2 - 1; ao = photo("dirty_carpet", "a", t)[..., 0]; b = b[..., :2] / np.maximum(b[..., 2:], .35); b -= b.mean((0, 1)); g = a.min(2) * .4 + a.max(2) * .6; g = g / flou(g, 24); g = (g - g.mean()) / g.std()
    y, x = np.mgrid[:N, :N]; p = N // n; i, j = x // p, y // p; S = (i + j) % 2 == 1; ox, oy = r.integers(0, t, (n, n)), r.integers(0, t, (n, n)); X, Y = (np.where(S, y, x) + ox[j, i]) % t, (np.where(S, x, y) + oy[j, i]) % t; G = g[Y, X]; B = b[Y, X]; O = ao[Y, X]; nx = np.where(S, -B[..., 1], B[..., 0]); ny = np.where(S, -B[..., 0], B[..., 1])
    u, v = (x % p) / p, (y % p) / p; bo = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)) * L / n; pt = grain(N, 1, .8); mi = nuage(N, 50, 2, 4); moy = nuage(N, 11, 3, 5); gros = nuage(N, 3, 4, 5)
    fil = np.random.default_rng(5).random((n, n)); c = V(.262, .278, .288) * (1 + np.where(S, .07, -.05) + .05 * (fil[j, i] - .5))[..., None]; bou = pente(nuage(N, 190, 6, 2), .7, 1.5)[..., None]; c = mel(c, V(.36, .365, .355), bou * .5); c = mel(c, V(.17, .18, .19), pente(nuage(N, 170, 7, 2), .8, 1.6)[..., None] * .5)
    c *= np.clip(1 + .30 * G, .25, 2.2)[..., None]; c = mel(c, V(.37, .35, .31) * np.clip(1 + .25 * G, .4, 2)[..., None], (pente(gros + .6 * moy, .0, 2.6) * .55)[..., None])  # poussière et passage
    vo, li = aureoles(N, L, r, [(r.uniform(0, L), r.uniform(0, L), q) for q in (.17, .13, .1, .07, .05, .08)], 30, .9, 14); vo = flou(vo, 9); c *= (1 - .38 * vo * pente(mi + .5 * moy, -1.6, .6))[..., None] * mel(V(1, 1, 1), V(1, .93, .82), vo[..., None])
    jo = np.exp(-(bo / .0014) ** 2); c *= (1 - .5 * jo * pente(mi + 1, -1, 1.5))[..., None]; mie = pente(grain(N, 9, 1.3) + .35 * moy, 3.1, 3.5); c = mel(c, V(.5, .47, .4), mie[..., None] * .8)
    ecrire("I_moquette", c, np.stack([nx, ny], -1) * .8 + relief(-.0012 * jo + .0012 * mie, L), np.clip(O * .55 + .45 - .3 * jo, 0, 1), np.full((N, N), .06, "f4"))

def I_ceiling(L=2.0, N=1024):
    """plafond de plâtre peint : peinture qui s'écaille, réseau de fissures, auréoles jaunes"""
    r = np.random.default_rng(23); K = 2; n = N * K; pt = grain(n, 1, .9); mi = nuage(n, 40, 2, 5, .65); moy = nuage(n, 8, 3, 6, .6); gros = nuage(n, 2.5, 4, 5)
    c = V(.60, .575, .505) * (1 + .03 * moy + .02 * mi + .018 * pt)[..., None]; c = mel(c, c * V(.9, .82, .66), pente(gros, -1, 2)[..., None] * .35)
    vo, li = aureoles(n, L, r, [(r.uniform(0, L), r.uniform(0, L), q) for q in (.2, .26, .16, .12, .09)], 40, .9, 9); c = mel(c, c * V(.84, .72, .52), vo[..., None] * .3); c = mel(c, V(.29, .2, .11), li[..., None] * .07)
    T = []
    for k in range(9): T += fissure(r, *r.uniform(0, L, 2), r.uniform(0, 6.3), r.uniform(.4, 1.3), r.uniform(.0009, .0018), tourne=.5, fourche=.02)
    d, w = lignes(n, L, T); fi = np.exp(-(d / np.maximum(w, 1e-4)) ** 2)
    f = moy * .75 + .35 * mi + .5 * np.exp(-d / .02) + .3 * vo + .3 * nuage(n, 22, 7, 4); s = 1.75; ec = pente(f, s, s + .05); lev = np.exp(-np.maximum(s - f, 0) / .16) * (f < s)
    pl = V(.40, .375, .325) * (1 + .07 * mi + .05 * pt + .06 * moy)[..., None]; c = mel(c, c * 1.12, lev[..., None] * .7); c = mel(c, pl * (1 - .4 * np.exp(-np.maximum(f - s, 0) / .08))[..., None], ec[..., None]); c *= (1 - .62 * fi)[..., None]
    c = mel(c, V(.17, .165, .13), pente(moy * .4 + pt * .7 + 1.2 * vo, 2.2, 3.2)[..., None] * .7)
    h = .0012 * lev - .0009 * ec - .0014 * fi + .0011 * moy * .5 + .0004 * mi + .0001 * pt + .0008 * gros; red = lambda a: np.stack([np.asarray(Image.fromarray(a[..., k].astype("f4")).resize((N, N), Image.BOX)) for k in range(a.shape[2])], -1); ecrire("I_ceiling", red(c), red(relief(h, L)), rgba=True)

# ---------------------------------------------------------------- murs et toit
def W_enduit(L=3.0, N=2048):
    """enduit gratté à la chaux : grain de sable accroché, reprises, faïençage fin, salissure de pluie"""
    r = np.random.default_rng(41); ph, nb, ao, _ = refaire("rough_concrete", 1.23, L, N, 7, 41, 1.); g = ph.mean(2); g = (g - g.mean()) / g.std(); pt = grain(N, 1, .75); sab = nuage(N, 230, 2, 2, .8); mi = nuage(N, 55, 3, 4, .7); moy = nuage(N, 13, 4, 5); gros = nuage(N, 4, 5, 5)
    trou = pente(-sab * .8 - .5 * pt - .3 * mi, 1.75, 2.7); c = V(.685, .635, .55) * (1 + .04 * g + .025 * sab + .03 * pt + .03 * mi + .03 * moy)[..., None]; c = mel(c, c * V(.62, .58, .54), trou[..., None] * .55)
    T = []
    for k in range(20): T += fissure(r, *r.uniform(0, L, 2), r.choice([0, 1.57, .8, 2.3]) + r.normal(0, .3), r.uniform(.25, .9), r.uniform(.0008, .0014), tourne=.45, fourche=.02)
    d, w = lignes(N, L, T); fi = np.exp(-(d / np.maximum(w, 1e-4)) ** 2) * pente(moy + 1.2, -.6, 1.2)
    # reprises d'enduit plus lisses, à peine plus claires
    f = nuage(N, (5, 4), 11, 5) ; rep = pente(f, 1.25, 1.32); bo = np.exp(-(np.abs(f - 1.28) / .05) ** 2); c = mel(c, V(.665, .63, .56) * (1 + .03 * mi + .025 * pt + .03 * g)[..., None], rep[..., None] * .75); c *= (1 - .10 * bo)[..., None]
    ch = pente(moy * .8 + mi * .5 + .3 * g, 1.75, 1.9); c = mel(c, V(.47, .43, .37) * (1 + .07 * mi + .06 * pt)[..., None], ch[..., None] * .85)  # grain tombé
    pl = pente(nuage(N, (34, 1.6), 9, 4, .65), .3, 2.4) * pente(nuage(N, (5, 2), 10, 3), -.8, 1.6); c *= 1 - pl[..., None] * V(.10, .115, .135); c *= 1 - (pente(gros + .4 * moy, -.4, 2.6)[..., None] * V(.10, .12, .15)); c *= (1 - .55 * fi)[..., None]
    h = .0011 * (.35 * g + .4 * sab + .25 * mi) * (1 - .6 * rep) - .0011 * trou * (1 - .5 * rep) - .0013 * ch - .0012 * fi + .0007 * rep + .0016 * moy + .00012 * pt; ecrire("W_enduit", c, relief(h, L, .6) + nb * .3, np.clip(1 - .45 * trou - .3 * fi - .2 * ch, .2, 1), .1 + .12 * rep + .12 * pl + .03 * pt, rgba=True)

def banche(N, L, r, larg, haut, trous, decal=0.):
    """joints de banches et trous de serrage : (joint, bavure, trou, cône, distance au trou)"""
    y, x = np.mgrid[:N, :N].astype("f4") * L / N; dx = np.abs((x + larg / 2) % larg - larg / 2); dy = np.abs((y + haut / 2) % haut - haut / 2); d = np.full((N, N), 9., "f4")
    for a, b in trous:
        for i in range(round(L / larg)):
            for j in range(round(L / haut)): cx, cy = (i + a) * larg + r.normal(0, .004), (j + b) * haut + r.normal(0, .004); d = np.minimum(d, np.hypot((x - cx + L / 2) % L - L / 2, (y - cy + L / 2) % L - L / 2))
    return dx, dy, d

def W_beton_tache(L=3.0, N=2048):
    """béton banché de 1,5 x 1 m : nuances de coulage, bullage, trous de serrage qui rouillent, noir de pluie et mousse"""
    r = np.random.default_rng(51); ph, nb, ao, _ = refaire("plaster_grey_04", 1.5, L, N, 4, 51, .55, net=2.); pt = grain(N, 1, .8); mi = nuage(N, 60, 3, 4, .7); moy = nuage(N, 12, 4, 6); gros = nuage(N, 3, 5, 5); dx, dy, d = banche(N, L, r, 1.5, 1., ((.17, .25), (.83, .25), (.17, .75), (.83, .75)))
    c = ton(ph, (150, 145, 131), .55, 1.15); y, x = np.mgrid[:N, :N].astype("f4") * L / N; i, j = (x / 1.5).astype(int) % 2, (y / 1.).astype(int) % 3; c *= (1 + np.array([[.05, -.05], [-.06, .035], [.02, .0]])[j, i] + .022 * pt + .02 * mi + .04 * moy)[..., None]
    bul = pente(grain(N, 7, 1.7) + .35 * moy, 2.5, 3.1); bul2 = pente(grain(N, 8, .9) + .4 * moy, 2.6, 3.2); c = mel(c, c * .38, np.maximum(bul, bul2 * .8)[..., None])
    dj = np.minimum(dx, dy); w = .0022 + .0012 * np.maximum(moy, -.5); jo = np.exp(-(dj / w) ** 2); bav = pente(nuage(N, 20, 9, 4), .4, 1.3) * np.exp(-dj / .009) * (1 - jo); c = mel(c, V(.2, .185, .155), jo[..., None] * .8); c *= (1 - .16 * np.exp(-dj / .03) * pente(moy + .8, -1, 1.5))[..., None]; c = mel(c, c * 1.16, bav[..., None])
    tr = pente(.013 - d, 0, .0025); con = np.exp(-np.maximum(d - .013, 0) / .006) * (1 - tr); c = mel(c, V(.10, .085, .07), tr[..., None] * .92); c *= (1 - .3 * con)[..., None]
    # rouille et eau sous les trous et sous les joints : le bas est vers le bas de l'image
    ps = np.zeros((N, N), "f4"); src = tr * pente(nuage(N, 5, 12, 2), -.3, 1.2); acc = src.copy(); f1 = nuage(N, (60, 3), 13, 3)
    k = .9975
    for tour in range(2):
        for q in range(N): acc[q] = np.maximum(src[q], acc[q - 1] * k)
    acc = gaussian_filter(acc, (3, 3.5), mode="wrap") * pente(f1, -1.4, .8); c = mel(c, c * V(.80, .56, .36), np.clip(acc * 1.5, 0, .8)[..., None])
    s2 = jo * (dy < .004) * pente(nuage(N, (26, 1), 14, 3), .1, 1.6); a2 = s2.copy()
    for tour in range(2):
        for q in range(N): a2[q] = np.maximum(s2[q], a2[q - 1] * .9968)
    a2 = gaussian_filter(a2, (2, 2.5), mode="wrap"); noir = np.clip(a2 * pente(nuage(N, (110, 5), 15, 3), -1.6, 1.2) * .85 + .45 * pente(nuage(N, (22, 2), 16, 5, .65), .7, 2.4), 0, 1); c = mel(c, c * V(.50, .49, .46), noir[..., None] * .8)
    mou = pente(gros * .6 + moy * .7 + mi * .35 + 1.0 * np.exp(-dj / .02), 2., 3.2); c = mel(c, V(.225, .235, .15) * (1 + .12 * mi + .08 * pt)[..., None], mou[..., None] * .7)
    sal = pente(moy + .5 * mi - .4 * gros, 1.7, 2.8); c = mel(c, V(.70, .69, .65), sal[..., None] * .4)
    h = -.003 * jo - .011 * tr - .0016 * bul - .0009 * bul2 + .0013 * bav + .0006 * mou * mi * .5 + .0009 * moy + .00015 * mi + .00007 * pt + np.array([[.0006, -.0004], [0, .0009], [-.0006, .0003]])[j, i]; ecrire("W_beton_tache", c, relief(flou(h, .6), L, .8) + nb * .35, np.clip(1 - .5 * jo - .7 * tr - .5 * bul - .2 * con, .1, 1), np.clip(.26 + .25 * noir - .2 * mou + .03 * moy, .05, .6), rgba_nor=False)

def M_bunker(L=6.0, N=4096, nr=32):
    """béton coffré à la planche : fil du bois imprimé, ressauts et bavures entre planches, levées de coulage, trous de banche, coulures"""
    r = np.random.default_rng(61); m = 1.8; t = round(m / L * N); a = photo("wood_textured_concrete", "d", t); b = photo("wood_textured_concrete", "n", t) * 2 - 1; a = a / flou(a.mean(2), t * .1)[..., None] * a.mean(); a = np.rot90(a); b = np.rot90(b); bx, by = -b[..., 1] / np.maximum(b[..., 2], .35), b[..., 0] / np.maximum(b[..., 2], .35)
    H = N // nr; C = np.zeros((N, N, 3), "f4"); NN = np.zeros((N, N, 2), "f4"); h = np.zeros((N, N), "f4"); bd = np.zeros((N, N), "f4"); fil = nuage(N, (10, 420), 1, 3, .8); fil2 = nuage(N, (26, 1100), 2, 2, .8); val = np.zeros((N, N), "f4"); bout = np.full((N, N), 9., "f4")
    for k in range(nr):
        ys = slice(k * H, (k + 1) * H); x0 = r.integers(0, N); cuts = [0]
        while cuts[-1] < N - .9 / L * N: cuts.append(int(cuts[-1] + r.uniform(1.4, 2.6) / L * N))
        cuts = cuts[:-1] + [N] if N - cuts[-1] < .7 / L * N or cuts[-1] > N else cuts + [N]
        for i in range(len(cuts) - 1):
            xs = (np.arange(cuts[i], cuts[i + 1]) + x0) % N; oy, ox = r.integers(0, t, 2); mi = r.random() < .5; yy = (np.arange(H) + oy) % t; xx = ((-1 if mi else 1) * np.arange(len(xs)) + ox) % t; g = np.ix_(np.arange(k * H, (k + 1) * H), xs); q = np.ix_(yy, xx); C[g] = a[q]; NN[g + (0,)] = bx[q] * (-1 if mi else 1); NN[g + (1,)] = by[q]
            z = r.normal(0, .0011); inc = r.normal(0, .0009); h[g] = z + inc * np.linspace(-1, 1, H)[:, None]; val[g] = r.normal(0, .06); e = np.minimum(np.arange(len(xs)), len(xs) - 1 - np.arange(len(xs))) * L / N; bout[g] = e[None]
    y, x = np.mgrid[:N, :N].astype("f4") * L / N; hp = L / nr; dy = np.minimum(y % hp, hp - y % hp); pt = grain(N, 3, .8); mi = nuage(N, 90, 4, 4, .7); moy = nuage(N, 18, 5, 6); gros = nuage(N, 5, 6, 5)
    c = ton(C, (152, 148, 138), .15, .5) * (1 + .75 * val + .012 * fil + .014 * fil2 + .035 * pt + .06 * moy + .03 * gros + .02 * mi)[..., None]
    dj = np.minimum(dy, bout); jo = np.exp(-(dj / (.0011 + .0006 * np.clip(moy, -1, 1.5))) ** 2); bav = pente(nuage(N, (14, 60), 7, 4), .5, 1.5) * np.exp(-(dy / .004) ** 2); c = mel(c, c * .5, (jo * (1 - bav))[..., None] * .8); c = mel(c, c * 1.15, bav[..., None] * .8)
    # nœuds du bois
    im = Image.new("F", (N, N), 0); D = ImageDraw.Draw(im); noe = np.full((N, N), 0., "f4")
    for k in range(70):
        cx, cy = r.uniform(.05, L - .05), (r.integers(0, nr) + r.uniform(.25, .75)) * hp; R = r.uniform(.006, .014); q = np.s_[int((cy - .05) / L * N):int((cy + .05) / L * N), int((cx - .05) / L * N):int((cx + .05) / L * N)]
        if y[q].size: d = np.hypot((x[q] - cx) / 1.35, y[q] - cy) / R; noe[q] = np.maximum(noe[q], np.exp(-np.abs(d - 1) / .18) * .8 + .5 * (d < 1) + .3 * np.sin(np.minimum(d, 3.2) * 7) * np.exp(-d / 1.6))
    c *= (1 - .22 * np.clip(noe, 0, 1))[..., None]
    # levées de coulage tous les trois mètres, nids de cailloux dessus
    dl = np.minimum(y % 3., 3. - y % 3.); nid = pente(nuage(N, 130, 8, 3, .7) + 1.6 * np.exp(-dl / .05) + .5 * moy, 2.35, 2.75); pie = nuage(N, 210, 9, 2); c = mel(c, mel(V(.2, .19, .17), V(.5, .48, .44), pente(pie, -.3, .9)[..., None]), nid[..., None] * .85); c *= (1 - .3 * np.exp(-(dl / .006) ** 2))[..., None]
    _, _, d = banche(N, L, r, 1.5, 1.5, ((.25, .28), (.75, .28), (.5, .78))); tr = pente(.013 - d, 0, .0025); con = np.exp(-(np.maximum(d - .013, 0) / .004) ** 2) * (1 - tr); c = mel(c, V(.09, .08, .07), tr[..., None] * .93); c = mel(c, c * .72, con[..., None])
    src = tr * pente(nuage(N, 7, 12, 2), -.4, 1.2); s2 = jo * (dy < .003) * pente(nuage(N, (60, 1), 14, 3), 1.2, 2.2); A1, A2 = src.copy(), s2.copy()
    for tour in range(2):
        for q in range(N): A1[q] = np.maximum(src[q], A1[q - 1] * .9978); A2[q] = np.maximum(s2[q], A2[q - 1] * .9972)
    A1 = gaussian_filter(A1, (3, 5), mode="wrap") * pente(nuage(N, (120, 4), 13, 3), -1.4, .8); c = mel(c, c * V(.78, .55, .37), np.clip(A1 * 1.4, 0, .75)[..., None]); A2 = gaussian_filter(A2, (2, 3), mode="wrap")
    noir = np.clip(.45 * A2 + .4 * pente(nuage(N, (70, 4), 16, 5, .68) + .5 * moy, 1., 3.), 0, 1); c = mel(c, c * V(.52, .51, .48), noir[..., None] * .75); mou = pente(moy * .7 + mi * .4 + .8 * jo + .5 * gros, 2., 3.2); c = mel(c, V(.22, .23, .15) * (1 + .12 * mi)[..., None], mou[..., None] * .6)
    bul = pente(grain(N, 21, 1.5) + .3 * moy, 2.8, 3.3); c = mel(c, c * .4, bul[..., None])
    H2 = h - .0022 * jo * (1 - bav) + .0022 * bav + .00022 * fil + .00012 * fil2 - .0007 * np.clip(noe, 0, 1) * .6 - .011 * tr - .004 * nid * pente(-pie, -.9, .6) - .0013 * bul + .00005 * pt; ecrire("M_bunker", c, relief(flou(H2, .7), L, .8) + NN * .4, np.clip(1 - .45 * jo - .7 * tr - .45 * nid * pente(-pie, -.9, .6) - .4 * bul, .1, 1), np.clip(.22 + .25 * noir - .15 * mou + .03 * fil, .04, .55), rgba=True)

def M_roof(L=6.0, N=4096):
    """toit plat : chape et étanchéité grises usées, mousse dans les creux, dépôts d'eau, gravillons"""
    r = np.random.default_rng(71); ph, nb, ao, _ = refaire("concrete_floor_damaged_01", 5.0, L, N, 8, 71, .9, veto=1.); ph2, nb2, _, _ = refaire("rough_concrete", 1.23, L, N, 10, 72, 1.); g2 = ph2.mean(2); g2 = (g2 - g2.mean()) / g2.std(); pt = grain(N, 1, .8); mi = nuage(N, 100, 3, 4, .7); moy = nuage(N, 22, 4, 6, .6); gros = nuage(N, 8, 5, 5)
    c = ton(ph, (92, 89, 83), .3, .62) * (1 + .07 * g2 + .04 * mi + .03 * pt + .05 * moy)[..., None]
    T = []
    for k in range(34): T += fissure(r, *r.uniform(0, L, 2), r.uniform(0, 6.3), r.uniform(.4, 1.4), r.uniform(.0016, .003), tourne=.5)
    d, w = lignes(N, L, T); fi = np.exp(-(d / np.maximum(w, 1e-4)) ** 2)
    c = mel(c, V(.42, .40, .36), (pente(moy + .5 * mi + .3 * g2, 1.0, 2.6) * .4)[..., None]); hum = pente(gros + .5 * moy, .2, 2.4); c *= (1 - .10 * hum)[..., None]
    mou = pente(moy * .55 + mi * .55 + 1.4 * np.exp(-d / .012) + .5 * gros + .2 * pt, 1.85, 2.7); c = mel(c, mel(V(.12, .135, .07), V(.25, .26, .13), pente(mi + .6 * pt, -1, 1.6)[..., None]), mou[..., None] * .8); lic = pente(grain(N, 9, 4.) + .5 * grain(N, 10, 1.5), 3.0, 3.35); c = mel(c, V(.47, .47, .40), lic[..., None] * .6)
    gr = pente(grain(N, 11, 1.7) + .35 * moy, 2.7, 3.0); c = mel(c, V(.40, .385, .36) * (1 + .25 * nuage(N, 300, 12, 1))[..., None], gr[..., None] * .8); c *= (1 - .6 * fi * (1 - mou))[..., None]
    h = .0007 * g2 + .0005 * mi + .0012 * moy - .003 * fi + .0032 * mou * (1 + .4 * mi) + .003 * gr + .0001 * pt; ecrire("M_roof", c, relief(flou(h, .7), L, .7) + nb * .5 + nb2 * .2, np.clip(1 - .4 * fi - .15 * mou * pente(-mi, 0, 2), .3, 1), np.clip(.2 + .35 * hum * (1 - mou) - .15 * mou, .03, .6), rgba=True)

def M_paille(L=1.5, N=1024):
    """chaume : brins couchés par lits, bouts coupés en dents, brins cassés, parties pourries et mousse"""
    r = np.random.default_rng(81); K = 2; n = N * K; im = Image.new("RGB", (n, n), (52, 45, 34)); hi = Image.new("L", (n, n), 0); D, Dh = ImageDraw.Draw(im), ImageDraw.Draw(hi); lits = 3; pal = np.array([(150, 134, 103), (128, 113, 86), (170, 153, 118), (103, 90, 68), (120, 112, 95), (92, 80, 60), (184, 169, 134)])
    for l in range(lits):  # du bas vers le haut : chaque lit recouvre le bas du précédent
        for q in range(13000):
            x = r.uniform(0, n); yb = (lits - l) * n / lits + r.normal(0, 46) - 14 * math.sin(x / n * 6.283 * 3 + l); lg = r.uniform(.7, 1.3) * n / lits; a = r.normal(0, .05) if r.random() < .93 else r.normal(0, .28); z = q / 13000; co = pal[min(6, int(abs(r.normal(0, 2.4))))] * r.uniform(.72, 1.1) * (.74 + .26 * z); w = int(r.integers(2, 6)); P = [(x, yb), (x + math.sin(a) * lg * .5 + r.normal(0, 2), yb - lg * .5), (x + math.sin(a) * lg, yb - lg)]
            for ox in (-n, 0, n):
                if -60 < x + ox < n + 60:
                    for oy in ((0, -n) if yb > n * .98 else (0, n) if yb - lg < 0 else (0,)): Q = [(p + ox, s + oy) for p, s in P]; D.line(Q, fill=tuple(int(k) for k in co), width=w); Dh.line(Q, fill=int(70 + 120 * z), width=w); D.line([(p + 1, s) for p, s in Q], fill=tuple(int(k * 1.15) for k in np.minimum(co, 215)), width=1)
    c = np.asarray(im).astype("f4") / 255; H = np.asarray(hi).astype("f4") / 255; y = np.mgrid[:n, :n][0].astype("f4"); moy = nuage(n, 7, 3, 5); mi = nuage(n, 45, 4, 4); col = nuage(n, (45, 2), 5, 4, .7); ph = ((y + 22 * col + 30 * moy) / n * lits + .02) % 1; ph = np.where(ph > .93, (1 - ph) / .07, ph)
    c *= (1 + .10 * moy + .10 * col)[..., None]; c *= (1 - .12 * np.exp(-ph / .2))[..., None]; c = mel(c, c * V(.62, .58, .52), pente(moy + .6 * col, .3, 2.)[..., None] * .7); c = mel(c, V(.20, .195, .125) * (1 + .2 * mi)[..., None] * (.5 + H)[..., None], pente(nuage(n, 6, 6, 6, .65) + .4 * mi, 1.3, 2.8)[..., None] * .55); g = c.mean(2, keepdims=True); c = g + (c - g) * .85
    h = .006 * flou(H, 1.2) - .004 * ph + .003 * moy + .0015 * col; nx = relief(h, L, .35); red = lambda a: np.stack([np.asarray(Image.fromarray(a[..., k].astype("f4")).resize((N, N), Image.BOX)) for k in range(a.shape[2])], -1); ecrire("M_paille", ton(red(c), (112, 101, 80), 1.), red(np.clip(nx, -1.6, 1.6)), rgba=True)

# ---------------------------------------------------------------- salissures (décalques : couleur et transparence, raccord en largeur seulement pour D_pied)
def decalque(nom, c, a):
    c = np.clip(c, 0, 1); f = (c * a[..., None]).reshape(-1, 3).sum(0) / max(a.sum(), 1e-6); c = np.where(a[..., None] > .004, c, f); u = lambda x: np.clip(x * 255 + .5, 0, 255).astype("u1"); Image.fromarray(np.dstack([u(c), u(a)]), "RGBA").save(f"{OUT}/{nom}.png"); print(nom, c.shape[:2], "couverture", a.mean().round(3))

def reduit(a, w, h): return np.stack([np.asarray(Image.fromarray(a[..., k].astype("f4")).resize((w, h), Image.BOX)) for k in range(a.shape[2])], -1)

def D_pied(w=512, h=256, K=4):
    """pied de mur sur 4 x 1,6 m, le sol passe à 0,33 m du bas : éclaboussures de terre, croûte de boue, humidité qui monte et liseré de salpêtre, verdissure"""
    r = np.random.default_rng(91); W, H = w * K, h * K; m = W / 4.; z = 1 - (np.mgrid[:H, :W][0] + .5) / H; z = z.astype("f4") * 1.6 - .33; n = lambda c, g, o=5, k=.6: nuage(W, (c, max(1, c * .4)), g, o, k, h=H); moy, mi, fin = n(9, 1), n(34, 2), n(150, 3, 3, .8); lar = n(3, 4, 3); pt = grain(W, 5, 1., h=H)
    bas = .045 + .012 * lar; croute = pente(bas + .014 * moy + .024 * mi + .016 * fin - z, -.02, .06); haut = .42 + .10 * lar + .06 * moy; hum = pente(haut + .05 * mi - z, -.03, .34) * .55; lis = np.exp(-((z - haut - .05 * mi) / .012) ** 2) * pente(moy + .5 * mi, .2, 1.8)
    im = Image.new("L", (W, H), 0); D = ImageDraw.Draw(im)
    for k in range(9000):  # gouttes de terre : beaucoup et grosses en bas, rares et fines en haut
        y = min(r.uniform(.8, 1.1), r.exponential(.19) + .01); x = r.uniform(0, W); q = max(.8, r.exponential(2.1) * (1.25 - y * .6)); e = q * r.uniform(1., 1.7); v = int(np.clip(r.normal(165, 45) * (1 - .35 * y), 40, 235)); yy = H - (y + .33) / 1.6 * H
        if lar[int(yy) % H, int(x)] * .5 + r.random() < .35: continue
        for ox in (-W, 0, W): D.ellipse([x + ox - q, yy - e, x + ox + q, yy + e], fill=v)
        if r.random() < .05 and q > 3: [D.line([(x + ox, yy), (x + ox + r.normal(0, 1), yy + r.uniform(8, 50))], fill=int(v * .6), width=max(1, int(q * .5))) for ox in (-W, 0, W)]
    gou = flou(np.asarray(im).astype("f4") / 255, (.7, .7)) * pente(fin + 1.6, -.5, 1.4); voile = np.exp(-np.maximum(z, 0) / .15) * (.58 + .13 * moy + .13 * mi + .12 * fin); vert = pente(moy * .6 + mi * .5 - (z - .12) * 5, .6, 2.4) * .6
    terre = V(.205, .165, .115) * (1 + .11 * mi + .10 * fin + .06 * pt)[..., None]; a = np.clip(np.maximum(np.maximum(croute * (.86 + .07 * fin), gou * .8), np.clip(voile, 0, .8)), 0, .95); c = terre * np.ones((H, W, 1), "f4"); ah = hum * (.5 + .12 * mi) * .8; c = mel(V(.12, .11, .09) * np.ones((H, W, 1), "f4"), c, np.clip(a / (a + ah * (1 - a) + 1e-6), 0, 1)[..., None]); a = a + ah * (1 - a); c = mel(c, V(.125, .145, .07) * (1 + .2 * fin)[..., None], (vert * (1 - croute * .7))[..., None]); a = np.maximum(a, vert * .6)
    al = lis * .16 * (1 - np.minimum(1, a * 1.2)); c = mel(c, V(.58, .56, .50), np.clip(al / (a + al + 1e-6), 0, 1)[..., None]); a = np.clip(a + al, 0, .96) * pente(1.2 - z, 0, .3); q = reduit(np.dstack([c * a[..., None], a]), w, h); decalque("D_pied", q[..., :3] / np.maximum(q[..., 3:], 1e-3), q[..., 3])

def D_poussiere(w=512, K=2):
    """dépôt au sol sur 2 m environ : poussière en traînées, gravats de plâtre avec leur ombre, brindilles, feuilles sèches"""
    r = np.random.default_rng(93); W = w * K; y, x = (np.mgrid[:W, :W].astype("f4") + .5) / W * 2 - 1; gros, moy, mi, fin = nuage(W, 2.5, 1, 4), nuage(W, 8, 2, 6, .65), nuage(W, 40, 3, 5, .7), nuage(W, 190, 4, 2, .8); pt = grain(W, 5, .8); R = np.hypot(x * .95, y * 1.1)
    f = 1.02 - 1.32 * R + .15 * gros + .16 * moy + .05 * mi; bord = pente(1 - np.maximum(np.abs(x), np.abs(y)), 0.02, .16); a = (pente(f, -.05, .75) ** 1.2 * .62 * (1 + .16 * mi + .12 * fin) + .25 * pente(f + .3 * mi + .25 * fin, .35, 1.1)) * bord; a *= 1 - .5 * pente(nuage(W, (3, 26), 6, 4), .6, 1.8)
    c = V(.335, .305, .25) * (1 + .07 * moy + .10 * mi + .10 * fin + .05 * pt)[..., None]; c = mel(c, V(.20, .175, .135), pente(-moy + .4 * mi, .4, 2.)[..., None] * .6)
    co = Image.new("RGBA", (W, W), (0, 0, 0, 0)); D = ImageDraw.Draw(co); om = Image.new("L", (W, W), 0); O = ImageDraw.Draw(om)
    def ici():
        while True:
            p = r.normal(0, .36, 2)
            if np.hypot(*p) < .86: return (p + 1) / 2 * W
    for k in range(620):
        cx, cy = ici(); e = min(17, 1.1 + r.exponential(2.0) + (r.random() < .03) * r.uniform(5, 12)); q = int(r.integers(4, 8)); P = [(cx + e * r.uniform(.6, 1.15) * math.cos(t), cy + e * r.uniform(.5, 1.) * math.sin(t)) for t in np.sort(r.uniform(0, 6.28, q))]; g = r.choice([0, 1, 2, 3], p=[.5, .25, .15, .1]); b = np.array([(158, 151, 136), (112, 105, 92), (88, 62, 48), (62, 56, 48)][g]) * r.uniform(.75, 1.12)
        O.polygon([(p + e * .35 + 1, s + e * .35 + 1) for p, s in P], fill=170); D.polygon(P, fill=(*b.astype(int), 255)); e > 3 and D.line(P[:max(2, q // 2)], fill=(*np.minimum(255, b * 1.2).astype(int), 255), width=1)
    for k in range(60):  # brindilles
        cx, cy = ici(); t = r.uniform(0, 6.3); l = r.uniform(8, 46); P = [(cx + math.cos(t + .3 * s * q) * l * s, cy + math.sin(t + .3 * s * q) * l * s) for q in (r.normal(0, 1),) for s in (0, .35, .7, 1)]; O.line([(p + 2, s + 2) for p, s in P], fill=120, width=3); D.line(P, fill=(*(np.array((86, 70, 48)) * r.uniform(.6, 1.3)).astype(int), 255), width=int(r.integers(1, 4)))
    for k in range(15):  # feuilles
        cx, cy = ici(); t = r.uniform(0, 6.3); l = r.uniform(16, 32); s = np.linspace(0, 1, 9); b = .3 * l * np.sin(np.pi * s ** .8); P = np.concatenate([np.stack([s * l, b], 1), np.stack([s * l, -b], 1)[::-1]]) @ np.array([[math.cos(t), math.sin(t)], [-math.sin(t), math.cos(t)]]) + (cx, cy); q = (np.array([(104, 72, 38), (88, 66, 42), (120, 94, 52)][k % 3]) * r.uniform(.7, 1.1)).astype(int); O.polygon([tuple(p + 3) for p in P], fill=150); D.polygon([tuple(p) for p in P], fill=(*q, 255)); D.line([tuple(P[0]), tuple(P[8])], fill=(*(q * .7).astype(int), 255), width=1)
    ob = np.asarray(co).astype("f4") / 255; o = flou(np.asarray(om).astype("f4") / 255, 1.6)[..., None] * .55; ao = ob[..., 3:] * .97; A = a[..., None]; T = A + o * (1 - A); c = (c * A * (1 - o * .75) + V(.05, .045, .04) * o * (1 - A)) ; pre = ob[..., :3] * (1 + .12 * mi + .1 * pt)[..., None] * ao + c * (1 - ao); al = ao + T * (1 - ao); q = reduit(np.dstack([pre, al]), w, w); decalque("D_poussiere", q[..., :3] / np.maximum(q[..., 3:], 1e-3), np.clip(q[..., 3], 0, .97))

def D_tache(w=512, K=2):
    """fuite séchée au plafond, 1 à 2 m : plusieurs venues d'eau, liserés inégaux et mangés, cœur bruni, moisissure"""
    r = np.random.default_rng(97); W = w * K; y, x = (np.mgrid[:W, :W].astype("f4") + .5) / W * 2 - 1; moy, mi, fin = nuage(W, 6, 2, 6, .6), nuage(W, 34, 3, 5, .7), nuage(W, 170, 4, 2, .8); vo = np.zeros((W, W), "f4"); li = vo.copy()
    for i, (cx, cy, R, e) in enumerate(((.02, .0, .72, .8), (-.10, .06, .60, 1.), (.16, -.12, .46, .7), (-.22, .20, .33, 1.), (.05, .05, .30, .6), (.40, .30, .24, .6), (-.05, -.42, .20, .5), (-.24, .22, .15, .8))):
        b = nuage(W, r.uniform(2.5, 4.5), 20 + i, 6, .58) * .15 + .02 * mi; f = np.hypot((x - cx) * r.uniform(.88, 1.15), y - cy) / R + b; s = (1 - f) * R; force = pente(nuage(W, 4, 40 + i, 4) + .3 * mi, -.7, 1.3) ** 1.3; li = np.maximum(li, e * force * np.exp(np.where(s > 0, -s / .028, s / .007))); vo = np.maximum(vo, e * pente(s, -.012, .02) * (.30 + .45 * np.exp(-np.maximum(s, 0) / .10) + .10 * moy))
    bord = pente(1 - np.hypot(x, y), .04, .16); fui = np.exp(-(np.hypot(x + .22, y - .20) / .16) ** 2); mo = pente(fin * .55 + mi * .6 + 1.5 * fui + .5 * moy, 1.75, 2.6) * (vo > .1)
    a = np.clip(vo * .62 * (1 + .12 * mi + .06 * fin) + li * .55 + .35 * fui * vo, 0, .9); c = mel(V(.46, .35, .20), V(.27, .175, .085), np.clip(li * 1.1 + fui * .5, 0, 1)[..., None]) * (1 + .06 * mi + .05 * fin)[..., None]; c = mel(c, V(.10, .10, .08), mo[..., None] * .9); a = np.maximum(a, mo * .75) * bord; q = reduit(np.dstack([c * a[..., None], a]), w, w); decalque("D_tache", q[..., :3] / np.maximum(q[..., 3:], 1e-3), q[..., 3])

# ---------------------------------------------------------------- façades lointaines : matière seule, les fenêtres viennent du kit
def F_brick(): depuis("F_brick", "W_brique")
def F_plaster(): depuis("F_plaster", "W_enduit")
def depuis(nom, src):
    lit = lambda s: Image.open(next(p for d in (OUT, TEX) for p in (f"{d}/{src}{s}.png",) if os.path.exists(p))).convert("RGB").resize((1024, 1024), Image.LANCZOS)
    for s in ("", "_nor"): a = np.asarray(lit(s)); Image.fromarray(np.dstack([a, np.full((1024, 1024), 255, "u1")]), "RGBA").save(f"{OUT}/{nom}{s}.png")
    print(nom, "d'après", src)

if __name__ == "__main__":
    PH, OUT = sys.argv[1:3]
    for q in sys.argv[3:]: globals()[q]()

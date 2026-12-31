# Sols du terrain sans répétition visible : chaque image est recomposée à partir de morceaux
# (décalés, tournés, choisis pour ne pas montrer deux fois le même détail) de plusieurs photos CC0.
# Couleur, relief et masque sont recomposés avec les mêmes poids. L'image reste raccordable et garde sa taille.
# Usage : python sols.py <textures d'origine> <photos 2k> <sortie> [snow prairie rock asphalt]
import sys, math, os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
Image.MAX_IMAGE_PIXELS = None
N = 4096
ORI, PH, OUT = sys.argv[1:4]

def img(p, t, mode='RGB'):
    return np.asarray(Image.open(p).convert(mode).resize((t, t), Image.LANCZOS)).astype('f4')

def flou(a, s):
    return gaussian_filter(a, (s, s) + (0,) * (a.ndim - 2), mode='wrap')

def origine(n):
    e = 'png' if n == 'asphalt' else 'jpg'
    return f'{ORI}/T_{n}.{e}', f'{ORI}/T_{n}_nor.{e}', f'{ORI}/T_{n}_mask.png'

def source(n, t):
    """couleur 3, relief xy 2, masque (occlusion, hauteur, lissé) 3, à t pixels de côté"""
    if n.startswith('T:'):
        c, r, m = origine(n[2:]); a = img(c, t); b = img(r, t) / 127.5 - 1; k = img(m, t, 'RGBA')[..., 1:]
    else:
        a = img(f'{PH}/{n}_d_2k.jpg', t); b = img(f'{PH}/{n}_n_2k.jpg', t) / 127.5 - 1; arm = img(f'{PH}/{n}_a_2k.jpg', t); h = img(f'{PH}/{n}_h_2k.jpg', t)[..., 0]
        k = np.stack([arm[..., 0], h, 255 - arm[..., 1]], -1)
    return a, b[..., :2] - b[..., :2].mean((0, 1)), k

def cale(x, m, s, force=1.):
    """ramène moyenne et contraste à ceux voulus, canal par canal (contraste commun)"""
    k = (s.mean() / max(x.std((0, 1)).mean(), 1e-3)) ** force
    return (x - x.mean((0, 1))) * k + m

def bruit(rng, t, cycles):
    """bruit raccordable entre -1 et 1"""
    a = flou(rng.standard_normal((t, t)).astype('f4'), t / cycles / 4); return a / (np.abs(a).max() + 1e-9)

def fissures(rng, L, liste):
    """distance (m) à des fissures tracées au hasard sur le tore, et largeur locale"""
    t = N; masque = np.zeros((t, t), bool); lar = np.zeros((t, t), 'f4')
    def trace(p, a, lg, w, prof=0):
        pas = .012; n = int(lg / pas); cible = a
        for i in range(n):
            if i % 9 == 0: cible = a + rng.normal(0, .75)
            q = cible + rng.normal(0, .35); p = p + pas * np.array([math.cos(q), math.sin(q)])
            f = min(1, 3 * i / n, 3 * (n - i) / n) if prof == 0 else (n - i) / n
            e = w * (.35 + .65 * f) * rng.uniform(.6, 1.3)
            for u in np.linspace(0, 1, 5):
                x, y = ((p + u * pas * np.array([math.cos(q), math.sin(q)])) / L * t).astype(int) % t; masque[y, x] = True; lar[y, x] = max(lar[y, x], e)
            if prof < 2 and rng.random() < .006: trace(p.copy(), a + rng.choice([-1, 1]) * rng.uniform(.5, 1.1), lg * rng.uniform(.12, .3), w * .6, prof + 1)
    for x, y, a, lg, w in liste: trace(np.array([x, y]) * L, a, lg, w)
    B = 200; m = np.pad(masque, B, mode='wrap'); l = np.pad(lar, B, mode='wrap')
    d, (iy, ix) = distance_transform_edt(~m, return_indices=True)
    return (d * L / t)[B:-B, B:-B].astype('f4'), l[iy, ix][B:-B, B:-B].astype('f4')

# L : mètres couverts par l'image ; g : morceaux par côté ; srcs : (photo, mètres montrés, part, teinte, contraste, veto, planéité)
# veto > 0 : évite les détails sombres de la photo (fissures, saletés) ; < 0 : les recherche
SOLS = {
    'snow': dict(L=12.0, g=8, graine=3, net=5., clair=1.02, srcs=[('snow_02', 3.6, .60, (1, 1, 1.005), .8, 6, .9), ('T:snow', 4.6, .33, (1, 1, 1), 1., 6, .9), ('T:snow', 3.6, .07, (1, 1, 1), 1., -1.2, .9)]),
    'prairie': dict(L=8.25, g=8, graine=5, net=5., clair=1., srcs=[('T:prairie', 2.6, .42, (1, 1, 1), 1., 0, .7), ('sparse_grass', 2.2, .26, (.90, .99, .84), 1.05, 0, .7), ('withered_grass', 2.2, .17, (1.10, 1.08, 1.12), .95, 0, .7), ('leafy_grass', 2.1, .15, (1.0, 1.0, .95), .95, 0, .7)]),
    'rock': dict(L=12.0, g=7, graine=11, net=3.5, clair=1., srcs=[('T:rock', 5.0, .58, (1, 1, 1), 1., 1, .6), ('rock_face_04', 3.2, .24, (.96, .97, .97), 1.1, 0, .7), ('dark_rock_02', 3.4, .18, (1.0, 1.0, 1.0), 1.1, 0, .7)]),
    'asphalt': dict(L=9.0, g=9, graine=8, net=3., clair=1., srcs=[('T:asphalt', 3.2, .5, (1, 1, 1), 1., 12, .95), ('clean_asphalt', 2.6, .3, (1, 1, 1), .95, 4, .95), ('asphalt_04', 4.0, .2, (1.01, 1.0, 1.0), .6, 3, .95)]),
}

def sol(n):
    S = SOLS[n]; L = S['L']; g = S['g']; rng = np.random.default_rng(S['graine']); d = N / L; pas = L / g
    c0, r0, k0 = source('T:' + n, 1024); fin_c, fin_r, fin_k = source('T:' + n, N)
    mc = np.median(c0, (0, 1)) if n == 'snow' else c0.mean((0, 1)); sc = np.percentile(np.abs(fin_c - np.median(fin_c, (0, 1))), 68, axis=(0, 1)); sr = np.percentile(np.abs(fin_r), 68, axis=(0, 1)); mk = np.median(k0, (0, 1)); sk = fin_k.std((0, 1)); del fin_c, fin_r, fin_k
    src = []
    for nom, m, part, teinte, contraste, veto, plat in S['srcs']:
        t = int(round(m * d * 1.25)); a, b, k = source(nom, t)
        lent = flou(a.mean(2), t * .09); a = a * (lent.mean() / lent)[..., None] ** plat
        s1 = np.percentile(np.abs(a - np.median(a, (0, 1))), 68, axis=(0, 1)).mean(); a = (a - a.mean((0, 1))) * min(2.5, sc.mean() / s1) * contraste + mc * np.array(teinte, 'f4')
        b = b * min(3., sr.mean() / np.percentile(np.abs(b), 68, axis=(0, 1)).mean()); kk = (k - k.mean((0, 1))) * np.minimum(2.5, sk / (k.std((0, 1)) + 1e-3)) + mk
        g8 = np.asarray(Image.fromarray(a.mean(2)).resize((128, 128), Image.BOX)); sombre = np.maximum(0, np.median(g8) - g8 - 1.2 * np.percentile(np.abs(g8 - np.median(g8)), 60)) / 20
        src.append((np.concatenate([a, b, kk], 2).astype('f4'), m, veto, sombre))
    parts = np.array([s[2] for s in S['srcs']]); K = g * g; liste = np.concatenate([[i] * int(round(p * K)) for i, p in enumerate(parts)] + [[0] * K])[:K]; rng.shuffle(liste)
    som = np.zeros((N, N, 8), 'f4'); poids = np.full((N, N), 1e-20, 'f4'); R = 1.75 * pas; w = int(R * d); u = np.arange(-w, w) / d
    nx, ny = bruit(rng, N, 26) * pas * .55, bruit(rng, N, 26) * pas * .55
    for j in range(K):
        a, m, veto, sombre = src[liste[j]]; t = a.shape[0]; cx, cy = ((j % g) + .5 + rng.uniform(-.38, .38)) * pas, ((j // g) + .5 + rng.uniform(-.38, .38)) * pas
        th = rng.uniform(0, 2 * math.pi); co, si = math.cos(th), math.sin(th); rr = pas * .75 / m; best = None
        q = rng.uniform(-1, 1, (160, 2)); q = q[(q ** 2).sum(1) < 1] * rr
        for o in rng.random((60, 2)):  # meilleur endroit de la photo parmi 60
            e = sombre[((o[1] + q[:, 1]) * 128).astype(int) % 128, ((o[0] + q[:, 0]) * 128).astype(int) % 128].mean(); note = e * veto if veto > 0 else abs(e - .25) if veto < 0 else 0
            if best is None or note < best[0]: best = (note, o)
        ox, oy = best[1] * m; ix = (int(cx * d) + np.arange(-w, w)) % N; iy = (int(cy * d) + np.arange(-w, w)) % N; G = np.ix_(iy, ix)
        X, Y = np.meshgrid(u, u); X = X.astype('f4'); Y = Y.astype('f4'); D2 = (X + nx[G]) ** 2 + (Y + ny[G]) ** 2
        sx = ((co * X - si * Y + ox) / m * t) % t; sy = ((si * X + co * Y + oy) / m * t) % t; x0 = np.floor(sx).astype(int); y0 = np.floor(sy).astype(int); fx = (sx - x0)[..., None].astype('f4'); fy = (sy - y0)[..., None].astype('f4'); x0 %= t; y0 %= t; x1 = (x0 + 1) % t; y1 = (y0 + 1) % t
        v = (a[y0, x0] * (1 - fx) + a[y0, x1] * fx) * (1 - fy) + (a[y1, x0] * (1 - fx) + a[y1, x1] * fx) * fy
        rx, ry = v[..., 3].copy(), -v[..., 4]; v[..., 3] = co * rx + si * ry; v[..., 4] = -(-si * rx + co * ry)
        p = np.exp(-S['net'] / pas ** 2 * 2.2 * D2 + (v[..., 6] - mk[1]) / 28).astype('f4') * np.clip((R - np.hypot(X, Y)) * 8, 0, 1)
        som[G] += v * p[..., None]; poids[G] += p
    som /= poids[..., None]; col, rel, mas = som[..., :3], som[..., 3:5], som[..., 5:]
    # nuances douces et raccordables, assez faibles pour ne pas signer la répétition
    f = {'snow': .020, 'prairie': .07, 'rock': .05, 'asphalt': .035}[n]; col *= 1 + f * bruit(rng, N, 9)[..., None]
    if n == 'prairie': col *= 1 + bruit(rng, N, 14)[..., None] * np.array([.05, -.02, .03], 'f4')
    if n == 'asphalt':
        # beaucoup de petites fissures réparties partout : aucune n'est assez grande pour qu'on la reconnaisse d'un carreau à l'autre
        dist, lar = fissures(rng, L, [((i % 5 + rng.uniform(.1, .9)) / 5, (i // 5 + rng.uniform(.1, .9)) / 5, rng.uniform(0, 6.28), rng.uniform(.5, 1.5), rng.uniform(.0016, .003)) for i in range(25)])
        creux = np.exp(-(dist / lar) ** 2 / 1.2) * np.clip(lar / .0035, .35, 1); bord = np.exp(-dist / .02) * np.clip(lar / .004, 0, 1); col *= (1 - .6 * creux - .08 * bord)[..., None]
        h = -flou(creux, .8) * 2.2; rel[..., 0] -= (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5; rel[..., 1] += (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5
        mas[..., 0] *= 1 - .6 * creux; mas[..., 1] -= 90 * creux; mas[..., 2] *= 1 - .8 * creux
    if n == 'asphalt': g1 = col.mean(2, keepdims=True); col = g1 + (col - g1) * .55  # gravillons colorés éteints
    lent = flou(col.mean(2), N / (18 if n == 'asphalt' else 7)); col *= (lent.mean() / lent)[..., None]  # aucune tache large qui se répéterait
    col *= mc * S['clair'] / col.mean((0, 1)); rel -= rel.mean((0, 1)); q = np.sqrt((rel ** 2).sum(2)); rel *= np.minimum(1, .93 / (q + 1e-6))[..., None]; z = np.sqrt(np.clip(1 - (rel ** 2).sum(2), .05, 1))
    u8 = lambda x: np.clip(x + .5, 0, 255).astype('u1'); nor = u8(np.stack([rel[..., 0], rel[..., 1], z], -1) * 127.5 + 127.5); mm = np.dstack([np.zeros((N, N), 'u1'), u8(mas)]); os.makedirs(OUT, exist_ok=True)
    if n == 'asphalt':
        Image.fromarray(u8(col)).save(f'{OUT}/T_{n}.png'); Image.fromarray(np.dstack([nor, np.full((N, N), 255, 'u1')])).save(f'{OUT}/T_{n}_nor.png'); Image.fromarray(mm, 'RGBA').save(f'{OUT}/T_{n}_mask.png')
    else:
        Image.fromarray(u8(col)).save(f'{OUT}/T_{n}.jpg', quality=93, subsampling=0); Image.fromarray(nor).save(f'{OUT}/T_{n}_nor.jpg', quality=93, subsampling=0); Image.merge('RGBA', [Image.fromarray(mm[..., i]).resize((2048, 2048), Image.BOX) for i in range(4)]).save(f'{OUT}/T_{n}_mask.png')
    print(n, 'moyenne', col.mean((0, 1)).round(1), 'relief', rel.std((0, 1)).round(3), 'masque', mas.mean((0, 1)).round(), flush=True)

for n in sys.argv[4:] or SOLS: sol(n)

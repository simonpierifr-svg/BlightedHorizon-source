"""Construction du joueur et kit de façade : matières et maillages.
  kit2.py matieres <cache> <Resources/Textures>   planches C_* (clayonnage calculé ici, le reste à partir de photos Poly Haven CC0)
  kit2.py facades <Resources/Kit>                 maillages du kit (descente, clim, angle, volets, balcon), écrits au format natif d'Unity
  kit2.py pierres <cache>                         contours des pierres de C_pierre en saillie, à recopier dans BuildingBlock.cs
Les murs du joueur sont dessinés par BuildingBlock.cs (FormesConstruction). Unités : mètres."""
import sys, os, math, random, re, json, struct, urllib.request
import numpy as np
from PIL import Image, ImageFilter

# ================================================================ images
def lire(p, t=None, gris=False):
    im = Image.open(p).convert("L" if gris else "RGB")
    if t: im = im.resize(t, Image.LANCZOS)
    return np.asarray(im).astype("f4") / 255

def ecrire(a, p, q=92):
    Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype("u1")).save(p, **({"quality": q, "subsampling": 0} if p.endswith("jpg") else {"optimize": True}))

def photo(cache, i, c, t=None):
    """carte 1k d'une matière Poly Haven : d couleur, n relief, a ombre/rugosité/métal, h hauteur"""
    p = f"{cache}/{i}_{c}_1k.jpg"
    if not os.path.exists(p):
        g = lambda u: urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "asset-fetch/1.0"}), timeout=120).read()
        f = json.loads(g("https://api.polyhaven.com/files/" + i)); open(p, "wb").write(g(f[dict(d="Diffuse", n="nor_gl", a="arm", h="Displacement")[c]]["1k"]["jpg"]["url"]))
    return lire(p, t)

def gris(a): return (a * [.3, .59, .11]).sum(-1, keepdims=True)
def sature(a, s): g = gris(a); return np.clip(g + (a - g) * s, 0, 1)
def mel(a, b, k): return a * (1 - k) + b * k
def pente(x, a, b): return np.clip((x - a) / (b - a), 0, 1)

def nuage(w, h, base, graine, oct=5):
    """bruit doux qui se raccorde des quatre côtés, entre 0 et 1"""
    r = np.random.default_rng(graine); s = np.zeros((h, w), "f4"); amp = 1.
    for o in range(oct):
        n = base * 2 ** o; g = r.random((max(1, round(n * h / w)), n), dtype="f4"); g = np.pad(g, 2, mode="wrap"); im = Image.fromarray(g)
        cx, cy = w / n, h / max(1, round(n * h / w)); W, H = round(cx * g.shape[1]), round(cy * g.shape[0])
        a = np.asarray(im.resize((W, H), Image.BICUBIC)); x, y = round(cx * 2), round(cy * 2); s += amp * (a[y:y + h, x:x + w] - .5); amp *= .55
    s -= s.min(); return (s / s.max())[..., None]

def masque(metal, ombre, lisse):
    h, w = metal.shape[:2]; m = np.zeros((h, w, 4), "f4"); m[..., 0:1] = metal; m[..., 1:2] = ombre; m[..., 3:4] = lisse; return m

def sortir(D, nom, coul, nor, m):
    ecrire(coul, f"{D}/{nom}.jpg", 91); ecrire(nor, f"{D}/{nom}_nor.jpg", 93); ecrire(m, f"{D}/{nom}_mask.png"); print(nom, coul.shape[:2])

# ================================================================ clayonnage : vraies baguettes tressées, photographiées d'en haut
def clayonnage(cache, D, T=1.5, px=1024):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = "CYCLES"; S.cycles.device = "CPU"; S.cycles.use_denoising = False
    S.render.resolution_x = S.render.resolution_y = px; S.view_settings.view_transform = "Raw"; S.render.image_settings.color_depth = "8"; S.render.film_transparent = False
    rnd = random.Random(7); photo(cache, "japanese_cedar_bark", "d")
    img = bpy.data.images.load(os.path.abspath(f"{cache}/japanese_cedar_bark_d_1k.jpg")); img.colorspace_settings.name = "Non-Color"
    mats = []
    for k in range(9):
        m = bpy.data.materials.new(f"b{k}"); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
        uv = N("ShaderNodeTexCoord"); mp = N("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (.5 if k < 8 else 1, 2, 1); mp.inputs["Location"].default_value = (rnd.random(), rnd.random(), 0); mp.inputs["Rotation"].default_value = (0, 0, math.pi / 2)
        t = N("ShaderNodeTexImage"); t.image = img; mu = N("ShaderNodeMix"); mu.data_type = "RGBA"; mu.blend_type = "MULTIPLY"; mu.inputs[0].default_value = 1
        g = rnd.uniform(.0, 1); c = [a * (1 - g) + b * g for a, b in zip((2.0, 1.75, 1.45), (2.9, 2.45, 1.9))]
        if k in (2, 5): c = [1.5, 1.4, 1.3]
        if k == 8: c = [3.6, 3.15, 2.35]
        mu.clamp_result = False; mu.inputs[7].default_value = (*c, 1); L(uv.outputs["UV"], mp.inputs[0]); L(mp.outputs[0], t.inputs[0]); L(t.outputs[0], mu.inputs[6])
        geo = N("ShaderNodeNewGeometry"); bu = N("ShaderNodeBump"); bu.inputs["Distance"].default_value = .003; L(t.outputs[0], bu.inputs["Height"])
        no = N("ShaderNodeVectorMath"); no.operation = "MULTIPLY_ADD"; no.inputs[1].default_value = no.inputs[2].default_value = (.5, .5, .5); L(bu.outputs[0], no.inputs[0])
        ao = N("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = .07; ao.samples = 8
        se = N("ShaderNodeSeparateXYZ"); L(geo.outputs["Position"], se.inputs[0]); hh = N("ShaderNodeMapRange"); hh.inputs[1].default_value = -.04; hh.inputs[2].default_value = .06; L(se.outputs["Z"], hh.inputs[0])
        em = N("ShaderNodeEmission"); ou = N("ShaderNodeOutputMaterial"); L(em.outputs[0], ou.inputs[0])
        mats.append((m, em, dict(coul=mu.outputs[2], nor=no.outputs[0], ao=ao.outputs["AO"])))
    def tige(pts, r, k):
        cu = bpy.data.curves.new("t", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = 1; cu.bevel_resolution = 3; cu.resolution_u = 3; cu.use_fill_caps = True
        sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1); cu.materials.append(mats[k][0])
        for q, p, a in zip(sp.points, pts, r): q.co = (*p, 1); q.radius = a
        sp.use_smooth = True; o = bpy.data.objects.new("t", cu); S.collection.objects.link(o); return o
    def bouge(o, d): c = o.copy(); c.location = d; S.collection.objects.link(c)
    # pieux
    pas = T / 6
    for i in range(-1, 8):
        rnd.seed(100 + i % 6); r = rnd.uniform(.017, .022); w = rnd.uniform(-.012, .012); k = rnd.randrange(8)
        tige([((i + .5) * pas + w * math.sin(2 * math.pi * j / 24 + i % 6), -T / 6 + j * T / 18, 0) for j in range(25)], [r] * 25, k)
    # baguettes : dessus, dessous, une rangée sur deux à l'envers
    n = 58; dy = T / n; X = [-.1 + j * pas / 6 for j in range(int((T + .2) / pas * 6) + 2)]
    for i in range(-2, n + 2):
        q = i % n; rnd.seed(900 + q); r0 = rnd.uniform(.0105, .0165); ph = rnd.random() * 6.3; a = rnd.uniform(.002, .007); k = rnd.randrange(8); b = rnd.uniform(-.003, .003)
        f = lambda x: ((q % 2) * 2 - 1) * math.cos(math.pi * (x / pas - .5)) * -1
        pts = [(x, i * dy + b + a * math.sin(2 * math.pi * x / T + ph) + a * .5 * math.sin(6 * math.pi * x / T + ph * 2), .028 * f(x) + .003 * math.sin(4 * math.pi * x / T + ph)) for x in X]
        tige(pts, [r0 * (1 + .16 * math.sin(2 * math.pi * x / T + ph * 3)) for x in X], k)
        if q % 7 == 3:  # bout de baguette qui dépasse
            x0 = rnd.uniform(.2, T - .2); an = rnd.uniform(-.5, .5); l = rnd.uniform(.12, .22); o = tige([(x0 + l * u, q * dy + math.sin(an) * l * u, .012 + .05 * u ** 1.5) for u in (0, .3, .6, .85, 1)], [.008, .008, .007, .006, .003], k)
            if i == q: [bouge(o, d) for d in ((T, 0, 0), (-T, 0, 0), (0, T, 0), (0, -T, 0))]
    # brins de paille coincés
    rnd.seed(5)
    for i in range(230):
        x, y, an, l = rnd.uniform(0, T), rnd.uniform(0, T), rnd.gauss(0, .5) + (math.pi / 2 if i % 4 == 0 else 0), rnd.uniform(.08, .24); z = rnd.uniform(.018, .042); c = rnd.uniform(-.03, .03)
        o = tige([(x + math.cos(an) * l * u - math.sin(an) * c * u * u, y + math.sin(an) * l * u + math.cos(an) * c * u * u, z + .01 * math.sin(3 * u)) for u in (0, .25, .5, .75, 1)], [.0016, .0018, .0018, .0016, .0012], 8)
        for d in ((T, 0, 0), (-T, 0, 0), (0, T, 0), (0, -T, 0)): bouge(o, d)
    bpy.ops.mesh.primitive_plane_add(size=6, location=(T / 2, T / 2, -.035)); bpy.context.object.data.materials.append(mats[2][0])
    ca = bpy.data.objects.new("c", bpy.data.cameras.new("c")); ca.data.type = "ORTHO"; ca.data.ortho_scale = T; ca.location = (T / 2, T / 2, 2); S.collection.objects.link(ca); S.camera = ca
    r = {}
    for p, e in (("coul", 24), ("nor", 24), ("ao", 48)):
        for m, em, so in mats: m.node_tree.links.new(so[p], em.inputs[0])
        S.cycles.samples = e; S.render.filepath = f"{cache}/clay_{p}.png"; bpy.ops.render.render(write_still=True); r[p] = lire(S.render.filepath)
    ao = r["ao"][..., :1]; n = nuage(px, px, 3, 3); c = r["coul"] * mel(.5, 1., ao) * mel(.8, 1.1, n); c = sature(c, .52) * [1., .97, .92]; c = c * mel(.78, 1.2, nuage(px, px, 40, 4, 2)[:, :1].repeat(px, 1))  # rangées plus ou moins grises
    sortir(D, "C_branchages", c, r["nor"], masque(ao * 0, ao, .12 + .1 * gris(c)))

# ================================================================ planches de matière
def matieres(cache, D):
    # maçonnerie : couleurs calmées, joints salis
    c, n, a = (photo(cache, "castle_wall_varriation", k) for k in "dna"); g = gris(c); s = nuage(1024, 1024, 3, 11)
    c = sature(c, .55); joint = pente(g, .64, .78); c = mel(c, c * [.74, .7, .64], joint) * mel(.72, .98, s); sortir(D, "C_pierre", c, n, masque(g * 0, np.clip(a[..., :1] * 1.3, 0, 1), (1 - a[..., 1:2]) * .55))
    # tôle : galvanisé rongé par la rouille
    c, n, a = (photo(cache, "rusty_metal_04", k) for k in "dna"); nu = a[..., 2:3]; s = nuage(1024, 1024, 4, 12)
    c = mel(mel(c, gris(c) * [1.25, 1.08, .92], .25) * mel(.95, 1.55, s), sature(c, .35) * [.8, .81, .8], nu); sortir(D, "C_tole", c, n, masque(nu * .85, a[..., :1], mel(.12, .46, nu) * mel(.75, 1.05, s)))
    # acier blindé
    c, n, a = (photo(cache, "metal_plate_02", k) for k in "dna"); s = nuage(1024, 1024, 4, 13); me = a[..., 2:3]
    c = sature(c, .6) * [1.12, 1.17, 1.2] * mel(.85, 1.35, s); sortir(D, "C_blinde", c, n, masque(np.clip(me, 0, .9), a[..., :1], np.clip((1 - a[..., 1:2]) * .8, .08, .6)))
    facade(cache, D)

BANDES = dict(zinc=(0, 256), peint=(256, 640), fer=(640, 832), noir=(832, 1024))  # lignes de C_facade, depuis le bas ; 1024 px = 2 m
def facade(cache, D):
    """C_facade : quatre bandes de métal qui se raccordent en longueur. C_bois_peint : peinture claire écaillée, teintée par le jeu"""
    c, n, a = (photo(cache, "rusty_metal_sheet", k) for k in "dna"); H = 1024; C = np.zeros((H, H, 3), "f4"); NO = np.zeros_like(C); MA = np.zeros((H, H, 4), "f4"); ox = pente(sature(c, 1.)[..., :1] - c[..., 2:3], .05, .16)
    for k, (nom, (y0, y1)) in enumerate(BANDES.items()):
        h = y1 - y0; lig = (np.arange(-8, h + 8) + [560, 60, 300, 800][k]) % 1024; l2 = np.clip(np.arange(-8, h + 8) + y0, 0, H - 1)
        cc, nn, aa, o = c[::-1][lig], n[::-1][lig], a[::-1][lig], ox[::-1][lig]; s = nuage(1024, 1024, 5, 20 + k)[:h + 16]; f = nuage(1024, 1024, 22, 30 + k)[:h + 16]; g = gris(cc)
        coulure = nuage(1024, 1024, 40, 40 + k, 3)[:1].repeat(h + 16, 0)
        if nom == "zinc": o = o * pente(s, .5, .85) * .6; col = mel(np.array([.47, .49, .5]) * mel(.72, 1.12, s) * mel(.9, 1.08, f), np.array([.68, .69, .67]), pente(f * s, .38, .55) * .5); me, li = .8 * (1 - o), mel(.42, .3, s)
        elif nom == "peint": o = o * pente(s, .45, .8) * .85; col = np.array([.6, .585, .53]) * mel(.68, 1.05, s) * mel(.8, 1., coulure) * mel(.93, 1.04, f); me, li = o * 0, mel(.34, .16, s)
        elif nom == "fer": o = np.clip(o * .6 + pente(f, .6, .85) * .5, 0, 1); col = np.array([.075, .075, .078]) * mel(.8, 1.5, f); me, li = .25 * (1 - o), mel(.3, .2, f)
        else: o = o * .3; col = np.array([.03, .031, .032]) * mel(.7, 1.6, f); me, li = o * 0, .18 + 0 * f
        rou = np.array([.23, .115, .06]) * mel(.6, 1.6, f); C[l2] = mel(col, rou, o); NO[l2] = nn; MA[l2] = masque(np.clip(me, 0, 1) * np.ones_like(g), aa[..., :1], mel(li, .1, o))
    sortir(D, "C_facade", C[::-1], NO[::-1], MA[::-1])
    c, n, a = (photo(cache, "wood_peeling_paint_weathered", k, (512, 512)) for k in "dna"); nu = pente(c[..., :1] - c[..., 2:3], .02, .16); s = nuage(512, 512, 4, 51); g = gris(c); g = g / g.mean()
    p = np.array([.84, .83, .8]) * mel(.8, 1.05, s) * np.clip(mel(1., g, .35), .6, 1.15); b = np.array([.42, .36, .3]) * np.clip(g, .5, 1.5); c = mel(p, b, nu)
    t = lambda z: np.rot90(z).copy(); n = t(n); n = np.stack([1 - n[..., 1], n[..., 0], n[..., 2]], -1)  # fil du bois debout
    sortir(D, "C_bois_peint", t(c), n, masque(t(nu) * 0, t(a[..., :1]), t(mel(.3, .1, nu))))

def pierres(cache, T=2.):
    """contours (7 points au plus) des pierres bien détachées, en mètres dans un carreau de T"""
    from scipy import ndimage as nd; from scipy.spatial import ConvexHull
    c, a = photo(cache, "castle_wall_varriation", "d"), photo(cache, "castle_wall_varriation", "a"); g = nd.gaussian_filter(gris(c)[..., 0], 1); ao = nd.gaussian_filter(a[..., 0], 1)
    L, n = nd.label(nd.binary_erosion((ao > .6) & (g < .62), iterations=4)); out = []
    for i, z in enumerate(nd.find_objects(L), 1):
        m = nd.binary_dilation(nd.binary_fill_holes(np.pad(L[z] == i, 8)), iterations=6); y, x = np.nonzero(m); s = len(x) * (T / 1024) ** 2
        if not .008 < s < .09: continue
        P = np.stack([x, y], 1).astype(float); h = ConvexHull(P)
        if len(x) / h.volume < .84: continue
        q = [P[k] for k in h.vertices]
        while len(q) > 7:  # retire le point qui compte le moins
            ai = [abs(np.cross(q[k] - q[k - 1], q[(k + 1) % len(q)] - q[k - 1])) for k in range(len(q))]; q.pop(int(np.argmin(ai)))
        q = [((p[0] + z[1].start - 8) * T / 1024, T - (p[1] + z[0].start - 8) * T / 1024) for p in q]
        if min(min(p) for p in q) < 0 or max(max(p) for p in q) > T: continue
        out.append((s, q))
    out.sort(key=lambda t: -t[0]); print(len(out), "pierres"); return out[:26]
# ================================================================ maillages du kit, dans le repère d'Unity : +Z vers la rue, Y en haut
V3 = lambda *a: np.array(a, "f8")
def unit(v): return v / max(1e-9, np.linalg.norm(v))

class Piece:
    """faces rangées par rôle de matière ; les rôles et leur ordre sont ceux du prefab"""
    def __init__(s, roles): s.r = {k: ([], [], [], []) for k in roles}
    def face(s, role, pts, n, uv):
        """polygone convexe ; n : une normale, ou une par point ; tourne dans le sens d'Unity"""
        P, N, U, T = s.r[role]; i = len(P); n = np.asarray(n, "f8"); nn = [n] * len(pts) if n.ndim == 1 else list(n); m = sum(nn)
        P += [np.asarray(p, "f8") for p in pts]; N += [unit(x) for x in nn]; U += [tuple(u) for u in uv]
        ok = np.dot(sum(np.cross(pts[k] - pts[0], pts[k + 1] - pts[0]) for k in range(1, len(pts) - 1)), m) >= 0
        for k in range(1, len(pts) - 1): T += [i, i + k, i + k + 1] if ok else [i, i + k + 1, i + k]
    def uv(s, role, bande, l, a, dl=0.):
        """l : mètres en longueur, a : mètres en travers. Le métal vise une bande de C_facade, le reste garde des mètres"""
        if role != "metal": return (l, a)
        y0, y1 = BANDES[bande]; h = (y1 - y0 - 16) / 512; a = abs(a) % (2 * h); a = 2 * h - a if a > h else a; return ((l + dl) / 2, (y0 + 8 + a * 512) / 1024)
    def boite(s, role, c, d, ch=0., x=(1, 0, 0), y=(0, 1, 0), b="fer", sauf=(), fil=None, ouvert=()):
        """boîte aux arêtes abattues ; sauf : faces cachées ('-z', '+y'...) ; ouvert : faces absentes dont les arêtes restent ; fil : axe du fil, 0 1 2"""
        c = np.asarray(c, "f8"); X = unit(np.asarray(x, "f8")); Y = np.asarray(y, "f8"); Y = unit(Y - X * np.dot(X, Y)); A = [X, Y, np.cross(X, Y)]; e = np.asarray(d, "f8") / 2; dl = float(abs(c).sum() * 1.7 % 2); fil = int(np.argmax(e)) if fil is None else fil
        for k in range(3):
            i, j = [q for q in range(3) if q != k]
            if j == fil or (i != fil and e[j] > e[i]): i, j = j, i
            for sg in (-1, 1):
                if "-+"[sg > 0] + "xyz"[k] in sauf: continue
                vide = "-+"[sg > 0] + "xyz"[k] in ouvert; q = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; F = lambda a, bb, g: c + A[i] * a * (e[i] - g) + A[j] * bb * (e[j] - g) + A[k] * sg * e[k]
                P = [F(a, bb, ch) for a, bb in q]; u = (lambda p: s.uv(role, b, np.dot(p, A[i]), np.dot(p - c, A[j]) + e[j], dl)) if role == "metal" else (lambda p: (np.dot(p, A[j]), np.dot(p, A[i]))) if role == "cadre" else (lambda p: (np.dot(p, A[i]), np.dot(p, A[j])) if abs(A[j][1]) >= abs(A[i][1]) else (np.dot(p, A[j]), np.dot(p, A[i])))
                if not vide: s.face(role, P, A[k] * sg, [u(p) for p in P])
                if ch and k < 2:  # quatre arêtes de chaque face k, partagées une seule fois
                    for m in range(k + 1, 3):
                        o = 3 - k - m
                        for sm in (-1, 1):
                            if "-+"[sm > 0] + "xyz"[m] in sauf: continue
                            G = lambda t, su: c + A[o] * t * (e[o] - ch) + (A[k] * sg * e[k] + A[m] * sm * (e[m] - ch) if su else A[k] * sg * (e[k] - ch) + A[m] * sm * e[m]); P = [G(-1, 1), G(1, 1), G(1, 0), G(-1, 0)]
                            s.face(role, P, A[k] * sg + A[m] * sm, [s.uv(role, b, np.dot(p, A[o]), .02 + .01 * n, dl) if role == "metal" else (p[0] + p[2], p[1]) for n, p in enumerate(P)])
        for z in ((a, bb, g) for a in (-1, 1) for bb in (-1, 1) for g in (-1, 1)):  # coins abattus
            if ch and not any("-+"[z[k] > 0] + "xyz"[k] in sauf for k in range(3)):
                P = [c + sum(A[k] * z[k] * (e[k] - (0 if k == m else ch)) for k in range(3)) for m in range(3)]; s.face(role, P, sum(A[k] * z[k] for k in range(3)), [s.uv(role, b, .01 * k, .02, dl) if role == "metal" else (P[k][0], P[k][1]) for k in range(3)])
    def tube(s, role, pts, r, n=16, b="zinc", bouts=(0, 0), dl=0.):
        """tuyau rond le long d'un chemin ; r : un rayon ou un par point ; bouts fermés ou non"""
        pts = [np.asarray(p, "f8") for p in pts]; r = [r] * len(pts) if np.isscalar(r) else r; L = 0; R = []; t0 = unit(pts[1] - pts[0]); u = unit(np.cross(t0, V3(1, 0, 0) if abs(t0[0]) < .8 else V3(0, 1, 0)))
        for i, p in enumerate(pts):
            t = unit(unit(pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)])); u = unit(u - t * np.dot(u, t)); w = np.cross(t, u); L += np.linalg.norm(p - pts[i - 1]) if i else 0
            dr = 0. if len(pts) < 2 else (r[min(i + 1, len(pts) - 1)] - r[max(i - 1, 0)]) / max(1e-4, np.linalg.norm(pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)])); dr = max(-1.5, min(1.5, dr))
            R.append([(p + (u * math.cos(a) + w * math.sin(a)) * r[i], u * math.cos(a) + w * math.sin(a) - t * dr, L) for a in (2 * math.pi * k / n for k in range(n))])
        tour = 2 * math.pi * max(r)
        for i in range(len(pts) - 1):
            for k in range(n):
                q = [(R[i][k], k), (R[i + 1][k], k), (R[i + 1][(k + 1) % n], k + 1), (R[i][(k + 1) % n], k + 1)]; s.face(role, [z[0][0] for z in q], [z[0][1] for z in q], [s.uv(role, b, z[0][2], tour * z[1] / n, dl) for z in q])
        for e, f in ((0, -1), (-1, 1)):
            if bouts[e]: s.face(role, [z[0] for z in R[e]], unit(pts[e] - pts[1 if e == 0 else -2]), [s.uv(role, b, .1 * math.cos(6.283 * k / n), .1 + .05 * math.sin(6.283 * k / n), dl) for k in range(n)])
    def tris(s): return sum(len(z[3]) // 3 for z in s.r.values())

def lire_asset(t):
    """maillage natif d'Unity : sommets (position, normale, tangente, uv) et triangles par sous-maillage"""
    n = int(re.search(r"m_VertexCount: (\d+)", t)[1]); v = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", t)[1]), "<f4").reshape(n, 12); i = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", t)[1]), "<u2")
    return v, [i[int(a) // 2:int(a) // 2 + int(b)] + int(c) for a, b, c in re.findall(r"firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: 0\n\s+baseVertex: (\d+)", t)]

def ecrire_asset(p, piece):
    """remplace la géométrie d'un .asset en gardant son nom, son identifiant et ses réglages"""
    t = open(p).read(); vs, idx, subs, lod = [], b"", "", ""; base = 0
    B = lambda a: "m_Center: {x: %.7g, y: %.7g, z: %.7g}\n@m_Extent: {x: %.7g, y: %.7g, z: %.7g}\n" % (*((a.min(0) + a.max(0)) / 2), *((a.max(0) - a.min(0)) / 2))
    for P, N, U, T in piece.r.values():
        P, N, U = (np.array(z, "f8") for z in (P, N, U)); T = np.array(T).reshape(-1, 3); tg, bt = np.zeros_like(P), np.zeros_like(P)
        for a, b, c in T:
            e1, e2, d1, d2 = P[b] - P[a], P[c] - P[a], U[b] - U[a], U[c] - U[a]; k = d1[0] * d2[1] - d2[0] * d1[1]
            if abs(k) < 1e-12: continue
            x, y = (e1 * d2[1] - e2 * d1[1]) / k, (e2 * d1[0] - e1 * d2[0]) / k
            for q in (a, b, c): tg[q] += x; bt[q] += y
        W = np.zeros((len(P), 12), "<f4"); W[:, :3] = P; W[:, 3:6] = N; W[:, 10:] = U
        for q in range(len(P)):
            x = tg[q] - N[q] * np.dot(N[q], tg[q]); x = unit(x) if np.linalg.norm(x) > 1e-9 else unit(np.cross(N[q], V3(.3, 1, .2))); W[q, 6:9] = x; W[q, 9] = -1. if np.dot(np.cross(N[q], x), bt[q]) < 0 else 1.
        subs += f"  - serializedVersion: 2\n    firstByte: {len(idx)}\n    indexCount: {T.size}\n    topology: 0\n    baseVertex: 0\n    firstVertex: {base}\n    vertexCount: {len(P)}\n    localAABB:\n      " + B(P).replace("@", "      ")
        lod += "    - serializedVersion: 2\n      m_Levels:\n      - m_IndexStart: 0\n        m_IndexCount: 0\n"; idx += (T + base).astype("<u2").tobytes(); vs.append(W); base += len(P)
    assert base < 65536; W = np.concatenate(vs); rm = lambda motif, par: re.sub(motif, lambda _: par, t, count=1, flags=re.S)
    t = rm(r"  m_SubMeshes:\n.*?(?=  m_Shapes:)", "  m_SubMeshes:\n" + subs); t = rm(r"m_IndexFormat: \d", "m_IndexFormat: 0"); t = rm(r"m_IndexBuffer: [0-9a-f]+", "m_IndexBuffer: " + idx.hex()); t = rm(r"m_VertexCount: \d+", f"m_VertexCount: {base}")
    t = rm(r"m_DataSize: \d+", f"m_DataSize: {W.nbytes}"); t = rm(r"_typelessdata: [0-9a-f]+", "_typelessdata: " + W.tobytes().hex()); t = rm(r"  m_LocalAABB:\n.*?(?=  m_CookingOptions)", "  m_LocalAABB:\n    " + B(W[:, :3].astype("f8")).replace("@", "    "))
    i = t.index("  m_MeshLodInfo:"); t = t[:i] + re.sub(r"    m_SubMeshes:\n.*", lambda _: "    m_SubMeshes:\n" + lod, t[i:], flags=re.S); open(p, "w").write(t); print(os.path.basename(p), base, "sommets", len(idx) // 6, "triangles")

def descente(l):
    s = Piece(["metal"]); z = .1; r = .052
    if l: s.tube("metal", [(0, 0, z), (0, 1, z)], r, 8); return s
    s.tube("metal", [(0, 0, z), (0, 1, z)], r, 16, bouts=(0, 1))
    s.tube("metal", [(0, 0, z), (0, .004, z), (0, .05, z), (0, .056, z)], [r, r + .006, r + .006, r], 16, dl=.7)  # emboîtement
    s.tube("metal", [(0, .7, z), (0, .7, z + 1e-4), (0, .718, z + 1e-4), (0, .718, z)], [r, r + .005, r + .005, r], 16, "fer")  # collier et sa patte au mur
    s.boite("metal", (0, .709, .025), (.022, .016, .05), b="fer", sauf=("-z", "+z")); s.boite("metal", (0, .709, .003), (.05, .06, .006), b="fer", sauf=("-z",))
    for x in (-1, 1): s.boite("metal", (x * (r + .014), .709, z), (.026, .016, .02), b="fer")
    return s

def descente_bas(l):
    s = Piece(["metal"]); z = .1; r = .052; ch = [(0, .45, z), (0, .2, z)] + [(0, .2 - .1 * math.sin(a), z + .1 - .1 * math.cos(a)) for a in ((.35, .7, 1.05) if not l else (.7,))]
    a = 1.05; f = V3(0, -math.cos(a), math.sin(a)); ch = [V3(*p) for p in ch]; ch.append(ch[-1] + f * .06)
    s.tube("metal", ch, r, 8 if l else 16)
    if l: return s
    e = ch[-1]; s.tube("metal", [e - f * .012, e - f * .01, e, e + f * .001], [r, r + .004, r + .004, r - .003], 16, dl=.3)
    n = 16; u = V3(1, 0, 0); w = np.cross(f, u); c = e - f * .045  # intérieur sombre du bec
    P = [(u * math.cos(q) + w * math.sin(q)) for q in (6.2832 * k / n for k in range(n))]; s.face("metal", [c + p * (r - .003) for p in P], f, [s.uv("metal", "noir", .1 * p[0], .1 + .05 * k / n) for k, p in enumerate(P)])
    for k in range(n): p, q = P[k], P[(k + 1) % n]; s.face("metal", [c + p * (r - .003), c + q * (r - .003), e + f * .002 + q * (r - .003), e + f * .002 + p * (r - .003)], [-p, -q, -q, -p], [s.uv("metal", "noir", .02 * k, .05), s.uv("metal", "noir", .02 * k + .02, .05), s.uv("metal", "noir", .02 * k + .02, .1), s.uv("metal", "noir", .02 * k, .1)])
    s.tube("metal", [(0, .214, z), (0, .218, z), (0, .25, z), (0, .256, z)], [r, r + .006, r + .006, r], 16, dl=.9); s.boite("metal", (0, .34, .025), (.022, .016, .05), b="fer", sauf=("-z", "+z")); s.tube("metal", [(0, .331, z), (0, .331, z + 1e-4), (0, .349, z + 1e-4), (0, .349, z)], [r, r + .005, r + .005, r], 16, "fer")
    return s

def clim(l):
    s = Piece(["metal"] if l else ["metal", "fond"]); x0, x1, y0, y1, z0, z1 = -.42, .42, .03, .56, .08, .4; M = "metal"; c = V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); d = (x1 - x0, y1 - y0, z1 - z0)
    if l:
        s.boite(M, c, d, b="peint", fil=0); return s
    s.boite(M, c, d, .008, b="peint", ouvert=("+z",), fil=0)
    fx, fy, R, n = -.13, .3, .205, 24; prof = .07; C = lambda k, r, z: V3(fx + r * math.cos(6.2832 * k / n), fy + r * math.sin(6.2832 * k / n), z); uf = lambda p: s.uv(M, "peint", p[0], p[1] - y0)
    ax, bx, ay, by = x0 + .008, x1 - .008, y0 + .008, y1 - .008; sx = .1  # façade percée d'un trou rond, puis un panneau plein
    def bord(k):
        a, b = math.cos(6.2832 * k / n), math.sin(6.2832 * k / n); q = min(((sx if a > 0 else ax) - fx) / a if abs(a) > 1e-6 else 9, ((by if b > 0 else ay) - fy) / b if abs(b) > 1e-6 else 9); return V3(fx + a * q, fy + b * q, z1)
    for k in range(n):
        p, q = bord(k), bord(k + 1); P = [C(k, R, z1), p] + ([V3(sx if p[0] + q[0] > 2 * fx else ax, by if p[1] + q[1] > 2 * fy else ay, z1)] if abs(p[0] - q[0]) > 1e-6 and abs(p[1] - q[1]) > 1e-6 else []) + [q, C(k + 1, R, z1)]; s.face(M, P, (0, 0, 1), [uf(p) for p in P])
        N = [V3(fx, fy, 0) - V3(*C(i, R, 0)) for i in (k, k + 1, k + 1, k)]; s.face(M, [C(k, R, z1), C(k + 1, R, z1), C(k + 1, R, z1 - prof), C(k, R, z1 - prof)], N, [s.uv(M, "noir", .05 * k, .02), s.uv(M, "noir", .05 * k + .05, .02), s.uv(M, "noir", .05 * k + .05, .09), s.uv(M, "noir", .05 * k, .09)])
    s.face("fond", [C(k, R, z1 - prof) for k in range(n)], (0, 0, 1), [(C(k, R, 0)[0], C(k, R, 0)[1]) for k in range(n)])
    P = [V3(sx, ay, z1), V3(bx, ay, z1), V3(bx, by, z1), V3(sx, by, z1)]; s.face(M, P, (0, 0, 1), [uf(p) for p in P])
    s.boite(M, (sx + .012, (y0 + y1) / 2, z1 + .002), (.004, y1 - y0 - .03, .006), b="noir", sauf=("-z",))
    # ventilateur : moyeu et cinq pales vrillées, dans l'ouverture
    s.tube(M, [(fx, fy, z1 - prof), (fx, fy, z1 - .035), (fx, fy, z1 - .025)], [.042, .042, .03], 10, "noir", (0, 1))
    for i in range(5):
        a = 6.2832 * i / 5 + .3; Q = []
        for r, da, dz in ((.035, .0, .012), (.12, .1, .016), (.188, .2, .012)):
            for sg in (-1, 1): t = a + da + sg * (.42 if r > .1 else .5); Q.append(V3(fx + r * math.cos(t), fy + r * math.sin(t), z1 - .05 - sg * dz))
        for j in (0, 2): s.face(M, [Q[j], Q[j + 1], Q[j + 3], Q[j + 2]], (.15 * math.cos(a + 1.5), .15 * math.sin(a + 1.5), 1), [s.uv(M, "fer", .2 * i, .03), s.uv(M, "fer", .2 * i + .1, .03), s.uv(M, "fer", .2 * i + .1, .1), s.uv(M, "fer", .2 * i, .1)])
    # grille : cercles et rayons de fil de fer, à plat devant l'ouverture
    for r in (.055, .092, .129, .166, R + .004):
        e = .003 if r < R else .009; z = z1 + .008
        for k in range(n): s.face(M, [C(k, r - e, z), C(k + 1, r - e, z), C(k + 1, r + e, z), C(k, r + e, z)], (0, 0, 1), [s.uv(M, "zinc" if r < R else "peint", r * k / 4, .1), s.uv(M, "zinc" if r < R else "peint", r * (k + 1) / 4, .1), s.uv(M, "zinc" if r < R else "peint", r * (k + 1) / 4, .11), s.uv(M, "zinc" if r < R else "peint", r * k / 4, .11)])
    for i in range(8): a = 6.2832 * i / 8 + .2; s.boite(M, (fx + .125 * math.cos(a), fy + .125 * math.sin(a), z1 + .005), (.165, .005, .005), x=(math.cos(a), math.sin(a), 0), y=(-math.sin(a), math.cos(a), 0), b="zinc", sauf=("-z", "-x", "+x"))
    for i in range(5): s.boite(M, (.262, .34 + i * .034, z1 + .003), (.23, .011, .008), b="peint", sauf=("-z",))  # ouïes du panneau
    s.boite(M, (.27, .14, z1 + .001), (.09, .05, .003), b="zinc", sauf=("-z",))  # plaque du fabricant
    for x in (-1, 1): s.boite(M, (x1 * x * .72, .022, .21), (.035, .016, .42), b="fer"); s.boite(M, (x1 * x * .72, -.09, .008), (.035, .22, .012), b="fer"); s.boite(M, (x1 * x * .72, -.075, .17), (.02, .37, .012), y=(0, .55, 1), b="fer")
    s.tube(M, [(x1 - .002, .13, .2), (x1 + .035, .13, .2), (x1 + .045, .12, .18), (x1 + .045, .1, .1), (x1 + .045, .1, .0)], .014, 8, "noir"); s.tube(M, [(x1 - .002, .2, .2), (x1 + .03, .2, .2), (x1 + .04, .19, .18), (x1 + .04, .18, 0)], .009, 6, "noir")
    s.tube(M, [(.2, .04, .1), (.2, -.02, .09), (.2, -.07, .025), (.2, -.6, .022)], .009, 6, "zinc", (0, 1))
    return s

def angle(l):
    """chaîne d'angle : pierres en harpe, sur un fond de joint continu"""
    s = Piece(["pierre"]); R = "pierre"; f, g, c = .034, .05, .012; rnd = random.Random(3); n = 8; h = 3.2 / n
    uf, us = (lambda p: (p[0], p[1])), (lambda p: (p[2] + .2, p[1]))
    def pan(a, b, y0, y1, e): P = [V3(-e, y0, e), V3(a, y0, e), V3(a, y1, e), V3(-e, y1, e)]; s.face(R, P, (0, 0, 1), [uf(p) for p in P]); P = [V3(-e, y0, e), V3(-e, y0, -b), V3(-e, y1, -b), V3(-e, y1, e)]; s.face(R, P, (-1, 0, 0), [us(p) for p in P])
    if not l: pan(.27, .27, 0, 3.2, f)
    for i in range(n):
        a, b = (.42, .27) if i % 2 else (.27, .42); y0, y1 = i * h + .005, (i + 1) * h - .005
        if l: a, b, y0, y1 = a, b, i * h, (i + 1) * h; pan(a, b, y0, y1, g); continue
        e = g - rnd.uniform(0, .004); a -= rnd.uniform(0, .02); b -= rnd.uniform(0, .02); I = [V3(a - c, 0, e), V3(-e + c, 0, e), V3(-e, 0, e - c), V3(-e, 0, -b + c)]; O = [V3(a, 0, 0), None, None, V3(-0., 0, -b)]; Y = V3(0, 1, 0)
        ya, yb = y0 + c, y1 - c; N = [V3(0, 0, 1), V3(-1, 0, 1), V3(-1, 0, 0)]
        for k in range(3): P = [I[k] + Y * ya, I[k + 1] + Y * ya, I[k + 1] + Y * yb, I[k] + Y * yb]; s.face(R, P, N[k], [(uf if k < 2 else us)(p) for p in P])
        D = [V3(0, 0, -(e - f + .004)), V3(c, 0, -c), V3(c, 0, -c), V3(e - f + .004, 0, 0)]  # retour vers le joint
        for sg, y, yy in ((-1, ya, y0), (1, yb, y1)):
            for k in (0, 2): P = [I[k] + Y * y, I[k + 1] + Y * y, I[k + 1] + D[k + 1 if k == 2 else 0] + Y * yy, I[k] + D[k + 1 if k == 2 else 0] + Y * yy]; s.face(R, P, N[k] + Y * sg, [(uf if k < 2 else us)(p) for p in P])
        P = [I[0] + Y * ya, I[0] + Y * yb, V3(a, y1, -.0), V3(a, y0, -.0)]; s.face(R, P, (1, 0, .4), [uf(p) + np.array([p[2], 0]) for p in P]); P = [I[3] + Y * ya, I[3] + Y * yb, V3(0, y1, -b), V3(0, y0, -b)]; s.face(R, P, (-.4, 0, -1), [us(p) + np.array([p[0], 0]) for p in P])
    if not l:
        for y, sg in ((0, -1), (3.2, 1)): s.face(R, [V3(-f, y, f), V3(.27, y, f), V3(.27, y, 0), V3(0, y, 0), V3(-f, y, 0)], (0, sg, 0), [(-f, f), (.27, f), (.27, 0), (0, 0), (-f, 0)]); s.face(R, [V3(-f, y, 0), V3(0, y, 0), V3(0, y, -.27), V3(-f, y, -.27)], (0, sg, 0), [(0, 0), (.03, 0), (.03, .27), (0, .27)])
    return s

def balcon(l):
    s = Piece(["pierre", "metal"]); M = "metal"; X, Z = 1.19, .92
    if l:
        s.boite("pierre", (0, .06, .485), (2.45, .12, .97), sauf=("-z",)); H = .98
        for a, b in (((-X, H, .02), (-X, H, Z)), ((X, H, .02), (X, H, Z)), ((-X, H, Z), (X, H, Z)), ((-X, .2, Z), (X, .2, Z))): a, b = V3(*a), V3(*b); s.boite(M, (a + b) / 2, (np.linalg.norm(b - a), .03, .04), x=b - a)
        for i in range(17): s.boite(M, (-X + 2 * X * i / 16, .57, Z), (.02, .82, .02), sauf=("-y", "+y"))
        for x in (-X, X):
            for i in range(4): s.boite(M, (x, .57, .1 + .2 * i), (.02, .82, .02), sauf=("-y", "+y"))
        return s
    s.boite("pierre", (0, .075, .485), (2.45, .09, .97), .014, sauf=("-z",)); s.boite("pierre", (0, .012, .465), (2.39, .05, .93), .008, sauf=("-z", "+y"))
    for x in (-1., 0, 1.): s.boite("pierre", (x, -.043, .24), (.15, .09, .48), .012, sauf=("-z", "+y")); s.boite("pierre", (x, -.122, .13), (.13, .09, .26), .012, sauf=("-z", "+y"))
    for a, b, e in (((-X, 0, .0), (-X, 0, Z), 0), ((X, 0, .0), (X, 0, Z), 0), ((-X, 0, Z), (X, 0, Z), .0)):
        a, b = V3(*a), V3(*b); L = np.linalg.norm(b - a); t = (b - a) / L; m = (a + b) / 2; Y = V3(0, 1, 0)
        s.boite(M, m + Y * 1.012, (L + .04, .014, .046), x=t, y=(0, 1, 0)); s.boite(M, m + Y * .996, (L, .018, .018), x=t, sauf=("+y", "-x", "+x"))  # main courante
        for y in (.88, .2): s.boite(M, m + Y * y, (L, .012, .03), x=t, sauf=("-x", "+x"))
        n = round(L / .118)
        for i in range(1, n):
            p = a + t * L * i / n; s.boite(M, p + Y * .59, (.014, .8, .014), x=(1, 0, 1), sauf=("-y", "+y"), fil=1)
            if i % 2: s.tube(M, [p + Y * q for q in (.525, .54, .555, .57)], [.007, .017, .017, .007], 4, "fer")  # olive forgée
            s.tube(M, [p - t * L / n * .5 + Y * .94 + t * .036 * math.cos(q) + Y * .046 * math.sin(q) for q in (6.2832 * k / 7 for k in range(8))], .005, 3, "fer") if i % 2 == 0 else None
    for x in (-X, X):
        s.boite(M, (x, .57, Z), (.034, .9, .034), .004, sauf=("-y",)); s.boite(M, (x, .124, Z), (.09, .01, .09)); s.tube(M, [(x, 1.018 + q, Z) for q in (0, .006, .012)], [.022, .02, .001], 8, "fer")
        s.boite(M, (x, .57, .012), (.05, .9, .012), sauf=("-z",))
    return s

def volets(l, vieux):
    """garde la fenêtre d'origine ; remplace les deux volets par le même vantail à lames, ouvert de chaque côté"""
    v, tri = vieux; s = Piece(["pierre", "fond", "cadre"])
    for role, t in zip(s.r, tri):
        P, N, U, T = s.r[role]; vu = {}
        for f in t.reshape(-1, 3):
            if role == "cadre" and abs(v[f, 0]).max() > .712: continue
            for i in f:
                if i not in vu: vu[i] = len(P); P.append(v[i, :3].astype("f8")); N.append(v[i, 3:6].astype("f8")); U.append(tuple(map(float, v[i, 10:12])))
                T.append(vu[i])
    W, H, y0, ep = .545, 1.5, .02, .034
    for cote, ouv in ((-1, 14.), (1, 24.)):
        q = Piece(["cadre"]); C = "cadre"
        if l: q.boite(C, (W / 2, y0 + H / 2, 0), (W, H, ep), fil=1)
        else:
            m = .062
            for x in (m / 2, W - m / 2): q.boite(C, (x, y0 + H / 2, 0), (m, H, ep), .004, fil=1)
            for y, h in ((y0 + .05, .1), (y0 + H * .46, .075), (y0 + H - .035, .07)): q.boite(C, (W / 2, y, 0), (W - 2 * m + .012, h, ep - .004), sauf=("-x", "+x"), fil=0)
            for a, b in ((y0 + .1, y0 + H * .46 - .0375), (y0 + H * .46 + .0375, y0 + H - .07)):
                n = round((b - a) / .052)
                for i in range(n): q.boite(C, (W / 2, a + (b - a) * (i + .5) / n, 0), (W - 2 * m + .012, .056, .007), y=(0, .82, -.57), sauf=("-x", "+x", "+y"), fil=0)
        a = math.radians(ouv); X = V3(cote * math.cos(a), 0, math.sin(a)); Zv = V3(-cote * math.sin(a), 0, math.cos(a)); O = V3(cote * .725, 0, .175); P, N, U, T = q.r[C]; i0 = len(s.r[C][0]); mir = cote < 0
        s.r[C][0].extend(O + X * p[0] + V3(0, 1, 0) * p[1] + Zv * p[2] for p in P); s.r[C][1].extend(X * p[0] + V3(0, 1, 0) * p[1] + Zv * p[2] for p in N); s.r[C][2].extend((u[0] + .31 * cote, u[1]) for u in U)
        s.r[C][3].extend(i0 + t for k in range(0, len(T), 3) for t in (T[k:k + 3][::-1] if mir else T[k:k + 3]))
    return s

def facades(D):
    import subprocess
    for nom, f in dict(kit_descente=descente, kit_descente_bas=descente_bas, kit_clim=clim, kit_angle=angle, kit_balcon=balcon).items():
        for l in (0, 1): ecrire_asset(f"{D}/{nom}_LOD{l}.asset", f(l))
    for l in (0, 1): p = f"{D}/kit_fenetre_etage_volets_LOD{l}.asset"; ecrire_asset(p, volets(l, lire_asset(open(p).read())))

if __name__ == "__main__":
    A = sys.argv[1:]
    if A[0] == "matieres": clayonnage(A[1], A[2]) if "sans_clay" not in A else None; matieres(A[1], A[2])
    elif A[0] == "facades": facades(A[1])
    elif A[0] == "pierres":
        for s, q in pierres(A[1]): print("new[] { " + ", ".join(f"{x:.3f}f, {y:.3f}f" for x, y in q) + " },")

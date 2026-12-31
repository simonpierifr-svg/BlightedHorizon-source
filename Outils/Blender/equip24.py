"""equip24.py <Resources/Props> <dossier des vues> [noms…] : équipement porté, objets posés et décor repris (vieillis, décousus, sans dessin déplacé).
Deux familles : « repeint » garde le maillage et ses coordonnées de texture et recuit ses images ; « modele » refait l'objet avec la forge."""
import sys, os, math, random, re, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import modeles_forge as mf
from forge import *
from forge import _pose
from arbres_unity import lire
from scipy import ndimage as nd
P, VUES, NOMS = sys.argv[1], sys.argv[2], sys.argv[3:]; TOUT = {}
SOURCE = os.environ.get("SOURCE", P)   # images d'avant vieillissement (commit 3373a1f2) : relire des images déjà vieillies les salirait deux fois
def fait(**k):
    def d(f): TOUT[f.__name__] = (f, k); return f
    return d
pi, sin, cos = math.pi, math.sin, math.cos

# ================================================================ reprise d'un modèle importé (maillage Unity conservé)
def ouvre(id, f=None, rgb=True):
    a = np.asarray(Image.open(f"{SOURCE}/{id}/{f}").convert("RGB"), "f4") / 255; return a
def maillage(id, parties=None, taille=None, nom=None):
    """maillage .asset -> objet Blender (z en haut, avant vers -Y) ; parties : numéros de sous-maillages ; taille : plus grande dimension en mètres"""
    t = open(f"{P}/{id}/{id}.prefab").read() if os.path.exists(f"{P}/{id}/{id}.prefab") else ""; a = lire(f"{P}/{id}/{nom or id}.asset"); F = [a["sub"][i] for i in (parties if parties is not None else range(len(a["sub"])))]; n = [len(f) for f in F]; F = np.concatenate(F); p = a["pos"]
    couche = "-0.70710" in t; q = np.c_[p[:, 0] * -1, p[:, 1], p[:, 2]] if couche else np.c_[-p[:, 0], -p[:, 2], p[:, 1]]; q = q * (taille / np.ptp(q[np.unique(F)], 0).max() if taille else 1); q = q - q[np.unique(F)].min(0) * [0, 0, 1]
    me = bpy.data.meshes.new(id); me.from_pydata(q.tolist(), [], F[:, ::-1].tolist()); vi = np.empty(len(me.loops), "i4"); me.loops.foreach_get("vertex_index", vi)
    for c in ("img", "UVMap"): me.uv_layers.new(name=c).data.foreach_set("uv", a["uv"][vi].ravel().astype("f4"))
    me.polygons.foreach_set("use_smooth", [True] * len(F)); me.uv_layers.active = me.uv_layers["UVMap"]; o = bpy.data.objects.new(id, me); bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); PIECES.append(o); return o
def tableau(nom, a):
    h, w = a.shape[:2]; b = bpy.data.images.new(nom, w, h); q = np.ones((h, w, 4), "f4"); q[..., :3] = a[::-1]; b.pixels.foreach_set(q.ravel()); b.pack(); return b
def cuire(o, m, tex, ech=5, tout=True):
    """cuit couleur, rugosité, métal, ombre et relief dans les coordonnées existantes"""
    o.data.materials.clear(); o.data.materials.append(m.m); bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; sc = bpy.context.scene
    x = m.n("ShaderNodeCombineColor"); m.l(m.sock(m.r), x.inputs[0]); m.l(m.sock(m.me), x.inputs[1]); m.rm = x.outputs[0]
    def passe(quoi, type_, e, tex):
        im = bpy.data.images.new("b", tex, tex, float_buffer=True); im.colorspace_settings.name = "Non-Color"; sc.cycles.samples = e; t = m.nt; m.cible.image = im; t.nodes.active = m.cible
        if quoi: t.links.new(m.sockc(getattr(m, quoi)), m.e.inputs["Color"]); t.links.new(m.e.outputs[0], m.out.inputs[0])
        else: t.links.new(m.b.outputs[0], m.out.inputs[0])
        bpy.ops.object.bake(type=type_, margin=12, use_clear=True); a = np.empty(tex * tex * 4, "f4"); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(tex, tex, 4)[::-1, :, :3]
    c = passe("c", "EMIT", ech, tex); q = passe("rm", "EMIT", min(ech, 3), tex)
    if not tout: return {"c": np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, None) ** (1 / 2.4) - .055), "r": q[..., 0]}
    ao = passe(None, "AO", 20, tex // 2)[..., 0]; n = passe(None, "NORMAL", ech, tex)
    return {"c": np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, None) ** (1 / 2.4) - .055), "r": q[..., 0], "m": q[..., 1], "ao": nd.zoom(ao, 2, order=1), "n": n}
U8 = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype("u1")
def reduit(a, t): return np.asarray(Image.fromarray(U8(a)).resize((t, t), Image.LANCZOS), "f4") / 255
def rang(id, b, t2=None):
    """trois images du format « scanné » ; t2 : côté du relief et du masque"""
    d = f"{P}/{id}/{id}"; T = b["c"].shape[0]; t2 = t2 or T; Image.fromarray(U8(b["c"])).save(d + "_diff_hd.jpg", quality=92); Image.fromarray(U8(b["n"])).resize((t2, t2), Image.LANCZOS).save(d + "_nor_gl_hd.jpg", quality=94)
    Image.fromarray(U8(np.stack([b["m"], .25 + .75 * b["ao"], np.zeros_like(b["ao"]), 1 - b["r"]], 2))).resize((t2, t2), Image.LANCZOS).save(d + "_vrai_mask_hd.png")
def bouche(a, masque, valide):
    """remplit les zones masquées par diffusion des couleurs voisines (pyramide)"""
    w = (valide & ~masque).astype("f4"); acc = np.zeros_like(a); tot = np.zeros(w.shape, "f4")
    for s in (2, 4, 8, 16, 32, 64, 128):
        k = nd.gaussian_filter(w, s) + 1e-7; g = np.stack([nd.gaussian_filter(a[..., i] * w, s) for i in range(3)], 2) / k[..., None]; p = np.clip(k * 6, 0, 1) * (1 - tot); acc += g * p[..., None]; tot += p
    acc /= np.maximum(tot, 1e-6)[..., None]; q = np.clip(nd.gaussian_filter((masque & valide).astype("f4"), 1.5) * 1.6, 0, 1) if masque.any() else 0; q = np.maximum(q, masque)[..., None]; return a * (1 - q) + acc * q
def poly(h, *L):
    i = Image.new("L", (h, h)); d = ImageDraw.Draw(i); [d.polygon([tuple(q) for q in p] if len(p) > 2 else [p[0], (p[1][0], p[0][1]), p[1], (p[0][0], p[1][1])], fill=255) for p in L]; return np.asarray(i) > 0
def lisse_lum(a, val, s):
    """luminance locale moyenne, bords d'îlots exclus"""
    l = a.mean(2) * val; return np.where(val, nd.gaussian_filter(l, s) / (nd.gaussian_filter(val.astype("f4"), s) + 1e-6), 1)
def etoffe(a, val, teinte, s=90, k=.9):
    """ramène un scan à une seule teinte de tissu en gardant plis et coutures"""
    t = np.array([int(teinte[i:i + 2], 16) / 255 for i in (0, 2, 4)], "f4"); r = a.mean(2) / np.maximum(lisse_lum(a, val, s), .02); return np.where(val[..., None], np.clip(t * np.clip(r, .15, 1.7)[..., None] ** k, 0, 1), a)
def brut(taille, s, g=0): r = nd.gaussian_filter(np.random.RandomState(g).randn(taille, taille), s, mode="wrap"); return ((r - r.mean()) / r.std()).astype("f4")

def raccorde(id, b, petit=9000, hors=None):
    """petits îlots de texture d'un scan : repris de la couleur des grands îlots voisins en 3D, sinon ils font des carrés"""
    from scipy.spatial import cKDTree
    a = lire(f"{P}/{id}/{id}.asset"); T = b.shape[0]; F = np.concatenate(a["sub"]); U = a["uv"] * [T, T]; U[:, 1] = T - U[:, 1]; X = a["pos"]; pos = np.zeros((T, T, 3), "f4"); cou = np.zeros((T, T), bool)
    for f in F:
        u = U[f]; x0, y0 = np.floor(u.min(0)).astype(int); x1, y1 = np.ceil(u.max(0)).astype(int); x, y = np.meshgrid(np.arange(max(0, x0), min(T, x1 + 1)), np.arange(max(0, y0), min(T, y1 + 1))); d = (u[1, 0] - u[0, 0]) * (u[2, 1] - u[0, 1]) - (u[2, 0] - u[0, 0]) * (u[1, 1] - u[0, 1])
        if abs(d) < 1e-6 or not x.size: continue
        q = x + .5 - u[0, 0], y + .5 - u[0, 1]; w1 = (q[0] * (u[2, 1] - u[0, 1]) - (u[2, 0] - u[0, 0]) * q[1]) / d; w2 = ((u[1, 0] - u[0, 0]) * q[1] - q[0] * (u[1, 1] - u[0, 1])) / d; k = (w1 >= -.02) & (w2 >= -.02) & (w1 + w2 <= 1.02); pos[y[k], x[k]] = X[f[0]] + w1[k][:, None] * (X[f[1]] - X[f[0]]) + w2[k][:, None] * (X[f[2]] - X[f[0]]); cou[y[k], x[k]] = True
    # îlots d'après les sommets partagés du maillage, pas d'après l'image (ils s'y touchent)
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    n, lab = connected_components(coo_matrix((np.ones(len(F) * 2), (np.r_[F[:, 0], F[:, 1]], np.r_[F[:, 1], F[:, 2]])), (len(X), len(X))), directed=False); e1, e2 = U[F[:, 1]] - U[F[:, 0]], U[F[:, 2]] - U[F[:, 0]]; aire = np.bincount(lab[F[:, 0]], np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]) / 2, n); im = Image.new("L", (T, T)); d = ImageDraw.Draw(im)
    for f in F[aire[lab[F[:, 0]]] < petit]: d.polygon([tuple(v) for v in U[f]], fill=255, outline=255)
    pt = (np.asarray(im) > 0) & cou & (hors if hors is not None else True); gr = cou & ~nd.binary_dilation(pt, iterations=3) & (hors if hors is not None else True); iy, ix = np.nonzero(gr); t = cKDTree(pos[iy, ix]); py, px = np.nonzero(pt); dd, j = t.query(pos[py, px], 24); c = b.copy(); c[py, px] = b[iy[j], ix[j]].mean(1); k = nd.binary_dilation(pt, iterations=4) & ~cou; g = nd.distance_transform_edt(~cou, return_distances=False, return_indices=True); c[k] = c[g[0][k], g[1][k]]; print("RACCORDE", id, int(pt.sum()), "px", n, "ilots", sorted(aire.astype(int))[-14:], flush=True); return c
@fait()
def bh_chemise_toile():
    a = ouvre("bh_chemise_toile", "bh_chemise_toile_swagshirt_diff.png"); val = nd.binary_opening(a.max(2) > .02)
    m = poly(1024, [(96, 165), (200, 165), (200, 262), (172, 300), (170, 470), (135, 535), (96, 535)], [(168, 318), (262, 430)], [(234, 28), (264, 132)], [(200, 245), (228, 292)], [(270, 0), (404, 0), (452, 95), (446, 172), (486, 200), (482, 250), (442, 254), (442, 318), (362, 322), (380, 418), (330, 418), (270, 330)],
             [(505, 60), (606, 172)], [(668, 62), (776, 110)], [(822, 68), (916, 186)], [(722, 34), (744, 52)], [(758, 442), (776, 464)], [(296, 570), (390, 656)], [(386, 696), (470, 1010)], [(530, 500), (570, 700)], [(566, 505), (616, 648)], [(622, 580), (664, 676)], [(0, 795), (62, 880)], [(95, 495), (158, 556)], [(2, 480), (32, 512)], [(956, 396), (974, 418)])
    m |= nd.binary_dilation((a.mean(2) < .5 * lisse_lum(a, val, 14)) & val & ~poly(1024, [(630, 630), (800, 760)], [(640, 0), (720, 70)]), iterations=2)
    b = etoffe(bouche(a, m & val, val), val, "9d9076", 70, 1.); b[~val] = np.array([.53, .485, .395]); col = poly(1024, [(640, 640), (756, 752)], [(648, 0), (716, 60)]) & (a.mean(2) < .3); b[col] = np.array([.2, .185, .155]); cap = poly(1024, [(0, 548), (249, 800)], [(56, 800), (214, 892)]) & (np.abs(a - a[660, 120]).max(2) < .03); b[nd.binary_dilation(cap, iterations=2)] = np.array([.085, .078, .066]); b = raccorde("bh_chemise_toile", b, 21000, ~nd.binary_dilation(cap | col, iterations=6))
    o = maillage("bh_chemise_toile"); t = M("toile", "ffffff", image=tableau("i", b), var=.25, ech=9, rug=.93, rayon=.004, usure=.45, sous=("b9ad92", 0, .95), sale=.55, crasse="2c2418", relief=.35, ech_relief=900, motif=taches(.5)); return "bh_chemise_toile", cuire(o, t, 1024)
def taches(force, ech=11., teinte="3a2d1c"):
    """grandes auréoles brunes et bas sali"""
    def f(s, co, c, r, me, h): z = s.math("MULTIPLY", s.rampe(s.bruit(s.co, ech, 7, .62, .8), .56, .72), force); c = s.mix(z, c, mf._lin2(teinte) if hasattr(mf, "_lin2") else teinte); return c, s.mixf(z, r, .95), me, h
    return f
@fait()
def bh_doudoune():
    a = ouvre("bh_doudoune", "bh_doudoune_pufferhoodie_diff.png"); val = nd.binary_opening(a.max(2) > .02, iterations=2); b = etoffe(a, val, "46505c", 110, 1.05); cap = (np.abs(a - a[850, 100]).max(2) < .05) & poly(1024, [(0, 690), (236, 990)]); b[nd.binary_dilation(cap, iterations=3)] = np.array([.05, .055, .06])
    o = maillage("bh_doudoune"); t = M("nylon", "ffffff", image=tableau("i", b), var=.3, ech=12, rug=.66, rayon=.005, usure=.35, sous=("77808a", 0, .8), sale=.6, crasse="241e17", relief=.3, ech_relief=260, motif=taches(.42, 9.)); return "bh_doudoune", cuire(o, t, 1024)
@fait()
def bh_masque_gaz():
    a = ouvre("bh_masque_gaz", "bh_masque_gaz_lambert1_diff.png"); l = a.mean(2); s = a.max(2) - a.min(2); y, x = np.mgrid[:1024, :1024]; bag = (l > .74); gris = (s < .1) & (l > .3) & ~bag; noir = l < .06; b = a.copy(); w = nd.gaussian_filter(gris.astype("f4"), 2)[..., None]; k = nd.gaussian_filter(bag.astype("f4"), 1.2)[..., None]
    b = b * (1 - w) + w * np.clip((l[..., None] / .56) ** 2.2 * np.array([.225, .235, .222]), 0, 1); b = b * (1 - k) + k * np.array([.40, .385, .35]) * (l[..., None] ** 1.5)
    o = maillage("bh_masque_gaz"); t = M("gomme", "ffffff", image=tableau("i", b), var=.35, ech=22, rug=.6, rayon=.0025, usure=.35, sous=("5e605b", 0, .7), sale=.6, crasse="17140f", poussiere=.18, relief=.25, ech_relief=700, motif=taches(.3, 30., "2a2620")); r = cuire(o, t, 1024)
    v = nd.binary_erosion(noir, iterations=3) & poly(1024, [(690, 640), (880, 1024)]); v = nd.gaussian_filter(v.astype("f4"), 2); r["r"] = r["r"] * (1 - v) + .12 * v; r["c"] = r["c"] * (1 - v[..., None]) + np.array([.045, .05, .048]) * v[..., None]; k = k[..., 0]; r["m"] = np.clip(k * 1.1, 0, 1) * (r["c"].mean(2) > .16) * .9; r["r"] = r["r"] * (1 - k) + .5 * k; return "bh_masque_gaz", r

@fait()
def bh_casque_chantier():
    a = ouvre("bh_casque_chantier", "bh_casque_chantier_blinn2sg_diff.png"); val = np.ones((1024, 1024), bool); m = poly(1024, [(776, 30), (956, 142)], [(790, 775), (930, 885)], [(925, 640), (1023, 770)], [(540, 790), (612, 910)], [(446, 768), (494, 816)], [(122, 180), (206, 262)]); b = bouche(a, m, val); l = b.mean(2, keepdims=True); b = np.clip((l + (b - l) * .8) * np.array([.93, .86, .9]), 0, 1)
    o = maillage("bh_casque_chantier", parties=[1]); t = M("coque", "ffffff", image=tableau("i", b), var=.35, ech=26, rug=.5, rayon=.0032, usure=.75, sous=("d9cf9a", 0, .8), sale=.75, crasse="2b2115", poussiere=.3, relief=.12, rayures=.75, motif=taches(.4, 24., "4a3a1e")); r = cuire(o, t, 1024)
    d = f"{P}/bh_casque_chantier/bh_casque_chantier_blinn2sg_"; Image.fromarray(U8(r["c"])).save(d + "diff.png"); Image.fromarray(U8(r["n"])).save(d + "normal.png"); return "", None

def gants(id, teinte, fil, **k):
    """coutures sellier sur la tranche des doigts, ourlet au poignet, paume usée"""
    for i, g in enumerate(("glove3", "glove2")):
        neuf(); a = ouvre(id, f"{id}_{g}_diff.png"); l = np.clip(a.mean(2) / max(.05, a.mean(2)[a.max(2) > .1].mean()), .55, 1.35); col = np.array([int(teinte[j:j + 2], 16) / 255 for j in (0, 2, 4)]); b = np.clip(col * l[..., None] ** .8, 0, 1); o = maillage(id, parties=[i], nom="bh_gants_toile")
        def mot(s, co, c, r, me, h):
            geo = s.n("ShaderNodeNewGeometry"); se = s.n("ShaderNodeSeparateXYZ"); s.l(geo.outputs["Normal"], se.inputs[0]); z = s.math("ABSOLUTE", se.outputs["Z"]); z = s.math("ADD", z, s.math("MULTIPLY", s.math("SUBTRACT", s.bruit(s.co, 60., 3), .5), .12))
            jo = s.math("SUBTRACT", 1., s.rampe(z, .05, .14)); a1 = s.rampe(z, .2, .28); a2 = s.math("SUBTRACT", 1., s.rampe(z, .46, .55)); pt = s.math("SUBTRACT", 1., s.rampe(s.voronoi(s.co, 230.), .36, .46)); st = s.math("MULTIPLY", s.math("MULTIPLY", a1, a2), pt)
            (cx, cy), (ax, ay) = (((.077, -.018), (.763, .646)), ((-.074, .051), (-.435, .901)))[i]; sp = s.n("ShaderNodeSeparateXYZ"); s.l(s.co, sp.inputs[0]); X, Y = s.math("SUBTRACT", sp.outputs["X"], cx), s.math("SUBTRACT", sp.outputs["Y"], cy); lo = s.math("ADD", s.math("MULTIPLY", X, ax), s.math("MULTIPLY", Y, ay)); la = s.math("SUBTRACT", s.math("MULTIPLY", X, -ay), s.math("MULTIPLY", Y, -ax)); tr = lambda v, a, b: s.math("MULTIPLY", s.rampe(v, a - .001, a + .001), s.math("SUBTRACT", 1., s.rampe(v, b - .001, b + .001))); dessus = s.rampe(se.outputs["Z"], .35, .55)
            pointille = lambda v: s.rampe(s.math("SINE", s.math("MULTIPLY", v, 1900.)), -.2, .3); lg = lambda d, w: s.math("SUBTRACT", 1., s.rampe(s.math("ABSOLUTE", d), w * .55, w))
            for q in (-1, 0, 1):                                                                 # trois nervures sur le dos de la main
                d = s.math("SUBTRACT", la, s.math("ADD", q * .0175, s.math("MULTIPLY", lo, q * .16))); z_ = s.math("MULTIPLY", tr(lo, -.05, .012 - .008 * abs(q)), dessus); jo = s.math("MAXIMUM", jo, s.math("MULTIPLY", lg(d, .0012), z_)); st = s.math("MAXIMUM", st, s.math("MULTIPLY", s.math("MULTIPLY", lg(s.math("SUBTRACT", d, .003), .0009), z_), pointille(lo)))
            for t_ in (-.110, -.072): d = s.math("SUBTRACT", lo, t_); st = s.math("MAXIMUM", st, s.math("MULTIPLY", lg(d, .0009), pointille(la)))
            jo = s.math("MAXIMUM", jo, lg(s.math("SUBTRACT", lo, -.0755), .0016))
            c = s.mix(s.math("MULTIPLY", jo, .75), c, s.mul(c, .3)); c = s.mix(s.math("MULTIPLY", st, .7), c, mf._lin2(fil)); u = s.math("MULTIPLY", s.rampe(s.bruit(s.co, 32., 7, .65), .5, .7), .55); c = s.mix(u, c, mf._lin2(k["usee"])); return c, r, me, s.math("ADD", s.math("ADD", h, s.math("MULTIPLY", jo, -1.6)), s.math("MULTIPLY", st, .9))
        t = M("gant", "ffffff", image=tableau("i", b), var=.35, ech=40, rug=.85, rayon=.002, usure=.4, sous=(k["usee"], 0, .9), sale=.7, crasse="1f170f", relief=k.get("relief", .4), ech_relief=k.get("er", 900), motif=mot); r = cuire(o, t, 1024, 3)
        d = f"{P}/{id}/{id}_{g}_"; Image.fromarray(U8(r["c"])).save(d + "diff.png"); Image.fromarray(U8(reduit(r["n"], 512))).save(d + "normal.png")
    return "", None
@fait()
def bh_gants_toile(): return gants("bh_gants_toile", "93866a", "4e4430", usee="b3a685", relief=.6)
@fait()
def bh_gants_cuir(): return gants("bh_gants_cuir", "5a3620", "a5814e", usee="80553a", er=500)

# ---------------------------------------------------------------- décor
@fait()
def rollershutter_door():
    a = ouvre("rollershutter_door", "rollershutter_door_diff_hd.png"); l = a.mean(2, keepdims=True); b = np.clip((l / .82) ** 1.7 * np.array([.47, .50, .49]), 0, 1); o = maillage("rollershutter_door", taille=3.08)
    def mot(s, co, c, r, me, h):
        co_ = s.echelle(s.co, (9, 9, .7)); v = s.math("MULTIPLY", s.rampe(s.bruit(co_, 1.6, 8, .7), .5, .78), .8); c = s.mix(v, c, mf._lin2("3a322a")); se = s.n("ShaderNodeSeparateXYZ"); s.l(s.co, se.inputs[0]); bas = s.math("SUBTRACT", 1., s.rampe(s.math("ADD", se.outputs["Z"], s.math("MULTIPLY", s.bruit(s.co, 5., 6, .65), .5)), .3, .85)); c = s.mix(s.math("MULTIPLY", bas, .75), c, mf._lin2("33281f")); return c, s.mixf(bas, r, .9), me, h
    t = M("rideau", "ffffff", image=tableau("i", b), var=.3, ech=2.2, rug=.6, rayon=.007, usure=.5, sous=("6d6f6c", 0, .5), rouille=.42, sale=.65, crasse="1f1a14", rayures=.4, motif=mot); return garde(o, t, "rollershutter_door", 2048)
def garde(o, t, id, T):
    """remplace la couleur et le lissé du masque, garde le relief"""
    r = cuire(o, t, T, 2, False); d = f"{P}/{id}/{id}"; Image.fromarray(U8(r["c"])).save(d + "_diff_hd.png"); k = np.asarray(Image.open(f"{SOURCE}/{id}/{id}_mask_hd.png").convert("RGBA")).copy(); s = k[..., 3].astype("f4") * np.clip((1.15 - r["r"]) / .6, .12, 1.); k[..., 3] = np.clip(s, 0, 255).astype("u1"); Image.fromarray(k).save(d + "_mask_hd.png"); return "", None
@fait()
def painted_wooden_chair_01():
    a = ouvre("painted_wooden_chair_01", "painted_wooden_chair_01_diff_hd.png"); sat = a.max(2) - a.min(2); w = nd.gaussian_filter((sat < .12).astype("f4"), 1.5)[..., None]; g = (.86 + .1 * brut(2048, 40, 3) * .5 + .05 * brut(2048, 6, 4) * .5)[..., None]; b = a * (1 - w) * .8 + w * np.clip((a / .85) ** 1.5 * np.array([.70, .69, .59]) * g, 0, 1); o = maillage("painted_wooden_chair_01", taille=.956)
    t = M("peinture", "ffffff", image=tableau("i", b), var=.3, ech=14, rug=.62, rayon=.0045, usure=1.5, sous=("6a4a2e", 0, .85), sale=.7, crasse="241b12", rayures=.55, motif=taches(.35, 9.)); return garde(o, t, "painted_wooden_chair_01", 2048)
@fait()
def coffee_table_round_01():
    a = ouvre("coffee_table_round_01", "coffee_table_round_01_diff_hd.png"); l = a.mean(2); w = nd.gaussian_filter((l > .45).astype("f4"), 1.5)[..., None]; dt = np.clip((l - lisse_lum(a, l > .45, 24)) * 3.5, -.4, .25)[..., None]; ve = np.exp(-(np.abs(brut(2048, 34, 8) + .55 * brut(2048, 9, 9)) / .055) ** 1.)[..., None]; nu = (.5 + .09 * brut(2048, 60, 5))[..., None] * np.array([1.0, .965, .89]); b = a * (1 - w) + w * np.clip((nu + dt) * (1 - .42 * ve), 0, 1); o = maillage("coffee_table_round_01", taille=1.30)
    def mot(s, co, c, r, me, h):
        se = s.n("ShaderNodeSeparateXYZ"); s.l(s.co, se.inputs[0]); haut = s.rampe(se.outputs["Z"], .43, .45)
        for x, y, R in ((.18, -.12, .042), (-.2, .1, .038), (-.15, .16, .042), (.3, .22, .05)):
            v = s.n("ShaderNodeVectorMath"); v.operation = "DISTANCE"; cb = s.n("ShaderNodeCombineXYZ"); s.l(se.outputs["X"], cb.inputs[0]); s.l(se.outputs["Y"], cb.inputs[1]); s.l(cb.outputs[0], v.inputs[0]); v.inputs[1].default_value = (x, y, 0); q = s.math("SUBTRACT", 1., s.rampe(s.math("ABSOLUTE", s.math("SUBTRACT", v.outputs["Value"], R)), .0015, .0045)); q = s.math("MULTIPLY", s.math("MULTIPLY", q, haut), s.rampe(s.bruit(s.co, 22. + x * 9, 4), .38, .6)); c = s.mix(s.math("MULTIPLY", q, .75), c, mf._lin2("3c2614"))
        z = s.math("MULTIPLY", s.rampe(s.bruit(s.co, 5.5, 8, .66, .6), .5, .72), .6); c = s.mix(z, c, mf._lin2("4a3d2b")); return c, s.mixf(z, r, .85), me, h
    t = M("pierre", "ffffff", image=tableau("i", b), var=.25, ech=7, rug=.42, rayon=.005, usure=.35, sous=("a49c8b", 0, .8), sale=.7, crasse="1f1912", rayures=.3, motif=mot); return garde(o, t, "coffee_table_round_01", 2048)
def epave(id, fichiers, peinture, g):
    """peinture passée, poussière et rouille ; même image, même taille"""
    import colorsys
    for f in fichiers:
        a = ouvre(id, f); T = a.shape[0]; mx, mn = a.max(2), a.min(2); l = a.mean(2); froid = np.clip((np.maximum(a[..., 2], a[..., 1] * .96) - a[..., 0]) * 9, 0, 1); froid = nd.gaussian_filter(froid, 1.2)[..., None]; violet = np.clip((a[..., 2] - a[..., 1]) * 6, 0, 1)[..., None]
        t = np.array([int(peinture[i:i + 2], 16) / 255 for i in (0, 2, 4)]); p = np.clip(t * (l[..., None] / .30) ** .95, 0, 1); b = a * (1 - froid) + p * froid; L = b.mean(2, keepdims=True); b = L + (b - L) * .78; b = b * (1 - violet * .8) + (L * np.array([1.06, 1., .92])) * violet * .8
        r = np.clip((brut(T, 14, g) + .8 * brut(T, 3, g + 1) - .85) * 1.6, 0, 1)[..., None] * froid; b = b * (1 - r * .8) + np.array([.26, .15, .09]) * (.65 + .5 * l[..., None]) * r * .8; d = np.clip(.42 + .3 * brut(T, 40, g + 2) + .12 * brut(T, 5, g + 3), 0, .85)[..., None] * np.clip(l[..., None] * 5, .15, 1) * .38; b = b * (1 - d) + np.array([.30, .265, .215]) * d; Image.fromarray(U8(b)).save(f"{P}/{id}/{f}")
    return "", None
@fait()
def sf_epave_berline(): return epave("sf_epave_berline", ["sf_epave_berline_material_1_diff.png"], "5b625c", 11)
@fait()
def sf_epave_berline2(): return epave("sf_epave_berline2", ["sf_epave_berline2_material_001_diff.png", "sf_epave_berline2_material_diff.png"], "6b6656", 21)
@fait()
def sf_epave_suv(): return epave("sf_epave_suv", ["sf_epave_suv_material_diff.png"], "566069", 31)

# ================================================================ modèles refaits
L2 = mf._lin2
def bois_or(nom, col, col2, ang=(0, 0, 0), e=1., **k):
    """bois dont les fibres suivent une pièce inclinée (ang : rotation qui ramène la pièce sur l'axe X)"""
    def f(s, co, c, r, me, h):
        v = s.echelle(s.echelle(s.co, (1, 1, 1), tuple(math.radians(x) for x in ang)), (e, 14 * e, 14 * e)); fib = s.bruit(v, 5., 10, .68, .6); fin = s.bruit(v, 26., 5, .7); c = s.mix(s.rampe(fib, .34, .68), L2(col), L2(col2)); c = s.mix(s.math("MULTIPLY", s.rampe(fin, .52, .72), .55), c, L2("1c120a")); g = s.math("MULTIPLY", s.rampe(s.bruit(s.co, k.get("eg", 9.), 6, .65), .5, .74), .55)
        return s.mix(g, c, L2("6f6a5c")), s.math("ADD", .68, s.math("MULTIPLY", fib, .22)), 0., s.math("ADD", s.math("MULTIPLY", fib, -.8), s.math("MULTIPLY", fin, -.5))
    k2 = {a: b for a, b in k.items() if a != "eg"}; return M(nom, col, motif=f, **{**dict(usure=.45, sous=("9a8362", 0, .85), sale=.65, crasse="120d08"), **k2})
def cuir(nom="cuir", col="4a3220", **k): return M(nom, col, col2="2c1c10", **{**dict(rug=.68, rayon=.002, usure=.7, sous=("8d6a45", 0, .82), relief=.4, ech_relief=520, sale=.6, ech=30), **k})
def bande(pts, l, ep, mat, normale=None, nv=3):
    """lanière plate le long d'une courbe, largeur l perpendiculaire à la courbe et à la normale donnée"""
    Q = [Vector(p) for p in pts]; n = len(Q); m = 6; R = []
    for i in range(n - 1):
        a, b, c, d = (Q[min(max(i + k, 0), n - 1)] for k in (-1, 0, 1, 2)); R += [.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) for t in (j / m for j in range(m))]
    R.append(Q[-1]); N = len(R) - 1
    def f(u, v):
        i = min(N, int(round(u * N))); t = (R[min(i + 1, N)] - R[max(i - 1, 0)]).normalized(); no = normale(R[i]) if normale else Vector((0, -1, 0)); w = t.cross(no).normalized(); return tuple(R[i] + w * (v - .5) * l)
    return nappe(f, N, nv, mat, ep)
def boucle_metal(c, l, h, mat, rot=(0, 0, 0), r=.0022):
    k = len(PIECES); tube([(-l / 2, 0, -h / 2), (l / 2, 0, -h / 2), (l / 2, 0, h / 2), (-l / 2, 0, h / 2)], r, mat, 6, 3, True); tube([(-l / 2, -.001, 0), (l * .55, -.0025, 0)], r * .7, mat, 6, 0); deplace(depuis(k), (0, 0, 0), rot); deplace(depuis(k), c)
def ecorche(o, seed, amp, bouts=None):
    """bois fendu : arêtes et bouts irréguliers"""
    for v in o.data.vertices: c = v.co; v.co = c + Vector((noise.noise(Vector((c.x * 22, c.y * 22, c.z * 5 + seed))), noise.noise(Vector((c.x * 22 + 9, c.y * 22, c.z * 5 + seed))), noise.noise(Vector((c.x * 60, c.y * 60, seed))) * (1.8 if bouts and (c.z > bouts[1] or c.z < bouts[0]) else .3))) * amp
    return o
def corde_tour(c, axe, r1, r2, r, mat, tours=5, pas=None):
    """tours de corde autour d'une section ovale ; axe : direction de la pièce"""
    k = len(PIECES); pas = pas or r * 1.9
    for i in range(tours): h = (i - (tours - 1) / 2) * pas; tube([(r1 * cos(t), r2 * sin(t), h + r * .5 * sin(t + i)) for t in [2 * pi * j / 14 for j in range(14)]], r, mat, 6, 2, True)
    q = Vector(axe).to_track_quat("Z", "Y").to_matrix().to_4x4(); [o.data.transform(Matrix.Translation(Vector(c)) @ q) for o in depuis(k)]

def _teintes(f, tab, **plus):
    """rejoue un modèle de la forge avec d'autres couleurs"""
    av = {n: getattr(mf, n) for n in ("acier", "plastique", "peint")}
    def g(b): return lambda nom="x", col="85837e", *a, **k: b(nom, tab.get(col, col), **{**k, **({"rug": a[0]} if a else {}), **plus.get(b.__name__, {})})
    try: [setattr(mf, n, g(b)) for n, b in av.items()]; f()
    finally: [setattr(mf, n, b) for n, b in av.items()]
@fait(tex=1024, tris=9000, metal=.72)
def bh_plastron_metal(): _teintes(mf.bh_plastron_metal, {"6e6b66": "aaa59b", "8d8a83": "bdb8ad", "6b2a20": "7d3427"}, acier=dict(sale=.5, rouille=.36, rug=.5))
@fait(tex=1024, tris=6000)
def bh_batterie(): _teintes(mf.bh_batterie, {"23262a": "3d4145", "1b1d20": "33363a", "8f1f17": "9a2a1f"}, plastique=dict(poussiere=.45, usure=.6, sous=("74777a", 0, .75)))

@fait(tex=1024, tris=11000)
def bh_plastron_bois():
    """sept planches cintrées, ceintures de cuir cloutées, brelages de corde, bretelles souples"""
    B = [bois_or("bois%d" % i, a, b, (0, 90, 0), 1.6, rayon=.003, eg=16.) for i, (a, b) in enumerate((("6f543a", "3d2a1a"), ("5a432e", "2f2014"), ("7b6248", "4a3524")))]; cu = cuir(); li = tissu("corde", "8d7a55", 1500., 1.2, rayon=.0014, sale=.6); cl = acier("clou", "8f8b83", .5, rayon=.001, rouille=.5); R = .42; rd = random.Random(7)
    X = np.linspace(-.187, .187, 7); Y = lambda x, e=0.: -(sqrt(R * R - x * x) - R) - e; H = []
    for i, x in enumerate(X):
        L = .455 + rd.uniform(-.02, .02) - .05 * (abs(x) / .187) ** 2; z0 = rd.uniform(0, .02) + .03 * (abs(x) / .187) ** 2; a = math.asin(x / R); H.append((z0, z0 + L)); o = boite((.0545, .0165, L), (0, 0, z0 + L / 2), B[(i * 2 + i // 3) % 3], .003, 2, decoupe=.03); ecorche(o, i * 3.1, .0028, (z0 + .02, z0 + L - .02)); deplace([o], (0, 0, 0), (0, rd.uniform(-1.2, 1.2), math.degrees(a))); deplace([o], (x, Y(x), 0))
    no = lambda p: Vector((p.x, -(R), 0)).normalized()
    for z in (.125, .345):
        bande([(x, Y(x, .0115 + .002 * noise.noise(Vector((x * 30, z * 9, 1)))), z + .004 * sin(x * 21 + z * 30)) for x in np.linspace(-.214, .214, 15)], .036, .004, cu, no); [rivet((x + rd.uniform(-.004, .004), Y(x, .0135), z + s_ * .009), .0048, cl, "-y") for x in X for s_ in (-1, 1)]
        for s_ in (-1, 1): bande([(s_ * .205, Y(.205, .010), z), (s_ * .218, Y(.21) + .012, z - .001), (s_ * .212, Y(.2) + .034, z - .006), (s_ * .19, Y(.2) + .05, z - .012)], .034, .004, cu, lambda p, s_=s_: Vector((s_, .15, 0)).normalized())
    for i in (0, 2, 4):
        x = (X[i] + X[i + 1]) / 2 + (.0 if i else .0); k = len(PIECES); [tube([(x + s_ * .026, Y(x, .013), .225), (x, Y(x, .017), .245 + .003 * s_), (x - s_ * .026, Y(x, .013), .265)], .003, li, 6) for s_ in (-1, 1)]; [tube([(x + s_ * .0265, Y(x, .0125), .222), (x + s_ * .0265, Y(x, .0125), .268)], .003, li, 6, 2) for s_ in (-1, 1)]
    for s_ in (-1, 1):                                                                     # bretelles : montent, passent l'épaule, retombent derrière
        bande([(s_ * .094, Y(.09, .012), .33), (s_ * .095, Y(.09, .0125), .40), (s_ * .096, Y(.09, .013), .465), (s_ * .1, Y(.09) - .006, .55), (s_ * .106, .03, .635), (s_ * .11, .07, .678), (s_ * .112, .104, .66), (s_ * .11, .118, .60), (s_ * .104, .121, .53), (s_ * .098, .117, .475)], .046, .0055, cu, lambda p: Vector((0, -1, .0)) if p.z < .5 and p.y < .05 else (Vector((0, p.y - .06, p.z - .59)).normalized() * (1 if p.y < .06 or p.z > .6 else 1)), 4)
        boucle_metal((s_ * .096, Y(.09, .019), .415), .058, .03, cl); [rivet((s_ * .095 + q, Y(.09, .0155), .352), .005, cl, "-y") for q in (-.012, .012)]
sqrt = math.sqrt
@fait(tex=1024, tris=11000)
def bh_jambieres_bois():
    """deux protège-tibias : lattes fendues sur un matelassage de toile, sangles de cuir qui font le tour du mollet"""
    B = [bois_or("bois%d" % i, a, b, (0, 90, 0), 1.8, rayon=.0028, eg=18.) for i, (a, b) in enumerate((("6f543a", "3d2a1a"), ("5d4630", "302115"), ("7d654b", "4b3726")))]; cu = cuir(); to = tissu("toile", "7d715a", 800., .8, col2="564c3a", rayon=.003, sale=.6); cl = acier("clou", "8f8b83", .5, rayon=.001, rouille=.45); rd = random.Random(5)
    for s_ in (-1, 1):
        k = len(PIECES); r = lambda z: .052 + .012 * z / .42
        nappe(lambda u, v: ((r(v * .39) + .0 + .004 * abs(sin(v * 26))) * sin((u - .5) * 3.5), -(r(v * .39) + .004 * abs(sin(v * 26))) * cos((u - .5) * 3.5), .014 + .392 * v), 22, 26, to, .006)
        for i, a in enumerate(np.linspace(-1.12, 1.12, 5)):
            L = .39 + rd.uniform(-.012, .012) + .022 * cos(a) ; z0 = rd.uniform(0, .01); rr = .067 + .006; o = boite((.0365, .0125, L), (0, 0, z0 + L / 2), B[(i + (s_ > 0)) % 3], .003, 2, decoupe=.03); ecorche(o, i * 2.3 + s_, .0024, (z0 + .015, z0 + L - .015))
            for v in o.data.vertices: v.co.y += -(.005 + .012 * v.co.z / .42) ; v.co.x *= .94 + .16 * v.co.z / .42
            deplace([o], (0, -.0625, 0)); deplace([o], (0, 0, 0), (0, 0, math.degrees(a)))
        for z in (.085, .3):
            q = lambda t, e=0.: ((r(z) + .0245 + e) * sin(t), -(r(z) + .0245 + e) * cos(t) * (1 if cos(t) > 0 else .8), z + .004 * sin(t * 2 + s_)); bande([q(t) for t in np.linspace(-pi, pi, 25)], .031, .0038, cu, lambda p: Vector((p.x, p.y, 0)).normalized()); t = .62; boucle_metal(q(t, .004), .036, .036, cl, (0, 0, math.degrees(t))); bande([q(t, .0035 + .002 * i) for i, t in enumerate(np.linspace(.75, 1.15, 5))], .026, .0034, cu, lambda p: Vector((p.x, p.y, 0)).normalized())
            [rivet(q(t, .002), .0042, cl, "-y") for t in (-.35, .1)]
        deplace(depuis(k), (s_ * .103, 0, 0), (0, 0, s_ * 5))
@fait(tex=1024, tris=11000)
def bh_barricade_piques():
    """pieux écorcés croisés deux à deux, taillés en pointe, liés à la corde sur une traverse"""
    C = (("5b4632", "33251a"), ("6f5a42", "43321f"), ("4a3a2b", "281d14")); li = tissu("corde", "94815c", 900., 1.2, rayon=.004, sale=.7); rd = random.Random(3); n = 7; W = 2.889; H = 1.563; dx = .37; an = {}
    for s_ in (-1, 1):
        for i, (a, b) in enumerate(C): an[s_, i] = bois_or("b%d%d" % (s_, i), a, b, (0, s_ * 58, 0), .8, rayon=.007, eg=5., usure=.55, sale=.7)
    pal = [bois_or("taille%d" % s_, "a58a62", "7d6443", (0, s_ * 58, 0), 1.2, rayon=.005, eg=7., usure=.3, sale=.55) for s_ in (-1, 1)]; tr = bois_or("traverse", "5d4a37", "36281b", (0, 0, 0), .8, rayon=.007, eg=4.)
    for i in range(n):
        x = (i - (n - 1) / 2) * dx
        for s_ in (-1, 1):
            e = .84 * H * .62 / .62; dz = rd.uniform(-.07, 0) if 0 < i < n - 1 else 0; dd = Vector((s_ * .53, -.02, .85)).normalized(); c = Vector((x - s_ * .06, s_ * .047 + .0, .70)); L0 = c.z / dd.z - .0; L1 = (H + dz - c.z) / dd.z; P0, P1 = c - dd * L0, c + dd * L1; R = rd.uniform(.036, .047); m = 9
            P0.x = max(-W / 2 + R, min(W / 2 - R, P0.x)); P1.x = max(-W / 2, min(W / 2, P1.x)); pts = [P0.lerp(P1, t) + Vector((noise.noise(Vector((t * 3, i, s_))), noise.noise(Vector((t * 3, i + 7, s_))), 0)) * .028 * sin(pi * t) for t in np.linspace(0, .86, m)]
            o = tube(pts, [R * (1.12 - .22 * t + .08 * noise.noise(Vector((t * 9, i, s_ * 3)))) for t in np.linspace(0, 1, m)], an[s_, (i + (s_ > 0)) % 3], 10, 2); ecorche(o, i + s_, .005); a = pts[-1]; q = R * .9; tube([tuple(a - dd * .012), tuple(a.lerp(P1, .1)), tuple(a.lerp(P1, .55)), tuple(P1)], [q * 1.0, q * .93, q * .5, .004], pal[s_ > 0], 7, 0)
        corde_tour((x, 0, .70 + .0), (0, 0, 1) if i % 2 else (.35, 0, 1), .074, .125, .0105, li, 4); tube([(x - .07, -.105, .64), (x, -.125, .7), (x + .075, -.105, .77)], .0105, li, 6); tube([(x + .07, -.105, .64), (x, -.135, .7), (x - .075, -.105, .77)], .0105, li, 6)
    ecorche(tube([(-W / 2 * .93, .0, .705), (-.6, .006, .69), (.4, -.006, .7), (W / 2 * .93, 0, .7)], [.05, .046, .049, .041], tr, 12, 6), 5, .006)
@fait(tex=1024, tris=12000)
def bh_poncho_peau():
    """peaux cousues bord à bord, col de fourrure, lacet et franges ; le vêtement tombe sur des épaules"""
    def mot(s, co, c, r, me, h):
        se = s.n("ShaderNodeSeparateXYZ"); s.l(s.co, se.inputs[0]); an = s.math("MULTIPLY", s.math("ARCTAN2", se.outputs["X"], s.math("MULTIPLY", se.outputs["Y"], -1.7)), .32); cb = s.n("ShaderNodeCombineXYZ"); s.l(an, cb.inputs[0]); s.l(s.math("MULTIPLY", se.outputs["Z"], 1.), cb.inputs[1]); v = cb.outputs[0]; v2 = s.n("ShaderNodeVectorMath"); v2.operation = "ADD"; s.l(v, v2.inputs[0]); nb = s.n("ShaderNodeTexNoise"); s.l(v, nb.inputs[0]); nb.inputs["Scale"].default_value = 9.; sc_ = s.n("ShaderNodeVectorMath"); sc_.operation = "SCALE"; s.l(nb.outputs[1], sc_.inputs[0]); sc_.inputs[3].default_value = .035; s.l(sc_.outputs[0], v2.inputs[1]); w = v2.outputs[0]
        te = s.voronoi(w, 2.5, "F1", 1); g = s.n("ShaderNodeSeparateColor"); s.l(te, g.inputs[0]); bo = s.voronoi(w, 2.5, "DISTANCE_TO_EDGE"); c = s.mix(g.outputs[0], c, s.mix(g.outputs[1], L2("6b4c33"), L2("93765a"))); c = s.mix(s.math("MULTIPLY", s.rampe(s.bruit(s.co, 13., 8, .7), .45, .7), .5), c, L2("4a3220"))
        jo = s.math("SUBTRACT", 1., s.rampe(bo, .004, .014)); st = s.math("MULTIPLY", s.math("SUBTRACT", 1., s.rampe(bo, .026, .034)), s.math("SUBTRACT", 1., s.rampe(s.voronoi(s.co, 95.), .3, .4))); c = s.mix(s.math("MULTIPLY", jo, .85), c, L2("1d130b")); c = s.mix(s.math("MULTIPLY", st, .6), c, L2("a08a64")); po = s.bruit(s.echelle(s.co, (120, 120, 22)), 1., 4, .6); return c, s.math("ADD", .8, s.math("MULTIPLY", po, .15)), 0., s.math("ADD", s.math("ADD", s.math("MULTIPLY", po, .5), s.math("MULTIPLY", jo, -1.8)), st)
    pe = M("peau", "86623f", col2="5d4028", motif=mot, rug=.85, ech=9, var=.6, usure=.45, sous=("b99c74", 0, .9), rayon=.004, sale=.55, crasse="21160c")
    def mf_(s, co, c, r, me, h): b = s.bruit(s.echelle(s.co, (55, 55, 240)), 1., 6, .7, 1.4); c = s.mix(s.rampe(b, .38, .62), L2("4b3826"), L2("a48f70")); return c, .95, 0., s.math("MULTIPLY", b, 2.)
    fo = M("fourrure", "7d664b", motif=mf_, rug=.95, rayon=.006, usure=0, sale=.45); la = cuir("lacet", "3a2617", rayon=.0015); T = lambda t: (sin(t), -cos(t))
    def f(u, v):
        t = 2 * pi * v; x, y = T(t); e = abs(x); r0 = .068; k = min(1, u / .34); sh = sin(k * pi / 2) ** .85; q = max(0, (u - .34) / .66); rx = r0 + .165 * sh + .185 * q ** .85; ry = r0 + .062 * sh + .095 * q ** .9; pl = (.075 * sin(t * 5 + .6) + .055 * sin(t * 9 + 2.) + .025 * sin(t * 14)) * q ** .7 * (1 - .3 * e); rx *= 1 + pl; ry *= 1 + pl * 2.1
        z0 = .735 - .022 * k ** 2 - .05 * e * k ** 2 ; bas = .035 + .05 * e ** 2 + .022 * noise.noise(Vector((x * 3, y * 3, 4))); z = z0 + (bas - z0) * q ** 1.04 if q > 0 else z0; j = .012 * noise.fractal(Vector((x * 4, y * 4, u * 6)), 1., 2., 3) * (.3 + q)
        return (x * (rx + j), y * (ry + j), z + j * .5)
    nappe(f, 34, 110, pe, .005)
    o = tube([(.087 * cos(t), .078 * sin(t) - .004, .742 + .012 * sin(t)) for t in [2 * pi * k / 30 for k in range(30)]], [.03] , fo, 12, 0, True) if 0 else nappe(lambda u, v: ((.084 + (.034 + .010 * noise.noise(Vector((v * 40, u * 14, 2))) + .006 * noise.noise(Vector((v * 95, u * 30, 5)))) * cos(2 * pi * u)) * cos(2 * pi * v), (.076 + (.034 + .010 * noise.noise(Vector((v * 40, u * 14, 2)))) * cos(2 * pi * u)) * sin(2 * pi * v), .752 + .034 * sin(2 * pi * u) + .012 * sin(2 * pi * v)), 14, 90, fo)
    for i in range(4): z = .69 - .045 * i; q = f(.36 + .055 * i, 0); y = q[1] - .006; [tube([(-s_ * .019, y + .001, z + .014), (0, y - .005, z), (s_ * .019, y + .001, z - .014)], .0032, la, 6, 3) for s_ in (-1, 1)]
    for s_ in (-1, 1): tube([(s_ * .004, f(.52, 0)[1] - .009, .54), (s_ * .022, f(.56, 0)[1] - .012, .5), (s_ * .018, f(.62, 0)[1] - .008, .44), (s_ * .027, f(.68, 0)[1] - .004, .39)], .0032, la, 6)
    for i in range(46):
        v = (i + .5) / 46; q = Vector(f(1., v)); q2 = Vector(f(.95, v)); d = (q - q2).normalized(); L = .045 + .02 * noise.noise(Vector((i * 1.7, 2, 3))); w = Vector((-q.y / .21 ** 2, q.x / .4 ** 2, 0)).cross(Vector((0, 0, 1))).cross(Vector((0, 0, 1))).normalized(); g = Vector((cos(2 * pi * v), sin(2 * pi * v), 0)) * .0075; a = q - d * .008; b = q + Vector((d.x * .4, d.y * .4, -.9)).normalized() * L; nappe(lambda u, r, a=a, b=b, g=g: tuple(a.lerp(b, u) + g * (r - .5) * 2 * (1 - .55 * u)), 3, 1, pe, .0035)
@fait(tex=1024, tris=12000)
def bh_sac_couchage():
    """duvet roulé serré par deux sangles : tours visibles aux bouts, boudins de garnissage, affaissement"""
    def tis(nom, col, col2): return tissu(nom, col, 620., .5, col2=col2, rayon=.004, sale=.6, ech=14, usure=.4, sous=("8d8a70", 0, .95), rug=.86)
    ex, do, sa, bo = tis("toile", "4d563c", "353c29"), tis("doublure", "7a6248", "55432f"), tissu("sangle", "27261f", 900., .8, rayon=.002, sale=.6), acier("boucle", "7f7c74", .45, rayon=.0015, rouille=.3); tours = 3.6; Z = .121; S = (-.125, .135)
    def g(u, v, e=0.):
        a = 2 * pi * tours * u + 1.9; x = (v - .5) * 2; r = .018 + (.116 - .018) * u ** .92; se = min(1, max(0, (u - .7) / .2)); ser = 1 - .15 * sum(math.exp(-(((x * .29) - s_) / .022) ** 2) for s_ in S) * (.35 + .65 * se); bd = .0065 * abs(sin(x * .29 * pi / .062)) ** .7 * se; r = (r + bd + (.005 * noise.fractal(Vector((x * 3, cos(a) * 2, sin(a) * 2 + u * 5)), 1., 2., 3) + .0045 * sum(math.exp(-(((x * .29) - s_) / .05) ** 2) for s_ in S) * sin(a * 11 + 3 * sin(a * 2))) * (.3 + se)) * ser + e; L = .291 + .009 * noise.noise(Vector((a * .9, x, 3))) - .02 * (1 - u); y, z = r * cos(a), r * sin(a); z = max(z, -.118) if u > .6 else z; return (x * L * 1.02, y * 1.03, Z + z)
    nappe(lambda u, v: g(u, v), 120, 46, ex, .0055); nappe(lambda u, v: g(u, v, -.0085), 96, 20, do, .004)
    for s_ in S:
        q = lambda t, e=0.: (s_ + .002 * sin(t * 3), (.1085 + e) * 1.03 * cos(t), max(.004, Z + (.1085 + e) * sin(t))); bande([q(t) for t in np.linspace(0, 2 * pi, 33)], .028, .003, sa, lambda p: Vector((0, p.y, p.z - Z)).normalized()); t = 3.9 if 0 else 2.55; c = q(t, .004); boucle_metal(c, .034, .03, bo, (0, 0, 0)) if 0 else None; k = len(PIECES); boucle_metal((0, 0, 0), .036, .028, bo); deplace(depuis(k), (0, 0, 0), (-(math.degrees(t) - 180), 0, 0)); deplace(depuis(k), c); bande([q(t + .1, .006), q(t + .3, .007), Vector(q(t + .55, .012)), Vector(q(t + .7, .03))], .024, .0028, sa, lambda p: Vector((0, p.y, p.z - Z)).normalized())
@fait(tex=1024, tris=12000)
def bh_parachute():
    """voile ronde à vingt fuseaux gonflés entre les coutures, bord froncé, cheminée, suspentes et élévateurs"""
    N = 20
    def mot(s, co, c, r, me, h):
        se = s.n("ShaderNodeSeparateXYZ"); s.l(s.co, se.inputs[0]); a = s.math("MULTIPLY", s.math("ADD", s.math("ARCTAN2", se.outputs["Y"], se.outputs["X"]), pi), N / (2 * pi)); fr = s.math("FRACT", a); pair = s.math("GREATER_THAN", s.math("FRACT", s.math("MULTIPLY", s.math("FLOOR", s.math("ADD", a, .001)), .5)), .25); d = s.math("MINIMUM", fr, s.math("SUBTRACT", 1., fr)); ra = s.math("SQRT", s.math("ADD", s.math("MULTIPLY", se.outputs["X"], se.outputs["X"]), s.math("MULTIPLY", se.outputs["Y"], se.outputs["Y"]))); dm = s.math("MULTIPLY", s.math("MULTIPLY", d, ra), 2 * pi / N)
        c = s.mix(pair, c, s.mix(s.bruit(s.co, 1.6, 6), L2("857a62"), L2("665c48"))); co_ = s.math("SUBTRACT", 1., s.rampe(dm, .022, .036)); fi = s.math("MULTIPLY", s.rampe(dm, .040, .046), s.math("SUBTRACT", 1., s.rampe(dm, .05, .056)))
        z = se.outputs["Z"]; ho = 0.
        for zz in (6.18, 5.75, 5.2): ho = s.math("MAXIMUM", ho, s.math("SUBTRACT", 1., s.rampe(s.math("ABSOLUTE", s.math("SUBTRACT", z, zz)), .012, .024)))
        c = s.mix(s.math("MULTIPLY", s.math("MAXIMUM", co_, ho), .55), c, L2("3b2a1d")); c = s.mix(s.math("MULTIPLY", fi, .4), c, L2("2c2118")); z_ = s.math("MULTIPLY", s.rampe(s.bruit(s.co, 1.1, 8, .68, .8), .5, .74), .6); c = s.mix(z_, c, L2("4d3f2c")); pl = s.math("MULTIPLY", s.bruit(s.echelle(s.co, (3, 3, .8)), 2.2, 6, .65), 1.4); return c, s.math("ADD", .78, s.math("MULTIPLY", z_, .2)), 0., s.math("ADD", pl, s.math("MULTIPLY", s.math("MAXIMUM", co_, ho), .8))
    to = M("toile", "744a36", col2="5b3a2b", motif=mot, rug=.8, ech=1.4, var=.5, usure=.2, sous=("b59a7c", 0, .9), rayon=.03, sale=.4, crasse="2a1f14"); su = tissu("suspente", "8f8870", 60., .6, rayon=.01, sale=.5); sg = tissu("elevateur", "3a382c", 80., .6, rayon=.01, sale=.5); bc = acier("anneau", "85827a", .4, rayon=.006)
    A = lambda v: 2 * pi * v - pi
    def f(u, v):
        t = A(v); q = abs(sin(t * N / 2)); w = (.06 + .94 * u); r = 2.83 * sin(w * 1.48) + .15 * q ** .8 * w ** 1.5 - .11 * max(0, u - .86) / .14 * (1 - q); z = 4.94 + 1.44 * cos(w * 1.45) ** .82 + .035 * q * w - .1 * q * max(0, u - .8) / .2; j = .03 * noise.noise(Vector((3 * cos(t), 3 * sin(t), u * 5))) * w; return ((r + j) * cos(t), (r + j) * sin(t), z + j)
    nappe(f, 16, N * 6, to, .018); tube([f(0, i / 40) for i in range(40)], .028, sg, 6, 0, True)
    for i in range(N):
        p = Vector(f(1, i / N)); t = A(i / N); k = int(((t + pi) / (pi / 2) + .5)) % 4; e = Vector((.30 * cos(k * pi / 2 - pi), .30 * sin(k * pi / 2 - pi), .95)); tube([tuple(p + Vector((0, 0, .06))), tuple(p.lerp(e, .5) + Vector((0, 0, -.05))), tuple(e)], .0115, su, 4, 2)
    for k in range(4): a = k * pi / 2 - pi; e = Vector((.30 * cos(a), .30 * sin(a), .97)); tube([tuple(e), (.17 * cos(a), .17 * sin(a), .48), (.03 * cos(a), .03 * sin(a), .06)], .024, sg, 6, 3, plat=.5); tube([tuple(e + Vector((.03 * cos(q), 0, .03 * sin(q)))) for q in [2 * pi * j / 8 for j in range(8)]], .009, bc, 5, 0, True)
    tube([(.05 * cos(q), 0, .05 + .05 * sin(q)) for q in [2 * pi * j / 10 for j in range(10)]], .013, bc, 6, 0, True)
@fait(tex=2048, tris=14000, moitie=True)
def bh_avion():
    """vieux cargo à quatre hélices : tôles rapiécées, rivets, peinture passée, suie des échappements ; nez vers -X (ici), donc +X dans Unity"""
    def mot(s, co, c, r, me, h):
        geo = s.n("ShaderNodeNewGeometry"); ns = s.n("ShaderNodeSeparateXYZ"); s.l(geo.outputs["Normal"], ns.inputs[0]); se = s.n("ShaderNodeSeparateXYZ"); s.l(s.co, se.inputs[0]); X, Y, Z = (se.outputs[k] for k in "XYZ"); ab = lambda v: s.math("ABSOLUTE", v); plat = s.rampe(ab(ns.outputs["Z"]), .6, .75)
        def grille(v, p): q = s.math("DIVIDE", v, p); f = s.math("FRACT", s.math("ADD", q, 50.)); d = s.math("MULTIPLY", s.math("MINIMUM", f, s.math("SUBTRACT", 1., f)), p); return d, s.math("FLOOR", q)
        dx, ix = grille(X, 1.55); dy, iy = grille(s.math("ADD", Y, .4), 1.3); dz, iz = grille(s.math("ADD", Z, .2), .92); d2 = s.mixf(plat, dz, dy); i2 = s.mixf(plat, iz, s.math("ADD", iy, 40.)); dm = s.math("MINIMUM", dx, d2); jo = s.math("SUBTRACT", 1., s.rampe(dm, .012, .034)); ri = s.math("MULTIPLY", s.math("SUBTRACT", 1., s.rampe(s.math("ABSOLUTE", s.math("SUBTRACT", dm, .075)), .012, .028)), s.rampe(s.math("SINE", s.math("MULTIPLY", s.math("ADD", X, s.math("ADD", Y, Z)), 42.)), .2, .6))
        cb = s.n("ShaderNodeCombineXYZ"); s.l(ix, cb.inputs[0]); s.l(i2, cb.inputs[1]); wn = s.n("ShaderNodeTexWhiteNoise"); s.l(cb.outputs[0], wn.inputs[0]); w = wn.outputs[0]
        ve = s.rampe(s.math("ADD", ns.outputs["Z"], s.math("MULTIPLY", s.math("SUBTRACT", s.bruit(s.co, .9, 4), .5), .5)), -.42, -.2); c = s.mix(ve, L2("8c8e86"), c); c = s.mix(s.math("MULTIPLY", s.math("GREATER_THAN", w, .86), .5), c, L2("6d6a55")); c = s.mix(s.math("MULTIPLY", w, .3), c, s.mul(c, .6))
        co_ = s.math("MULTIPLY", s.rampe(s.bruit(s.echelle(s.co, (.22, 2.6, 2.6)), 1.3, 8, .68), .48, .74), .6); c = s.mix(co_, c, L2("37342b"))
        for y0 in (5.4, 10.4): su = s.math("SUBTRACT", 1., s.rampe(s.math("ADD", ab(s.math("SUBTRACT", ab(Y), y0)), s.math("MULTIPLY", s.bruit(s.echelle(s.co, (.5, 3, 3)), 1.6, 5), .5)), .35, .95)); su = s.math("MULTIPLY", s.math("MULTIPLY", su, s.rampe(X, -5.6, -4.4)), .8); c = s.mix(su, c, L2("1a1916")); r = s.mixf(su, r, .92)
        c = s.mix(s.math("MULTIPLY", jo, .8), c, L2("1b1b18")); c = s.mix(s.math("MULTIPLY", ri, .45), c, L2("26261f")); return c, r, me, s.math("ADD", s.math("MULTIPLY", jo, -1.2), s.math("MULTIPLY", ri, .5))
    P0 = dict(rug=.58, rayon=.035, usure=.85, sous=("a3a299", .9, .4), rouille=.16, sale=.55, rayures=.35, relief=.05, ech=.7, var=.5, ech_relief=20)
    p = M("carlingue", "5f6656", col2="4b5145", motif=mot, **P0); ve = M("verre", "14181a", rug=.12, var=.2, rayon=.02, usure=.1, sous=("4a4f50", 0, .5), sale=.4, relief=0); no = peint("noir", "1d1e1e", rayon=.02, usure=.6); a = acier("metal", "8a8880", .42, rayon=.02, rouille=.2); ro = peint("rouge", "6e2a20", rayon=.02, usure=.8)
    T = ((-15.33, .06, 1.62), (-15.2, .42, 1.64), (-14.7, .86, 1.70), (-13.9, 1.26, 1.80), (-12.9, 1.62, 1.95), (-11.4, 1.86, 2.04), (-9, 1.92, 2.05), (4.6, 1.92, 2.05), (7.6, 1.68, 2.32), (10.6, 1.22, 2.82), (13.4, .72, 3.22), (15.0, .34, 3.42), (15.33, .12, 3.46)); xs, rs, zs = zip(*T)
    def fu(x, t, e=0.): r = float(np.interp(x, xs, rs)) + e; z = float(np.interp(x, xs, zs)); cs, sn = cos(t), sin(t); q = lambda v: math.copysign(abs(v) ** .9, v); b = 1 + .12 * math.exp(-((x + 12.7) / .9) ** 2) * max(0, sn); return (x, r * q(cs), z + r * q(sn) * b)
    L = np.unique(np.concatenate([np.linspace(-15.33, -11, 14), np.linspace(-11, 5, 12), np.linspace(5, 15.33, 14)])); n = len(L) - 1; nappe(lambda u, v: fu(L[int(round(u * n))], 2 * pi * v), n, 30, p)
    for s_ in (-1, 1):
        for t0, t1, x0, x1 in ((62, 88, -13.75, -12.85), (30, 58, -13.7, -12.55), (24, 44, -12.4, -11.6)): A0, A1 = (math.radians(q if s_ > 0 else 180 - q) for q in (t0, t1)); nappe(lambda u, v: fu(x0 + (x1 - x0) * u + (.25 * (v - .5) if t0 > 30 else 0), A0 + (A1 - A0) * v, .03), 5, 5, ve)
        for x in (-9.6, -7.4, 1.6, 3.8): A0 = math.radians(18 if s_ > 0 else 162); nappe(lambda u, v: fu(x + .24 * u * cos(2 * pi * v), A0 + s_ * .24 * u / 1.92 * sin(2 * pi * v), .02), 2, 14, ve); tube([fu(x + .26 * cos(q), A0 + .26 / 1.92 * sin(q), .015) for q in [2 * pi * j / 14 for j in range(14)]], .035, p, 5, 0, True)
        nappe(lambda u, v: (-1.6 + 6.2 * u, s_ * (1.72 + .52 * sin(pi * u) ** .6 * cos((v - .5) * pi)), .78 + .72 * sin(pi * u) ** .6 * sin((v - .5) * pi)), 14, 12, p)   # carénage du train
    def aile(b, xle, c0, c1, th, z0, di, m1=1.3):
        def f(u, v): y = (v - .5) * 2; k = abs(y); c = c0 + (c1 - c0) * k ** m1; c *= max(.12, (1 - max(0, (k - .965) / .035) ** 2)) ** .5; q = 2 * pi * u; xx = .5 + .5 * cos(q); zz = th * c * sin(q) * (.34 + .66 * (1 - xx)) * .62; return (xle + (c0 - c) * .32 + c * xx, y * b, z0 + di * k + zz)
        return f
    w = aile(18., -5.7, 5.2, 2.5, .15, 3.86, .42); nappe(w, 22, 44, p); nappe(aile(5.9, 11.2, 3.1, 1.7, .11, 3.62, .12), 16, 22, p)
    def der(u, v): k = v; c = 4.2 - 2.3 * k; q = 2 * pi * u; xx = .5 + .5 * cos(q); return (10.7 + 2.35 * k + c * xx, .11 * c * sin(q) * (.34 + .66 * (1 - xx)) * .62, 3.3 + (8.24 - 3.3) * k)
    nappe(der, 16, 14, p); nappe(lambda u, v: (12.98 + 1.98 * u, .24 * (1 - (2 * v - 1) ** 2) * (1 - abs(2 * u - 1) ** 3) * (1 if v < 2 else 0) * (2 * (v > .5) - 1) * 0 + .13 * sin(pi * u) * cos(pi * v), 8.12 + .13 * sin(pi * v)), 8, 6, p); nappe(lambda u, v: (6.4 + 5.2 * u, (v - .5) * .5 * (1 - .4 * u), float(np.interp(6.4 + 5.2 * u, xs, zs)) + float(np.interp(6.4 + 5.2 * u, xs, rs)) - .1 + 1.15 * u ** 2 * (1 - (2 * v - 1) ** 2)), 8, 6, p)
    for s_ in (-1, 1):
        for y0 in (5.4, 10.4):
            y = s_ * y0; z = 3.52 + .42 * y0 / 18; k = len(PIECES); tour([(0, -.02), (.5, 0), (.62, .16), (.66, .7), (.66, 2.3), (.5, 3.4), (.2, 4.3), (0, 4.5)], p, 22, lisse=60); tour([(.36, -.03), (.47, -.03), (.47, -.01), (.36, -.01)], no, 20, ferme=False); tour([(0, -.78), (.12, -.72), (.25, -.45), (.3, -.1), (.3, 0), (0, 0)], a if 0 else ro, 18, lisse=60); deplace(depuis(k), (0, 0, 0), (0, 90, 0)); deplace(depuis(k), (-7.0, y, z))
            for j in range(4):
                k = len(PIECES); nappe(lambda u, v: ((v - .5) * (.12 - .05 * u) + .02, (v - .5) * (.30 - .06 * u + .05 * sin(pi * u)), .22 + 1.33 * u), 8, 2, no, .035); boite((.045, .25, .13), (.02, 0, 1.49), M_jaune(), .008, rot=(0, 0, 0)); deplace(depuis(k), (0, 0, 0), (j * 90 + 20 * y0 * s_, 0, 0)); deplace(depuis(k), (-7.28, y, z))
            tube([(-4.9, y + s_ * .5, z - .35), (-4.3, y + s_ * .62, z - .4), (-3.7, y + s_ * .64, z - .4)], .13, a, 9, 4)
    def num(d, w_, h, Po): d.rectangle((0, 0, w_, h), fill="#5a6052"); d.text((w_ / 2, h / 2), "2 1 4", font=Po(int(h * .8)), fill="#b9b6a4", anchor="mm")
    e = image("numero", 512, 200, num, rayon=.03, usure=.6, sous=("8c8b80", 0, .7), sale=.5, rug=.7, rayures=.4)
    for s_ in (-1, 1): decal(2.0, .8, (13.45, s_ * .27, 5.9), e, (90, 0, 0 if s_ < 0 else 180)); decal(2.1, .82, (-.9 - 8.0, s_ * 1.965, 2.35), e, (90 , 0, 0 if s_ < 0 else 180)) if 0 else None
    tube([(-10.4, 0, 3.96), (-10.3, 0, 4.5)], .035, no, 6, 0); tube([(-10.3, 0, 4.45), (0, 0, 6.6 - .6), (12.6, 0, 7.6)], .02, no, 4, 0) if 0 else None
def M_jaune(): return MATS["bout"] if "bout" in MATS else peint("bout", "a08428", rayon=.02, usure=.7)

@fait(tex=1024, tris=5000)
def bh_plan():
    """le dos du papier passait à l'intérieur du rouleau : on y voyait du noir ; il suit maintenant l'extérieur de la courbe"""
    av = mf.nappe
    def dos(u, v):
        x = (u - .5) * .3; r = .011
        if x > .1: t = (x - .1) / r; k = r * (1 - .035 * t) + .0011; return (.1 + k * sin(t), (v - .5) * .2, r - k * cos(t) + .0015 + .0007 * t)
        return (x, (v - .5) * .2, .0004 + .004 * max(0, -x - .08) / .07 * (1 + sin(v * 7)) + .0025 * noise.noise(Vector((x * 14, v * 4, 2))))
    mf.nappe = lambda f, nu, nv, mat, ep=0., *a: av(dos if mat.nom == "papier" else f, nu, nv, mat, ep, *a)
    try: mf.bh_plan()
    finally: mf.nappe = av

if __name__ == "__main__":
    for nom in NOMS or TOUT:
        try:
            f, k = TOUT[nom]; neuf(); random.seed(nom); r = f()
            if r is None:
                me = k.pop("metal", 1); mi = k.pop("moitie", 0); ecrire(nom, P, **k)
                if mi: [(lambda f: Image.open(f).resize((k["tex"], k["tex"] // 2), Image.LANCZOS).save(f, **({"quality": 93} if f.endswith("jpg") else {})))(f"{P}/{nom}/{nom}{q}") for q in ("_diff_hd.jpg", "_nor_gl_hd.jpg", "_vrai_mask_hd.png")]
                if me < 1: d = f"{P}/{nom}/{nom}_vrai_mask_hd.png"; q = np.asarray(Image.open(d)).copy(); q[..., 0] = (q[..., 0] * me).astype("u1"); Image.fromarray(q).save(d)   # acier terni : sinon presque noir sous un ciel sombre
            elif r[0]: rang(r[0], r[1], k.get("t2"))
            print("FAIT", nom, flush=True)
        except Exception as e:
            import traceback; print("RATE", nom, repr(e)); traceback.print_exc()

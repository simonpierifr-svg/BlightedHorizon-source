"""Planches de rameaux de résineux : chaque aiguille est modélisée, puis photographiée à plat (couleur, relief, découpe).
aiguilles.py <dossier de sortie> <taille> <espece> ...     especes : pin, pin2, sapin, sapin2, epicea (pin et pin2, sapin et sapin2 sont assemblés côte à côte par arbres_unity.py)
La tige entre par le même bord que dans les anciennes planches, les coordonnées des maillages restent donc valables."""
import sys, math, os
import bpy, numpy as np
from PIL import Image

E = {  # longueur et largeur d'aiguille, pas entre deux rangs, inclinaison vers la pointe, couleurs jeune / vieille (sRGB)
    "pin":    dict(l=.050, w=.0030, pas=.00125, inc=46, jeune=(98, 114, 78), vieux=(56, 76, 56), brun=.03, graine=11),
    "sapin":  dict(l=.027, w=.0031, pas=.0019, inc=58, jeune=(88, 108, 66), vieux=(44, 64, 46), brun=.02, graine=23),
    "pin2": dict(l=.050, w=.0030, pas=.00125, inc=46, jeune=(98, 114, 78), vieux=(56, 76, 56), brun=.05, graine=58),
    "sapin2": dict(l=.027, w=.0031, pas=.0019, inc=58, jeune=(84, 104, 66), vieux=(44, 64, 46), brun=.035, graine=71),
    "epicea": dict(l=.026, w=.0032, pas=.0019, inc=52, jeune=(84, 102, 62), vieux=(42, 60, 42), brun=.03, graine=37),
}

def lin(c): c = np.asarray(c, float) / 255; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)

class Rameau:
    def __init__(s, e, g): s.e, s.r, s.P, s.F, s.C, s.N, s.n = e, np.random.default_rng(g), [], [], [], [], 0
    def tuyau(s, L, r0, r1, col):
        """tige : bande à 5 côtés le long de la ligne L"""
        L = np.asarray(L); T = np.gradient(L, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9
        A = np.cross(T, [0, 0, 1.]); A /= np.linalg.norm(A, axis=1)[:, None] + 1e-9; B = np.cross(T, A); k = 6; m = len(L)
        a = np.arange(k) / k * 2 * math.pi; R = np.linspace(r0, r1, m)[:, None, None]
        D = np.cos(a)[None, :, None] * A[:, None] + np.sin(a)[None, :, None] * B[:, None]
        P = (L[:, None] + D * R).reshape(-1, 3); i = np.arange(m - 1)[:, None] * k + np.arange(k)[None]; j = np.arange(m - 1)[:, None] * k + (np.arange(k)[None] + 1) % k
        f = np.stack([i, j, j + k, i + k], -1).reshape(-1, 4) + s.n
        c = lin(col)[None] * (.75 + .5 * s.r.random((len(P), 1)))
        s.P.append(P); s.F.append(f); s.C.append(c); s.N.append(D.reshape(-1, 3)); s.n += len(P)
    def garnit(s, L, t0, age, ech=1.):
        """aiguilles le long de la pousse L, à partir de la fraction t0 ; age 0 jeune (bout clair) à 1 vieux"""
        e = s.e; L = np.asarray(L); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]
        n = int(d[-1] * (1 - t0) / e["pas"] * 1.0)
        if n < 3: return
        t = t0 + (1 - t0) * (np.arange(n) + s.r.random(n)) / n; q = t * d[-1]
        O = np.stack([np.interp(q, d, L[:, i]) for i in range(3)], 1); O2 = np.stack([np.interp(q + .004, d, L[:, i]) for i in range(3)], 1)
        T = O2 - O; der = np.linalg.norm(T, axis=1) < 1e-5; T[der] = L[-1] - L[-2]; T /= np.linalg.norm(T, axis=1)[:, None]
        A = np.cross(T, [0, 0, 1.]); A /= np.linalg.norm(A, axis=1)[:, None] + 1e-9; B = np.cross(A, T)
        # deux côtés privilégiés (peigne), le reste tout autour de la pousse
        an = np.where(s.r.random(n) < (.0 if e["l"] > .04 else .62), np.where(s.r.random(n) < .5, 0, math.pi) + s.r.normal(0, .45, n), s.r.random(n) * 2 * math.pi)
        R = np.cos(an)[:, None] * A + np.sin(an)[:, None] * B
        inc = np.radians(e["inc"] + s.r.normal(0, 9, n) - 26 * np.clip((t - .82) / .18, 0, 1))
        dr = np.cos(inc)[:, None] * T + np.sin(inc)[:, None] * R
        lg = e["l"] * ech * (.78 + .36 * s.r.random(n)) * (1 - .45 * np.clip((t - .9) / .1, 0, 1)) * (.55 + .45 * np.clip((t - t0) / .08, 0, 1))
        w = e["w"] * (.85 + .3 * s.r.random(n)); S = np.cross(dr, [0, 0, 1.]); S /= np.linalg.norm(S, axis=1)[:, None] + 1e-9
        M = O + dr * (lg * .55)[:, None] + np.array([0, 0, -1.]) * (lg * .04)[:, None]; X = O + dr * lg[:, None] + np.array([0, 0, -1.]) * (lg * .13)[:, None]
        h = (w / 2)[:, None] * S; P = np.stack([O - h * .7, O + h * .7, M + h, X + h * .25, X - h * .25, M - h], 1)
        i = np.arange(n)[:, None] * 6 + s.n; f = np.concatenate([i + [[0, 1, 2, 5]], i + [[5, 2, 3, 4]]])
        a = np.clip(age + s.r.normal(0, .16, n) - .55 * np.clip((t - .72) / .28, 0, 1), 0, 1)[:, None]
        c = lin(e["jeune"]) * (1 - a) + lin(e["vieux"]) * a; c = c * (.72 + .56 * s.r.random((n, 1)))
        br = s.r.random(n) < e["brun"] * (1 + 2 * age); c[br] = lin((112, 82, 48)) * (.6 + .6 * s.r.random((br.sum(), 1)))
        c = np.repeat(c[:, None], 6, 1) * np.array([.62, .62, 1, 1.18, 1.18, 1])[None, :, None]
        nn = R * .75 + np.array([0, 0, 1.]) * .75; nn = np.repeat(nn[:, None], 6, 1); nn[:, [1, 2, 3]] += S[:, None] * .45; nn[:, [0, 4, 5]] -= S[:, None] * .45
        nn[..., 2] = np.abs(nn[..., 2]) + .15
        s.P.append(P.reshape(-1, 3)); s.F.append(f); s.C.append(c.reshape(-1, 3)); s.N.append(nn.reshape(-1, 3)); s.n += 6 * n
    def ligne(s, p, ang, lg, courbe, chute=0., z=0., m=14):
        u = np.linspace(0, 1, m); a = ang + courbe * u; st = lg / (m - 1)
        x = p[0] + np.r_[0, np.cumsum(np.cos(a[:-1]))] * st; y = p[1] + np.r_[0, np.cumsum(np.sin(a[:-1]))] * st
        return np.stack([x, y, p[2] + z * u * lg - chute * u * u * lg], 1)

def pose(L, t): i = t * (len(L) - 1); k = min(int(i), len(L) - 2); return L[k] + (L[k + 1] - L[k]) * (i - k), math.atan2(*(L[k + 1] - L[k])[[1, 0]])

def construit(nom):
    e = E[nom]; s = Rameau(e, e["graine"]); r = s.r; bois = (92, 72, 56); D = math.radians
    def branche(L, r0, niveau, t1=.12):
        """rameaux de part et d'autre de L, puis sous-rameaux"""
        lt = np.linalg.norm(np.diff(L, axis=0), axis=1).sum(); s.tuyau(L, r0, r0 * .35, bois)
        if niveau == 0: return
    if nom.startswith("pin"):
        # pin : charpente nue, bouquets d'aiguilles longues au bout des pousses
        T = s.ligne((.5, -.02, 0), D(90), .86, D(8)); s.tuyau(T, .0068, .0025, bois); s.garnit(T, .74, .2)
        for i, t in enumerate(np.linspace(.13, .94, 15) + r.uniform(-.02, .02, 15)):
            p, a = pose(T, t); c = 1 if i % 2 else -1; lg = (.50 - .30 * abs(t - .42) - .17 * t) * r.uniform(.55, 1.12)
            B = s.ligne(p, a + c * D(r.uniform(40, 66)), lg, -c * D(r.uniform(-8, 38)), chute=.1, z=r.uniform(-.1, .25)); s.tuyau(B, .0040, .0016, bois)
            s.garnit(B, .55, .3)
            for j, u in enumerate(np.linspace(.3, .9, max(4, int(lg / .040)))):
                q, b = pose(B, u); k = 1 if j % 2 else -1; m = lg * r.uniform(.26, .42) * (1.15 - .5 * u) + .035
                S = s.ligne(q, b + k * D(r.uniform(34, 56)), m, -k * D(r.uniform(5, 30)), z=r.uniform(-.1, .5)); s.tuyau(S, .0024, .0012, bois)
                s.garnit(S, .12, r.uniform(.15, .8), .95)
    else:
        diag = nom == "epicea"
        T = s.ligne((.01, .99, 0) if diag else (.5, -.02, 0), D(-45) if diag else D(90), 1.20 if diag else .93, D(r.uniform(-6, 6))); s.tuyau(T, .0068, .0024, bois)
        s.garnit(T, .05, .7); nb = 26 if diag else 22
        for i, t in enumerate(np.linspace(.07, .95, nb)):
            p, a = pose(T, t); c = 1 if i % 2 else -1
            lg = (np.interp(t, [0, .2, .5, .8, 1], [.16, .44, .50, .25, .08]) if diag else np.interp(t, [0, .15, .4, .7, 1], [.36, .47, .42, .29, .10])) * r.uniform(.62, 1.12)
            B = s.ligne(p, a + c * D(r.uniform(44, 66)), lg, -c * D(r.uniform(-4, 34)), chute=.12, z=r.uniform(-.12, .2)); s.tuyau(B, .0034, .0015, bois)
            s.garnit(B, .05, .6)
            for j, u in enumerate(np.linspace(.2, .9, max(2, int(lg / (.046 if diag else .040))))):
                q, b = pose(B, u); k = 1 if j % 2 else -1; m = lg * r.uniform(.24, .40) * (1.25 - .75 * u) + .02
                S = s.ligne(q, b + k * D(r.uniform(42, 58)), m, -k * D(r.uniform(5, 25)), z=r.uniform(-.25, .3)); s.tuyau(S, .0020, .0011, bois)
                s.garnit(S, .0, r.uniform(.1, .85))
    return s

def photo(s, sortie, taille, nom, marge=.006):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    P, F, C, N = np.concatenate(s.P), np.concatenate(s.F), np.concatenate(s.C), np.concatenate(s.N); N = N / (np.linalg.norm(N, axis=1)[:, None] + 1e-9)
    print(nom, "aiguilles", len(P) // 6, "emprise", P.min(0).round(3), P.max(0).round(3))
    me = bpy.data.meshes.new("r"); me.vertices.add(len(P)); me.vertices.foreach_set("co", P.astype("f4").ravel()); me.loops.add(F.size); me.loops.foreach_set("vertex_index", F.astype("i4").ravel())
    me.polygons.add(len(F)); me.polygons.foreach_set("loop_start", np.arange(0, F.size, 4, "i4")); me.update(calc_edges=True)
    for n, v in (("couleur", C), ("relief", N * .5 + .5)): a = me.attributes.new(n, "FLOAT_VECTOR", "POINT"); a.data.foreach_set("vector", v.astype("f4").ravel())
    o = bpy.data.objects.new("r", me); bpy.context.collection.objects.link(o); sc = bpy.context.scene
    c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = 1; k = bpy.data.objects.new("c", c); k.location = (.5, .5, 3); bpy.context.collection.objects.link(k); sc.camera = k
    sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = taille; sc.render.threads_mode = "FIXED"; sc.render.threads = 3
    sc.view_settings.view_transform = "Raw"; sc.render.image_settings.file_format = "OPEN_EXR"; sc.render.image_settings.color_mode = "RGBA"; sc.render.image_settings.color_depth = "16"; sc.world = bpy.data.worlds.new("w")
    out = {}
    for passe in ("couleur", "relief"):
        m = bpy.data.materials.new(passe); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); em = nt.nodes.new("ShaderNodeEmission"); mo = nt.nodes.new("ShaderNodeOutputMaterial"); at = nt.nodes.new("ShaderNodeAttribute"); at.attribute_name = passe
        nt.links.new(em.outputs[0], mo.inputs[0]); x = at.outputs["Vector"]
        if passe == "couleur":  # creux du rameau plus sombres : l'ombre des aiguilles entre elles est dans la planche
            ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = .05; ao.samples = 4; r = nt.nodes.new("ShaderNodeMapRange"); r.inputs["From Min"].default_value = .0; r.inputs["From Max"].default_value = .85; r.inputs["To Min"].default_value = .42; r.inputs["To Max"].default_value = 1.12
            nt.links.new(ao.outputs["AO"], r.inputs["Value"]); v = nt.nodes.new("ShaderNodeVectorMath"); v.operation = "SCALE"; nt.links.new(x, v.inputs[0]); nt.links.new(r.outputs[0], v.inputs["Scale"]); x = v.outputs[0]
        nt.links.new(x, em.inputs[0]); me.materials.clear(); me.materials.append(m); f = f"{sortie}/_{nom}_{passe}.exr"; sc.render.filepath = f; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(f); im.colorspace_settings.name = "Non-Color"; a = np.empty(taille * taille * 4, "f4"); im.pixels.foreach_get(a); out[passe] = a.reshape(taille, taille, 4)[::-1]; os.remove(f)
    A = out["couleur"][..., 3]; m = max(2, int(taille * marge)); A[:m] = 0; A[-m:] = 0; A[:, :m] = 0; A[:, -m:] = 0
    def etale(rgb, a):  # couleur moyenne des aiguilles étendue sous le vide : ni liseré ni teinte qui change au loin
        from scipy.ndimage import gaussian_filter as g
        pre = rgb.copy(); res = np.where(a[..., None] > .02, pre / np.maximum(a, .02)[..., None], 0); acc = np.zeros_like(rgb); poids = np.zeros_like(a)
        moy = pre.reshape(-1, 3).sum(0) / a.sum(); dr = a > .25; W = np.where(dr, 1., 0.)
        for sg in (1.5, 6, 24, 80):
            w = g(W, sg); c = np.stack([g(np.where(dr, res[..., i], 0), sg) for i in range(3)], -1) / np.maximum(w, 1e-5)[..., None]; k = (np.clip(w * 40, 0, 1) * (1 - poids))[..., None]; acc += c * k; poids += k[..., 0]
        acc += moy * (1 - poids)[..., None]; k = np.clip((a - .1) / .5, 0, 1)[..., None]; return res * k + acc * (1 - k)
    c = np.clip(etale(out["couleur"][..., :3], A), 0, 1); s8 = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
    n = etale(out["relief"][..., :3], A) * 2 - 1; n /= np.linalg.norm(n, axis=2)[..., None] + 1e-9
    al = np.clip(A * 1.25, 0, 1)
    Image.fromarray((np.dstack([s8, al]) * 255 + .5).clip(0, 255).astype("u1"), "RGBA").save(f"{sortie}/{nom}_diff.png")
    Image.fromarray(((n * .5 + .5) * 255 + .5).clip(0, 255).astype("u1"), "RGB").save(f"{sortie}/{nom}_nor.png")
    print(nom, "couverture", round(float((al > .45).mean()), 3), "teinte moyenne sRGB", (s8[al > .45].mean(0) * 255).round())

if __name__ == "__main__":
    a = sys.argv[1:]; os.makedirs(a[0], exist_ok=True)
    for n in a[2:]: photo(construit(n), a[0], int(a[1]), n)

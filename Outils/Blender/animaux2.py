# Animaux réalistes du jeu (sanglier, loup) : lit et réécrit directement les fichiers Unity du projet
# (maillages .asset, prefab, animations .anim), pour garder le squelette, les identifiants et les animations.
# Repère de travail : celui d'Unity (x droite, y haut, z avant) ; Blender : (-x, -z, y), l'avant regarde -Y.
# Usage : python animaux2.py <commande> <dossier des vues> ...   (voir la fin du fichier)
import re, os, sys, math, struct
import numpy as np

ICI = os.path.dirname(os.path.abspath(__file__))
BETES = os.path.join(ICI, "..", "..", "Assets", "Resources", "Animals")

# ================================================================ lecture des fichiers Unity
def lire_maillage(chemin):
    """sommets, normales, tangentes, uv0, uv1, triangles, os (indices, poids), poses de liaison"""
    t = open(chemin).read()
    m = {"texte": t, "chemin": chemin}
    n = int(re.search(r"m_VertexCount: (\d+)", t).group(1))
    i, j = t.index("m_Channels:"), t.index("m_DataSize")
    can = [tuple(map(int, c)) for c in re.findall(r"stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", t[i:j])]
    raw = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", t).group(1))
    pas = {}
    for s, o, f, d in can:
        d &= 15
        if d: pas[s] = max(pas.get(s, 0), o + 4 * d)
    debut, p = {}, 0
    for s in sorted(pas): debut[s] = p; p = (p + pas[s] * n + 15) // 16 * 16
    def canal(k):
        s, o, f, d = can[k]; d &= 15
        if not d: return None
        a = np.frombuffer(raw, np.uint8, pas[s] * n, debut[s]).reshape(n, pas[s])[:, o:o + 4 * d]
        return np.frombuffer(a.tobytes(), np.uint32 if f in (10, 11) else np.float32).reshape(n, d).copy()
    m["v"], m["n"], m["t"], m["uv"], m["uv1"], m["w"], m["b"] = (canal(k) for k in (0, 1, 2, 4, 5, 12, 13))
    if m["w"] is None and m["b"] is not None: m["w"] = np.ones((n, 1), np.float32)
    idx = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", t).group(1)), np.uint16 if "m_IndexFormat: 0" in t else np.uint32)
    m["f"] = idx.reshape(-1, 3).astype(int)
    bp = t[t.index("m_BindPose:"):t.index("m_BoneNameHashes")]
    m["bind"] = np.array([float(x) for x in re.findall(r"e\d\d: (\S+)", bp)]).reshape(-1, 4, 4)
    return m

def _q(q):
    x, y, z, w = np.asarray(q, float) / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def trs(p, q, s):
    m = np.eye(4); m[:3, :3] = _q(q) * np.asarray(s, float); m[:3, 3] = p; return m

def _v(s): return [float(x) for x in re.findall(r"[xyzw]: ([^,}\s]+)", s)]

def lire_prefab(chemin):
    blocs = re.split(r"\n--- !u!", "\n" + open(chemin).read()); obj = {}
    for b in blocs[1:]:
        m = re.match(r"(\d+) &(-?\d+)[^\n]*\n(.*)", b, re.S)
        if m: obj[m.group(2)] = (int(m.group(1)), m.group(3))
    tr, rend = {}, []
    for i, (c, t) in obj.items():
        if c in (4, 224):
            go = re.search(r"m_GameObject: \{fileID: (-?\d+)", t).group(1)
            tr[i] = dict(nom=re.search(r"m_Name: (.*)", obj[go][1]).group(1), pere=re.search(r"m_Father: \{fileID: (-?\d+)", t).group(1), go=go,
                         p=_v(re.search(r"m_LocalPosition: (.*)", t).group(1)), q=_v(re.search(r"m_LocalRotation: (.*)", t).group(1)), s=_v(re.search(r"m_LocalScale: (.*)", t).group(1)))
        if c in (137, 23, 33): rend.append((c, i, t))
    parGo = {d["go"]: i for i, d in tr.items()}
    r = []
    for c, i, t in rend:
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)", t).group(1); g = re.search(r"m_Mesh: \{fileID: \d+, guid: (\w+)", t)
        os_ = re.findall(r"- \{fileID: (-?\d+)\}", t[t.index("m_Bones:"):t.index("m_BlendShapeWeights")]) if c == 137 else None
        r.append(dict(type=c, noeud=parGo[go], mesh=g.group(1) if g else None, os=os_, mats=re.findall(r"guid: (\w+)", t[t.index("m_Materials:"):t.index("m_StaticBatchInfo")]) if "m_Materials:" in t else []))
    return tr, r

def chemins(tr):
    def ch(i): return "" if tr[i]["pere"] == "0" else (ch(tr[i]["pere"]) + "/" + tr[i]["nom"]).lstrip("/")
    return {i: ch(i) for i in tr}

def lire_anim(chemin):
    t = open(chemin).read(); r = {}
    for cle, nom in (("m_RotationCurves", "q"), ("m_PositionCurves", "p"), ("m_ScaleCurves", "s")):
        m = re.search(r"\n  " + cle + r":\n(.*?)(?=\n  m_)", t, re.S)
        if not m: continue
        for b in re.split(r"\n  - curve:", "\n" + m.group(1))[1:]:
            path = re.search(r"\n    path: ?(.*)", b).group(1)
            T = [float(x) for x in re.findall(r"\n        time: (\S+)", b)]
            V = np.array([_v(x) for x in re.findall(r"\n        value: (.*)", b)]); I = np.array([[float(y) if "nfinity" not in y else 0 for y in re.findall(r"[xyzw]: ([^,}\s]+)", x)] for x in re.findall(r"\n        inSlope: (.*)", b)])
            O = np.array([[float(y) if "nfinity" not in y else 0 for y in re.findall(r"[xyzw]: ([^,}\s]+)", x)] for x in re.findall(r"\n        outSlope: (.*)", b)])
            r.setdefault(path, {})[nom] = (np.array(T), V, I, O)
    return r

def _courbe(c, t):
    T, V, I, O = c
    if t <= T[0]: return V[0]
    if t >= T[-1]: return V[-1]
    k = int(np.searchsorted(T, t, "right")) - 1; d = T[k + 1] - T[k]; u = (t - T[k]) / d
    return (2 * u ** 3 - 3 * u ** 2 + 1) * V[k] + (u ** 3 - 2 * u ** 2 + u) * d * O[k] + (-2 * u ** 3 + 3 * u ** 2) * V[k + 1] + (u ** 3 - u ** 2) * d * I[k + 1]

def duree(a): return max([c[0][-1] for d in a.values() for c in d.values()] or [0])

def poses(tr, anim=None, t=0.):
    """matrices monde de tous les noeuds ; repos du prefab si anim est vide"""
    ch = chemins(tr); W = {}
    def w(i):
        if i in W: return W[i]
        d = tr[i]; a = (anim or {}).get(ch[i], {})
        L = trs(_courbe(a["p"], t) if "p" in a else d["p"], _courbe(a["q"], t) if "q" in a else d["q"], _courbe(a["s"], t) if "s" in a else d["s"])
        W[i] = L if d["pere"] == "0" else w(d["pere"]) @ L; return W[i]
    for i in tr: w(i)
    return W

def peau(m, r, W):
    """sommets et normales posés, comme le fait Unity"""
    v = np.c_[m["v"], np.ones(len(m["v"]))]; M = np.stack([W[o] @ m["bind"][k] for k, o in enumerate(r["os"])])
    A = np.einsum("ni,nijk->njk", m["w"], M[m["b"].astype(int)])
    P = np.einsum("nij,nj->ni", A, v)[:, :3]; N = np.einsum("nij,nj->ni", A[:, :3, :3], m["n"]); return P, N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)

def guids(dossier):
    g = {}
    for f in os.listdir(dossier):
        if f.endswith(".meta"): g[re.search(r"guid: (\w+)", open(os.path.join(dossier, f)).read()).group(1)] = f[:-5]
    return g

def charger(bete, maillages=None):
    """{nom du fichier: (maillage, rendu)}, noeuds, animations"""
    d = os.path.join(BETES, bete); g = guids(d); tr, rend = lire_prefab(os.path.join(d, bete + ".prefab")); r = []
    for x in rend:
        if x["type"] != 137: continue
        f = g[x["mesh"]]; m = lire_maillage(os.path.join(d, f)); r.append((f, m, x, g[x["mats"][0]][:-4]))
    return r, tr, {f.split("|")[-1][:-5].lower(): lire_anim(os.path.join(d, f)) for f in os.listdir(d) if f.endswith(".anim")}

# ================================================================ écriture d'un maillage Unity
def _hexf(a): return a.tobytes().hex()

def ecrire_maillage(src, dst, v, n, t, uv, f, w=None, b=None, uv1=None):
    """remplace la géométrie dans le texte du .asset d'origine : nom, os, poses de liaison et empreintes gardés"""
    x = src["texte"]; N = len(v); assert N < 65536 and f.max() < N
    v, n, t, uv = (np.asarray(a, np.float32) for a in (v, n, t, uv)); w = np.asarray(w, np.float32); b = np.asarray(b, np.uint32)
    s1 = [uv] + ([np.asarray(uv1, np.float32)] if uv1 is not None else [])
    flux = [np.c_[v, n, t].tobytes(), np.concatenate(s1, 1).tobytes(), np.concatenate([w.view(np.uint32), b], 1).tobytes()]
    data = b""
    for k, s in enumerate(flux):
        data += s
        if k < 2: data += b"\0" * (-len(data) % 16)
    c = [(0, 0, 0, 3), (0, 12, 0, 3), (0, 24, 0, 4), (0, 0, 0, 0), (1, 0, 0, 2), (1, 8, 0, 2) if uv1 is not None else (0, 0, 0, 0)] + [(0, 0, 0, 0)] * 6 + [(2, 0, 0, 4), (2, 16, 10, 4)]
    can = "m_Channels:\n" + "".join("    - stream: %d\n      offset: %d\n      format: %d\n      dimension: %d\n" % k for k in c)
    i, j = x.index("m_Channels:"), x.index("    m_DataSize"); x = x[:i] + can + x[j:]
    x = re.sub(r"m_VertexCount: \d+", "m_VertexCount: %d" % N, x); x = re.sub(r"m_DataSize: \d+", "m_DataSize: %d" % len(data), x, count=1)
    x = re.sub(r"_typelessdata: [0-9a-f]*", "_typelessdata: " + data.hex(), x); x = re.sub(r"m_IndexBuffer: [0-9a-f]*", "m_IndexBuffer: " + f.astype(np.uint16).tobytes().hex(), x)
    x = re.sub(r"indexCount: \d+", "indexCount: %d" % f.size, x, count=1); x = re.sub(r"(baseVertex: 0\n    firstVertex: 0\n    vertexCount: )\d+", r"\g<1>%d" % N, x, count=1)
    # boîte de chaque os dans son repère, puis boîte du maillage dans celui de l'os racine (convention d'Unity : la boîte locale garde sa place)
    bb = []
    for k in range(len(src["bind"])):
        s = ((w > 0) & (b == k)).any(1)
        if not s.any(): bb.append("  - m_Min: {x: Infinity, y: Infinity, z: Infinity}\n    m_Max: {x: -Infinity, y: -Infinity, z: -Infinity}\n"); continue
        q = (np.c_[v[s], np.ones(s.sum())] @ src["bind"][k].T)[:, :3]
        bb.append("  - m_Min: {x: %.7g, y: %.7g, z: %.7g}\n    m_Max: {x: %.7g, y: %.7g, z: %.7g}\n" % (*q.min(0), *q.max(0)))
    i, j = x.index("  m_BonesAABB:"), x.index("  m_VariableBoneCountWeights"); x = x[:i] + "  m_BonesAABB:\n" + "".join(bb) + x[j:]
    c0, e0 = (v.min(0) + v.max(0)) / 2, (v.max(0) - v.min(0)) / 2
    x = re.sub(r"m_Center: \{[^}]*\}", "m_Center: {x: %.7g, y: %.7g, z: %.7g}" % tuple(c0), x); x = re.sub(r"m_Extent: \{[^}]*\}", "m_Extent: {x: %.7g, y: %.7g, z: %.7g}" % tuple(e0), x)
    open(dst, "w").write(x)

def tangentes(v, n, uv, f):
    e1, e2 = v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]; d1, d2 = uv[f[:, 1]] - uv[f[:, 0]], uv[f[:, 2]] - uv[f[:, 0]]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = np.where(abs(det) < 1e-12, 0, 1 / np.where(abs(det) < 1e-12, 1, det))[:, None]
    T, B = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) * r, (e2 * d1[:, :1] - e1 * d2[:, :1]) * r; l = np.linalg.norm(np.cross(e1, e2), axis=1, keepdims=True)
    T, B = (x / np.maximum(np.linalg.norm(x, axis=1, keepdims=True), 1e-9) * l for x in (T, B)); t, b = np.zeros_like(v), np.zeros_like(v)
    for k in range(3): np.add.at(t, f[:, k], T); np.add.at(b, f[:, k], B)
    t -= n * (t * n).sum(1, keepdims=True); L = np.linalg.norm(t, axis=1, keepdims=True); t = np.where(L > 1e-9, t / np.maximum(L, 1e-9), np.cross(n, [0, 1, .01]))
    return np.c_[t, np.where((np.cross(n, t) * b).sum(1) < 0, -1., 1.)]

# ================================================================ vues de contrôle (Blender, Cycles)
def vb(a): a = np.asarray(a, float); return np.stack([-a[..., 0], -a[..., 2], a[..., 1]], -1)
def vu(a): a = np.asarray(a, float); return np.stack([-a[..., 0], a[..., 2], -a[..., 1]], -1)

def scene():
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.samples = 24; s.cycles.use_denoising = False
    s.view_settings.view_transform = "AgX"; s.render.threads_mode = "FIXED"; s.render.threads = 3
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.5, .55, .62, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
    from mathutils import Euler
    for e, r, c in ((3.2, (50, 0, 40), (1, .95, .88)), (1., (60, 0, -130), (.8, .9, 1))):
        l = bpy.data.lights.new("l", "SUN"); l.energy = e; l.color = c; l.angle = .06; o = bpy.data.objects.new("l", l); o.rotation_euler = Euler([math.radians(a) for a in r]); s.collection.objects.link(o)
    return s

def objet(nom, P, N, uv, f, mat):
    import bpy
    me = bpy.data.meshes.new(nom); me.from_pydata(vb(P).tolist(), [], f[:, ::-1].tolist()); 
    if uv is not None: me.uv_layers.new(name="uv").data.foreach_set("uv", uv[f[:, ::-1].ravel()].astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(f))
    if N is not None: me.normals_split_custom_set_from_vertices(vb(N).tolist())
    o = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(o)
    if mat: me.materials.append(mat)
    return o

def matiere(nom, col=(1, 1, 1), diff=None, nor=None, alpha=False, rug=.8, force=.8):
    import bpy
    m = bpy.data.materials.new(nom); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = rug; b.inputs["Specular IOR Level"].default_value = .5
    b.inputs["Base Color"].default_value = (*col, 1)
    if diff:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(diff); t.image.alpha_mode = "CHANNEL_PACKED"; x = nt.nodes.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1; x.inputs[7].default_value = (*col, 1)
        nt.links.new(t.outputs[0], x.inputs[6]); nt.links.new(x.outputs[2], b.inputs["Base Color"])
        if alpha: c = nt.nodes.new("ShaderNodeMath"); c.operation = "GREATER_THAN"; c.inputs[1].default_value = .35; nt.links.new(t.outputs[1], c.inputs[0]); nt.links.new(c.outputs[0], b.inputs["Alpha"])
    if nor:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(nor); t.image.colorspace_settings.name = "Non-Color"; k = nt.nodes.new("ShaderNodeNormalMap"); k.inputs[0].default_value = force; nt.links.new(t.outputs[0], k.inputs[1]); nt.links.new(k.outputs[0], b.inputs["Normal"])
    return m

def montrer(bete, sortie, anim=None, t=0., azimuts=(60,), taille=500, haut=.12, zoom=1., cible=None, sol=True):
    """rend l'animal posé avec ses fichiers du projet, comme le ferait Animal.cs"""
    import bpy; from mathutils import Vector
    s = scene(); L, tr, A = charger(bete); d = os.path.join(BETES, bete); tex = [f for f in os.listdir(d) if f.endswith(".png")]
    W = poses(tr, A[anim] if anim else None, t); lo, hi = [], []
    for f, m, r, mat in L:
        k = mat.lower().split(" ")[0]; diff = nor = None
        for x in tex:
            y = x[:-4].lower()
            if k in y or (len(tex) <= 2 and y.endswith("_diff")):
                if "normal" in y: nor = os.path.join(d, x)
                else: diff = os.path.join(d, x)
        c = (.05, .04, .03) if "eye" in k else (.12, .1, .08) if "claw" in k else (.75, .7, .6) if "teeth" in k else (1, 1, 1)
        P, N = peau(m, r, W); objet(f, P, N, m["uv"], m["f"], matiere(mat, c, diff, nor, "fur" in k, .25 if "eye" in k else .8)); lo.append(vb(P).min(0)); hi.append(vb(P).max(0))
    lo, hi = np.min(lo, 0), np.max(hi, 0); c = (lo + hi) / 2 if cible is None else vb(np.array(cible)); R = np.linalg.norm(hi - lo) / 2 / zoom
    if sol:
        g = bpy.data.meshes.new("sol"); q = 30 * R; g.from_pydata([(-q, -q, lo[2]), (q, -q, lo[2]), (q, q, lo[2]), (-q, q, lo[2])], [], [(0, 1, 2, 3)]); g.materials.append(matiere("sol", (.12, .115, .105))); s.collection.objects.link(bpy.data.objects.new("sol", g))
    cam = bpy.data.cameras.new("c"); cam.lens = 70; o = bpy.data.objects.new("c", cam); s.collection.objects.link(o); s.camera = o; s.render.resolution_x = s.render.resolution_y = taille; r = []
    cam.clip_end = 1000 * R; cam.clip_start = R * .01
    for a in azimuts:
        a = math.radians(a); D = Vector((math.sin(a) * math.cos(haut), -math.cos(a) * math.cos(haut), math.sin(haut))); o.location = Vector(c) + D * R * 4.1; o.rotation_euler = (-D).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = "%s_%03d.png" % (sortie, round(math.degrees(a))); bpy.ops.render.render(write_still=True); r.append(s.render.filepath)
    return r

def planche(images, sortie, col=3):
    from PIL import Image
    I = [Image.open(i).convert("RGB") for i in images]; w, h = I[0].size; P = Image.new("RGB", (w * min(col, len(I)), h * ((len(I) + col - 1) // col)))
    for k, i in enumerate(I): P.paste(i, (k % col * w, k // col * h))
    P.save(sortie, quality=90)
    for i in images: os.remove(i)

# ================================================================ outils de surface et de peinture
def raster(uv, f, W, H):
    """triangle et coordonnées barycentriques de chaque point de la texture (ligne 0 = haut de l'image)"""
    T = np.full((H, W), -1); B = np.zeros((H, W, 3)); p = np.c_[uv[:, 0] * W, (1 - uv[:, 1]) * H]
    for k, t in enumerate(f):
        a, b, c = p[t]; x0, y0 = np.floor(np.minimum(np.minimum(a, b), c) - 1).astype(int).clip(0); x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c) + 1).astype(int); x1, y1 = min(x1, W), min(y1, H)
        d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(d) < 1e-12 or x1 <= x0 or y1 <= y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); u = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d; v = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d; w = 1 - u - v
        s = (u >= -1e-6) & (v >= -1e-6) & (w >= -1e-6); T[y0:y1, x0:x1][s] = k; B[y0:y1, x0:x1][s] = np.stack([u, v, w], -1)[s]
    return T, B

_g = np.random.default_rng(7).random((64, 64, 64)).astype(np.float32)
def bruit3(p):
    """bruit de valeur continu, périodique de 64 mailles"""
    i = np.floor(p).astype(int); u = p - i; u = u * u * (3 - 2 * u); r = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): r = r + _g[(i[..., 0] + a) & 63, (i[..., 1] + b) & 63, (i[..., 2] + c) & 63] * (u[..., 0] if a else 1 - u[..., 0]) * (u[..., 1] if b else 1 - u[..., 1]) * (u[..., 2] if c else 1 - u[..., 2])
    return r
def fbm(p, n=4): return sum(bruit3(p * 2.03 ** k + 17.3 * k) * .5 ** k for k in range(n)) / sum(.5 ** k for k in range(n))

def meches(p, d, ech, long, pas=None):
    """poils : bruit fin étiré le long du sens du pelage (d), continu d'un îlot à l'autre ; renvoie environ 0..1"""
    r = 0; w = 0; pas = pas or max(10, int(2 * long * ech * .9))   # un pas plus court qu'une maille du bruit, sinon les poils se pointillent
    for s in np.linspace(-1, 1, pas): k = 1 - .75 * abs(s); r = r + k * bruit3((p + d * (s * long)) * ech); w += k
    r = r / w; return np.clip((r - r.mean()) / (r.std() * 4.5) + .5, 0, 1)

def boucher(img, pris):
    """étend les bords des îlots pour que les niveaux de détail ne bavent pas"""
    from scipy.ndimage import distance_transform_edt
    i = distance_transform_edt(~pris, return_distances=False, return_indices=True); return img[tuple(i)]

def relief(h, P, pris, force):
    """carte de normales (vert vers le haut) à partir d'une hauteur en unités du modèle"""
    gx = np.zeros_like(h); gy = np.zeros_like(h); gx[:, 1:-1] = (h[:, 2:] - h[:, :-2]) / 2; gy[1:-1] = (h[:-2] - h[2:]) / 2
    lx = np.zeros_like(h); ly = np.zeros_like(h); lx[:, 1:-1] = np.linalg.norm(P[:, 2:] - P[:, :-2], axis=-1) / 2; ly[1:-1] = np.linalg.norm(P[:-2] - P[2:], axis=-1) / 2
    e = lambda l: np.where((l > 1e-6) & pris, l, np.median(l[pris])); m = np.median(lx[pris]); lx, ly = (np.clip(e(l), m * .5, m * 2) for l in (lx, ly))
    n = np.stack([-gx / lx * force, -gy / ly * force, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); n[~pris] = (0, 0, 1); return n

def lin(h): return np.array([(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4) for x in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))])
def srgb(a): a = np.clip(a, 0, 1); return np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
def pas(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mel(a, b, k): k = np.asarray(k)[..., None]; return a * (1 - k) + b * k
def unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)

def normales(v, f):
    c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); n = np.zeros_like(v)
    for k in range(3): np.add.at(n, f[:, k], c)
    return unit(n)

def poids_proches(m, p, bloquer=None):
    """poids d'os pris sur la surface d'origine au point le plus proche (interpolés dans le triangle) : matrice points x os"""
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    nb = len(m["bind"]); D = np.zeros((len(m["v"]), nb)); np.add.at(D, (np.arange(len(D))[:, None], m["b"].astype(int)), m["w"])
    F = m["f"] if bloquer is None else m["f"][~bloquer[m["f"]].any(1)]; T = BVHTree.FromPolygons([tuple(x) for x in m["v"].tolist()], F.tolist()); R = np.zeros((len(p), nb))
    for i, x in enumerate(p):
        q, _, k, _ = T.find_nearest(Vector(x)); t = F[k]; a, b, c = m["v"][t].astype(float); q = np.array(q)
        A = np.stack([b - a, c - a], 1); s, *_ = np.linalg.lstsq(A, q - a, rcond=None); w = np.clip([1 - s.sum(), s[0], s[1]], 0, 1); R[i] = (w / w.sum()) @ D[t]
    return R

def adoucir(R, f, tours, k=.5):
    from scipy.sparse import coo_matrix
    n = len(R); e = np.r_[f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]; e = np.r_[e, e[:, ::-1]]; A = coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)).tocsr(); A.data[:] = 1; d = np.maximum(np.asarray(A.sum(1)).ravel(), 1)
    for _ in range(tours): R = R * (1 - k) + (A @ R) / d[:, None] * k
    return R

def quatre(R):
    b = np.argsort(-R, 1)[:, :4]; w = np.take_along_axis(R, b, 1); w[w < .01] = 0; w /= w.sum(1, keepdims=True); b[w == 0] = 0; return w.astype(np.float32), b.astype(np.uint32)

def deplier(v, f, groupe, couture, marge=.004):
    """dépliage par Blender : 'couture' dit pour deux triangles voisins s'il faut couper ; renvoie un uv par coin"""
    import bpy, bmesh
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("d"); me.from_pydata(v.tolist(), [], f.tolist()); o = bpy.data.objects.new("d", me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    for e in bm.edges:
        if len(e.link_faces) == 2: a, b = (x.index for x in e.link_faces); e.seam = bool(groupe[a] != groupe[b] or couture(a, b))
    bm.to_mesh(me); bm.free(); me.uv_layers.new(name="uv")
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.unwrap(method="MINIMUM_STRETCH", margin=.002, iterations=40); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=marge, rotate=True, shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
    a = np.zeros(len(f) * 6, np.float32); o.data.uv_layers[0].data.foreach_get("uv", a); return a.reshape(-1, 3, 2)

def souder(cles):
    """regroupe les coins identiques : (indices des coins gardés, triangles)"""
    _, i, inv = np.unique(np.round(cles, 6), axis=0, return_index=True, return_inverse=True); return i, inv.ravel().reshape(-1, 3)

# ================================================================ le sanglier
# Repère du maillage d'origine (pose de liaison) : x côté, y avant, z haut ; 1 unité = 0,45 m en jeu.
def _pch(t):
    from scipy.interpolate import PchipInterpolator
    a = np.array(sorted(t), float); return a[0, 0], a[-1, 0], PchipInterpolator(a[:, 0], a[:, 1:], axis=0)
def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def smax(a, b, k): return -smin(-a, -b, k)
def _ell(p, c, r): q = (p - c) / r; l = np.linalg.norm(q, axis=-1); return l * (l - 1) / np.maximum(np.linalg.norm(q / r, axis=-1), 1e-6)
def _loft_y(p, S, e=2.25):
    """S : y, dessus, dessous, demi-largeur, hauteur relative du plus large"""
    a, b, F = _pch(S); y = np.clip(p[..., 1], a, b); s = F(y); hau, bas, w, k = (s[..., i] for i in range(4)); c = bas + (hau - bas) * k; dz = p[..., 2] - c; h = np.where(dz > 0, hau - c, c - bas)
    f = ((abs(p[..., 0]) / w) ** e + (abs(dz) / h) ** e) ** (1 / e); d = (f - 1) * np.minimum(w, h); o = np.maximum(a - p[..., 1], p[..., 1] - b); return np.where(o > 0, np.hypot(np.maximum(d, 0), o), d)
def _loft_z(p, S):
    """S : z, cx, cy, rx, ry"""
    a, b, F = _pch(S); s = F(np.clip(p[..., 2], a, b)); q = np.hypot((p[..., 0] - s[..., 0]) / s[..., 2], (p[..., 1] - s[..., 1]) / s[..., 3]); d = (q - 1) * np.minimum(s[..., 2], s[..., 3]); o = np.maximum(a - p[..., 2], p[..., 2] - b); return np.where(o > 0, np.hypot(np.maximum(d, 0), o), d)

TRONC = [(-.80, .16, .00, .04, .5), (-.74, .33, -.14, .17, .5), (-.60, .455, -.30, .32, .5), (-.38, .575, -.38, .405, .5), (-.1, .665, -.44, .44, .5), (.2, .755, -.505, .465, .48), (.5, .865, -.545, .475, .46), (.75, .945, -.55, .465, .45),
         (.95, .955, -.53, .44, .45), (1.15, .91, -.505, .41, .46), (1.35, .825, -.505, .375, .47), (1.55, .715, -.515, .35, .47), (1.72, .61, -.515, .325, .46), (1.87, .49, -.505, .285, .45), (2.02, .355, -.47, .23, .42), (2.18, .225, -.43, .18, .42),
         (2.36, .115, -.40, .145, .45), (2.52, .03, -.385, .124, .48), (2.66, -.045, -.375, .112, .5)]
MACHOIRE = [(1.60, -.30, -.50, .20, .6), (1.8, -.31, -.545, .205, .6), (2.0, -.34, -.55, .155, .6), (2.18, -.36, -.53, .112, .6), (2.34, -.375, -.505, .09, .6), (2.46, -.385, -.48, .078, .6), (2.52, -.395, -.455, .05, .6)]
PATTE_AV = [(.30, .33, 1.0, .12, .24), (.05, .385, .99, .15, .255), (-.25, .42, .97, .135, .20), (-.48, .452, .925, .098, .135), (-.68, .472, .885, .073, .090), (-.80, .479, .868, .077, .088), (-.92, .482, .855, .058, .064), (-1.08, .483, .850, .055, .060), (-1.165, .484, .852, .063, .072), (-1.255, .484, .872, .066, .074)]
PATTE_AR = [(.25, .28, -.20, .16, .33), (.0, .345, -.18, .185, .345), (-.2, .392, -.17, .160, .27), (-.40, .43, -.205, .122, .19), (-.58, .443, -.285, .086, .125), (-.74, .446, -.368, .066, .098), (-.84, .446, -.362, .058, .080), (-.98, .446, -.325, .053, .063), (-1.10, .446, -.297, .061, .070), (-1.195, .446, -.272, .064, .072)]

def corps_sdf(p):
    q = p.copy(); q[..., 0] = abs(q[..., 0]); d = _loft_y(q, TRONC)
    for c, r, k in (((.33, .93, .12), (.17, .33, .47), .14), ((.29, -.18, .08), (.20, .36, .46), .14), ((.20, 1.68, -.16), (.16, .25, .26), .12), ((.0, 1.45, -.36), (.24, .45, .22), .12), ((.165, 1.99, .235), (.075, .15, .075), .07), ((.0, .35, -.38), (.36, .6, .26), .14)): d = smin(d, _ell(q, np.array(c), np.array(r)), k)
    d = smin(d, _loft_y(q, MACHOIRE, 2.1), .035)
    for S in (PATTE_AV, PATTE_AR): d = smin(d, _loft_z(q, S), .07)
    # boutoir, narines, orbite, plis derrière le groin
    b = np.maximum(np.hypot(q[..., 0] / .128, (q[..., 2] + .222) / .150) - 1, 0) * .134; b = np.hypot(b, np.maximum(abs(q[..., 1] - 2.692 + .12 * (q[..., 2] + .228)) - .018, 0)) - .018; d = smin(d, b, .03)
    d = smax(d, -_ell(q, np.array((.050, 2.735, -.222)), np.array((.029, .034, .038))), .03)
    d = smax(d, -_ell(q, np.array((.268, 2.035, .165)), np.array((.036, .050, .034))), .022)
    return d

def _nappe(P, ferme=True):
    """grille nu x nv (fermée en u) -> sommets, triangles orientés vers l'extérieur, uv"""
    nu, nv = P.shape[:2]; f = []
    for i in range(nu - 1):
        for j in range(nv - 1): a, b, c, d = i * nv + j, (i + 1) * nv + j, (i + 1) * nv + j + 1, i * nv + j + 1; f += [(a, b, c), (a, c, d)]
    u = np.stack(np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing="ij"), -1); return P.reshape(-1, 3), np.array(f), u.reshape(-1, 2)

def _tuyau(pts, r, nu, plat=None):
    pts = np.asarray(pts, float); t = unit(np.gradient(pts, axis=0)); x = unit(np.cross(t, [0.02, .1, 1.])); y = np.cross(t, x); a = np.linspace(0, 2 * np.pi, nu); ry = r if plat is None else plat
    return np.stack([pts + x * (np.cos(k) * r)[:, None] + y * (np.sin(k) * ry)[:, None] for k in a])

def _oriente(v, f, dehors):
    c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); g = v[f].mean(1); return f[:, ::-1] if ((g - dehors(g)) * c).sum() < 0 else f

def oreille():
    """oreille droite (x > 0) : coque épaisse, dressée, creusée vers l'avant et l'extérieur"""
    base, haut = np.array([.215, 1.70, .50]), np.array([.375, 1.60, .925]); ax = unit(haut - base); dev = unit(np.array([.45, .85, 0.])); dev = unit(dev - ax * (dev @ ax)); lat = np.cross(ax, dev); nu, nv = 21, 9; P = np.zeros((nu, nv, 3))
    for j, t in enumerate(np.linspace(0, 1, nv)):
        l = .125 * (1 - t) ** .62 * (1 + .55 * t) + .004; e = .030 * (1 - .8 * t); creux = .085 * (1 - t) ** .5 * min(1, .25 + 2 * t); c = base + (haut - base) * t - dev * .035 * math.sin(t * math.pi)
        for i, a in enumerate(np.linspace(0, 2 * np.pi, nu)):
            s = math.cos(a); q = math.sin(a); P[i, j] = c + lat * l * s + dev * ((s * s - 1) * creux + (e * q if q < 0 else -e * .5 * q)) 
    v, f, u = _nappe(P); return v, _oriente(v, f, lambda g: base + np.outer((g - base) @ ax, ax) - dev * .05), u

def _gradient(sdf, p, e=.004):
    return np.stack([sdf(p + e * np.eye(3)[k]) - sdf(p - e * np.eye(3)[k]) for k in range(3)], -1) / (2 * e)

def demi_corps(tris, pas_=.0165):
    """moitié x >= 0 du corps : surface de niveau, allégée puis reposée exactement sur la forme"""
    import bpy; from skimage.measure import marching_cubes
    lo, hi = np.array([0, -.92, -1.30]), np.array([.72, 2.86, 1.05]); ax = [np.arange(lo[i], hi[i], pas_) for i in range(3)]; v, f, _, _ = marching_cubes(corps_sdf(np.stack(np.meshgrid(*ax, indexing="ij"), -1)), 0, spacing=(pas_,) * 3); v = v + lo
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("c"); me.from_pydata(v.tolist(), [], f.tolist()); o = bpy.data.objects.new("c", me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    d = o.modifiers.new("d", "DECIMATE"); d.ratio = tris / len(f); d.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="d"); me = o.data
    v = np.array([x.co[:] for x in me.vertices]); f = np.array([p.vertices[:] for p in me.polygons]); bord = v[:, 0] < .004
    for _ in range(4):
        g = _gradient(corps_sdf, v); v -= g * (corps_sdf(v) / np.maximum((g * g).sum(1), .2))[:, None] * .8; v[bord, 0] = 0
    n = unit(_gradient(corps_sdf, v)); n[bord, 0] = 0; n = unit(n); c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    if (c * n[f[:, 0]]).sum() < 0: f = f[:, ::-1]
    return v, f, n

def _onglon(c, cote, L=.15, l=.052, h=.115, av=1.):
    """un doigt de sabot : coin court, pointe vers l'avant"""
    nu, nv = 13, 6; P = np.zeros((nu, nv, 3)); a = np.linspace(0, 2 * np.pi, nu)
    for j, (z, k, d) in enumerate(((h, .78, -.012), (h * .75, .9, -.004), (h * .35, 1.0, .006), (.008, 1.05, .016), (0, .98, .016), (0, .0, .016))):
        s, q = np.cos(a), np.sin(a); y = np.where(q > 0, q * L * .62, q * L * .40); x = s * l * np.where(q > 0, 1 - .45 * q ** 2, 1); P[:, j] = np.stack([c[0] + cote * l * .98 + x * k, c[1] + (y * k + d) * av, np.full(nu, c[2] + z)], -1)
    v, f, u = _nappe(P); m = v.mean(0); return v, _oriente(v, f, lambda g: m), u

def pieces_dures():
    """sabots, ergots, défenses, oeil (côté x > 0) : nom, sommets, triangles, uv locaux"""
    r = []
    for cx, cy, z in ((.484, .872, -1.322), (.446, -.268, -1.262)):
        for s in (-1, 1): r.append(("sabot", *_onglon((cx, cy + .012, z), s, .175, .046, .105)))
        for s in (-1, 1):
            q = np.array([(cx + s * .030, cy - .040, z + .185), (cx + s * .036, cy - .072, z + .165), (cx + s * .040, cy - .092, z + .135), (cx + s * .042, cy - .100, z + .105)]); v, f, u = _nappe(_tuyau(q, np.array([.022, .024, .019, .003]), 8)); r.append(("sabot", v, _oriente(v, f, lambda g, q=q: q[np.linalg.norm(g[:, None] - q[None], axis=2).argmin(1)]), u))
    # défense du bas : large courbe vers le haut et le dehors ; grès : courte, retroussée
    for pts, r0 in (([(.098, 2.40, -.40), (.135, 2.425, -.345), (.170, 2.425, -.275), (.190, 2.40, -.205), (.192, 2.362, -.145)], .027), ([(.105, 2.30, -.365), (.150, 2.315, -.355), (.180, 2.315, -.320), (.190, 2.30, -.280)], .024)):
        from scipy.interpolate import CubicSpline
        k = np.linspace(0, 1, len(pts)); q = CubicSpline(k, np.array(pts))(np.linspace(0, 1, 9)); P = _tuyau(q, r0 * (1 - np.linspace(0, 1, 9) ** 1.8) + .0015, 9, r0 * .7 * (1 - np.linspace(0, 1, 9) ** 1.8) + .0015); v, f, u = _nappe(P); r.append(("defense", v, _oriente(v, f, lambda g, q=q: q[np.linalg.norm(g[:, None] - q[None], axis=2).argmin(1)]), u))
    R = .050; N = unit(np.array([.80, .42, .42])); a = unit(np.cross([0, 0, 1.], N)); b = np.cross(N, a); s = np.linspace(-.2, .3, 501); q = np.array([.2, 2.035, .165]) + s[:, None] * N; c = q[np.where(corps_sdf(q) < 0)[0].max()] - N * (R - .013);   # affleure la peau
    P = np.zeros((13, 6, 3))
    for i, t in enumerate(np.linspace(0, 2 * np.pi, 13)):
        for j, k in enumerate(np.linspace(0, 1.45, 6)): P[i, j] = c + R * (N * math.cos(k) + (a * math.cos(t) + b * math.sin(t)) * math.sin(k))
    v, f, _ = _nappe(P); d = v - c; r.append(("oeil", v, _oriente(v, f, lambda g: c), np.stack([d @ a, d @ b], -1) / (2 * R) + .5)); return r

QUEUE = [(.0, -.735, .24), (0, -.805, .16), (0, -.845, .02), (0, -.86, -.16), (0, -.862, -.34), (0, -.855, -.50)]
def demi_queue():
    from scipy.interpolate import CubicSpline
    q = CubicSpline(np.linspace(0, 1, len(QUEUE)), np.array(QUEUE))(np.linspace(0, 1, 12)); r = np.interp(np.linspace(0, 1, 12), (0, .2, .6, .9, 1), (.062, .042, .030, .026, .006)); t = unit(np.gradient(q, axis=0)); P = np.zeros((7, 12, 3))
    for i, a in enumerate(np.linspace(-np.pi / 2, np.pi / 2, 7)): P[i] = q + np.array([1., 0, 0]) * (r * math.cos(a))[:, None] + np.cross(t, [1., 0, 0]) * (r * math.sin(a))[:, None]
    P[[0, -1], :, 0] = 0; v, f, u = _nappe(P); return v, _oriente(v, f, lambda g: np.c_[g[:, 0] * 0 - .02, q[abs(g[:, 2:] - q[None, :, 2]).argmin(1), 1:]]), u

def soies(rng, corps):
    """touffes de soies : base (3), direction, longueur, largeur, étiquette. Crinière dorsale, joues, ventre, bout de queue"""
    v, f, n = corps; B = []
    def dos(y):
        z = np.full(len(y), 1.0); x = rng.normal(0, .045, len(y)).clip(-.12, .12); p = np.stack([x, y, z], -1)
        for _ in range(12): p[:, 2] -= corps_sdf(p) * .8
        return p
    y = np.concatenate([rng.uniform(.35, 1.72, 330), rng.uniform(-.45, .35, 110)]); p = dos(y); g = unit(_gradient(corps_sdf, p)); L = np.interp(y, (-.45, .2, .7, 1.2, 1.6, 1.75), (.07, .11, .19, .20, .15, .11)) * rng.uniform(.7, 1.15, len(y))
    d = unit(g * .75 + np.array([0, -1., 0]) * rng.uniform(.55, 1.25, len(y))[:, None] + rng.normal(0, .12, (len(y), 3))); B.append((p, g, d, L, rng.uniform(.016, .026, len(y))))
    # joues, gorge, ventre, arrière des cuisses : prises au hasard sur le corps
    c = v[f].mean(1); aire = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1); N = unit(n[f].mean(1))
    for cond, nb, l in (((c[:, 1] > 1.3) & (c[:, 1] < 1.95) & (c[:, 2] < .0), 110, .10), ((c[:, 1] > -.3) & (c[:, 1] < 1.3) & (c[:, 2] < -.42) & (N[:, 2] < -.35), 90, .10), ((c[:, 1] < -.25) & (c[:, 2] > -.5) & (N[:, 1] < -.3), 70, .08), ((c[:, 1] > .3) & (c[:, 1] < 1.5) & (c[:, 2] > .3) & (c[:, 2] < .8), 120, .085)):
        i = rng.choice(np.where(cond)[0], nb, p=aire[cond] / aire[cond].sum()); w = rng.dirichlet((1, 1, 1), nb); p = np.einsum("ij,ijk->ik", w, v[f[i]]); g = N[i].copy(); s = rng.choice([-1., 1.], nb); p[:, 0] *= s; g[:, 0] *= s
        d = unit(g * .28 + np.array([0, -1., -.45]) + rng.normal(0, .12, (nb, 3))); B.append((p, g, d, l * rng.uniform(.7, 1.2, nb), rng.uniform(.014, .022, nb)))
    t = rng.uniform(.6, 1, 34); q = np.array(QUEUE); p = np.stack([np.interp(t, np.linspace(0, 1, len(q)), q[:, k]) for k in range(3)], -1); a = rng.uniform(0, 2 * np.pi, 34); g = np.stack([np.cos(a), np.sin(a), a * 0], -1); B.append((p + g * .02, g, unit(g * .3 + np.array([0, 0, -1.])), rng.uniform(.10, .17, 34), rng.uniform(.012, .018, 34)))
    return [np.concatenate([b[k] for b in B]) for k in range(5)]

BANDE = .92   # au-dessus : soies, corne, ivoire, oeil ; dessous : pelage déplié

def sanglier(tris=5900, taille=1024, graine=5):
    from scipy.spatial import cKDTree
    d = os.path.join(BETES, "sanglier"); src = [os.path.join(d, x) for x in os.listdir(d) if x.endswith(".asset")][0]; m = ORIGINE or lire_maillage(src); rng = np.random.default_rng(graine)
    noms = [charger("sanglier")[1][o]["nom"] for o in charger("sanglier")[0][0][2]["os"]]; ech = [noms.index(x.replace("_L", "_#").replace("_R", "_L").replace("_#", "_R")) for x in noms]
    # ---- demi-pelage : corps, oreille, queue ; dépliés ensemble
    cv, cf, cn = demi_corps(tris // 2); ov, of, _ = oreille(); qv, qf, _ = demi_queue()
    v = np.concatenate([cv, ov, qv]); f = np.concatenate([cf, of + len(cv), qf + len(cv) + len(ov)]); n = np.concatenate([cn, normales(ov, of), normales(qv, qf)]); zone = np.r_[np.zeros(len(cf), int), np.full(len(of), 1), np.full(len(qf), 2)]
    q = np.where(v[:, 0] < 1e-6)[0]; n[q[q >= len(cv)], 0] = 0; n = unit(n)
    g = v[f].mean(1); gn = unit(n[f].mean(1)); grp = zone * 10; av = (zone == 0) & (g[:, 1] > .45) & (g[:, 2] < -.42) & (g[:, 1] < 1.25) & (g[:, 0] > .33); ar = (zone == 0) & (g[:, 1] < .2) & (g[:, 2] < -.40) & (g[:, 0] > .28); grp[av] = 1; grp[ar] = 2; grp[(zone == 0) & (g[:, 1] > 2.66)] = 3
    cy = np.where(g[:, 1] > .45, np.interp(g[:, 2], [s[0] for s in PATTE_AV][::-1], [s[2] for s in PATTE_AV][::-1]), np.interp(g[:, 2], [s[0] for s in PATTE_AR][::-1], [s[2] for s in PATTE_AR][::-1])); cx = np.where(g[:, 1] > .45, np.interp(g[:, 2], [s[0] for s in PATTE_AV][::-1], [s[1] for s in PATTE_AV][::-1]), np.interp(g[:, 2], [s[0] for s in PATTE_AR][::-1], [s[1] for s in PATTE_AR][::-1]))
    dev = unit(np.array([.45, .85, 0.])); cote = np.where(zone == 1, (gn @ dev) > 0, g[:, 1] > cy)
    def couture(a, b): return (grp[a] in (1, 2) and g[a, 0] < cx[a] and g[b, 0] < cx[b] and cote[a] != cote[b]) or (zone[a] == 1 and cote[a] != cote[b])
    uvc = deplier(v, f, grp, couture); uvc = uvc * [1, BANDE - .004]
    # ---- poids
    Rb = poids_proches(m, v); Rm = poids_proches(m, v * [-1, 1, 1]); R = (Rb + Rm[:, ech]) / 2; c = R[:len(cv)]; bord = cv[:, 0] < 1e-6
    for _ in range(4): c = adoucir(c, cf, 2); c[bord] = (c[bord] + c[bord][:, ech]) / 2
    R[:len(cv)] = c; R[bs] = (R[bs] + R[bs][:, ech]) / 2 if len(bs := np.where(v[:, 0] < 1e-6)[0]) else 0
    R[len(cv):len(cv) + len(ov)] = np.eye(len(noms))[noms.index("head")]; arbre = cKDTree(np.concatenate([cv, qv])); Rn = np.concatenate([c, R[len(cv) + len(ov):]])
    # ---- coins de triangles : position, normale, uv, poids ; moitié gauche en miroir
    S = [dict(p=v[f].reshape(-1, 3), n=n[f].reshape(-1, 3), u=uvc.reshape(-1, 2), R=R[f].reshape(-1, len(noms)))]
    CASE = {"sabot": (.60, .10), "defense": (.72, .06), "oeil": (.80, .075)}
    for nom, pv, pf, pu in pieces_dures():
        k = arbre.query(pv.mean(0) if nom != "defense" else pv[:9].mean(0))[1]; x, l = CASE[nom]; u = np.c_[x + pu[:, 0] * l, BANDE + .008 + pu[:, 1] * .064]; pn = normales(pv, pf); r = Rn[k]
        S.append(dict(p=pv[pf].reshape(-1, 3), n=pn[pf].reshape(-1, 3), u=u[pf].reshape(-1, 2), R=np.repeat(r[None], pf.size, 0)))
    P, N, U, Q = (np.concatenate([s[k] for s in S]) for k in "pnuR"); inv = np.arange(len(P)).reshape(-1, 3)[:, ::-1].ravel()
    P, N, U, Q = np.concatenate([P, (P * [-1, 1, 1])[inv]]), np.concatenate([N, (N * [-1, 1, 1])[inv]]), np.concatenate([U, U[inv]]), np.concatenate([Q, Q[:, ech][inv]])
    # ---- soies : fines pyramides, ombrées comme la peau sous elles
    bp, bg, bd, bl, bw = soies(rng, (cv, cf, cn)); a = unit(np.cross(bd, bg)); b = np.cross(a, bd); o = bp - bg * .02; k = arbre.query(bp * [1, 1, 1] if False else np.c_[abs(bp[:, 0]), bp[:, 1:]])[1]; r = Rn[k]; r = np.where((bp[:, 0] < 0)[:, None], r[:, ech], r)
    A = [o + a * bw[:, None], o - a * bw[:, None], o + b * bw[:, None] * 1.1]; t = o + bd * (bl + .02)[:, None] - bg * (bl * .12)[:, None]; col = rng.uniform(.012, .56, len(o)); bn = unit(bg + bd * .25); L = []
    for i, j in ((0, 1), (1, 2), (2, 0)):
        tri = np.stack([A[i], A[j], t], 1); c = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); s = (c * (tri.mean(1) - (o + t) / 2)).sum(1) < 0; tri[s] = tri[s][:, [1, 0, 2]]; e = unit(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]))
        u = np.stack([np.c_[col, col * 0 + BANDE + .008], np.c_[col + .006, col * 0 + BANDE + .008], np.c_[col + .003, col * 0 + .994]], 1); L.append((tri.reshape(-1, 3), np.repeat(unit(bn * .75 + e * .35), 3, 0), u.reshape(-1, 2), np.repeat(r, 3, 0)))
    P, N, U, Q = (np.concatenate([x] + [l[i] for l in L]) for i, x in enumerate((P, N, U, Q)))
    w, b = quatre(Q); i, F = souder(np.c_[P, N * .1, U, w, b]); P, N, U, w, b = P[i], N[i], U[i], w[i], b[i]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]; ar_ = np.linalg.norm(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]), axis=1); F = F[ar_ > 1e-9]
    ecrire_maillage(m, src, P, N, tangentes(P, N, U, F), U, F, w, b, U); print("sanglier : %d sommets, %d triangles" % (len(P), len(F)))
    peindre_sanglier(v, f, n, uvc, zone, taille, rng, d)

ORIGINE = None

def peindre_sanglier(v, f, n, uvc, zone, taille, rng, d):
    from PIL import Image
    H = W = taille; T, B = raster(uvc.reshape(-1, 2), np.arange(len(f) * 3).reshape(-1, 3), W, H); pris = T >= 0
    p = np.einsum("nk,nkj->nj", B[pris], v[f[T[pris]]]); nn = unit(np.einsum("nk,nkj->nj", B[pris], n[f[T[pris]]])); z = zone[T[pris]]; x, y, h = p.T; oreil = z == 1; queue = z == 2
    patte = pas(-.30, -.62, h) * (y < 1.3) * (z == 0); tete = pas(1.75, 2.05, y); dirp = np.stack([.10 * np.ones_like(x), -1 + 0 * x, -.38 * pas(.6, -.2, h) - .1], -1); dirp[:, 2] *= 1 - .6 * pas(1.6, 2.3, y); dirp = mel(unit(dirp), np.array([0, -.12, -1.]), np.maximum(patte, queue)); dirp = mel(dirp, unit(np.array([.35, -.2, .9])), oreil * 1.); dirp = unit(dirp + .55 * (np.stack([fbm(p * 5 + k * 9, 2) for k in range(3)], -1) - .5)); dirp = unit(dirp - nn * (dirp * nn).sum(1, keepdims=True))
    fin = meches(p, dirp, 165, .060); moy = meches(p + 3.1, dirp, 85, .085); gros = meches(p + 7.7, dirp, 30, .12); tache = fbm(p * 2.6, 4); poil = np.clip(.46 * fin + .36 * moy + .18 * gros, 0, 1); poil = np.clip((poil - .5) * 1.7 + .5, 0, 1)
    ras = np.clip(pas(2.15, 2.6, y) + .6 * patte * pas(-.75, -1.0, h), 0, 1)   # poil court : boutoir, bas des pattes
    ao = np.ones(len(p)); s = z == 0
    for e in (.03, .07, .14, .26): ao[s] -= .30 * np.clip(1 - corps_sdf(p[s] + nn[s] * e) / e, 0, 1)
    ao = np.clip(ao, .25, 1)
    fonce, brun, bout, gris = lin("1f1813"), lin("4b3b2c"), lin("85745f"), lin("77716b")
    c = mel(np.tile(fonce, (len(p), 1)), brun, pas(.18, .72, poil)); clair = np.clip(.30 + .9 * (tache - .42) + .25 * pas(.75, -.3, h), 0, 1); c = mel(c, mel(np.tile(bout, (len(p), 1)), gris, pas(.4, .62, fbm(p * 1.7 + 40, 3))), pas(.60, .95, poil) * clair)
    c *= (.78 + .5 * tache)[:, None]; dos = pas(.16, .02, x) * pas(.3, .6, h) * (y < 1.9); c = mel(c, fonce * .8, .55 * dos * (z == 0)); c = mel(c, fonce * .75, .62 * patte * pas(.2, .8, poil + .3)); c = mel(c, fonce, .45 * oreil + .35 * queue)
    joue = np.exp(-(((y - 1.88) / .20) ** 2 + ((h + .22) / .15) ** 2)) * (x > .1); c = mel(c, lin("8f7f6b") * (.55 + .6 * poil)[:, None], .55 * joue); mus = pas(2.12, 2.5, y); c = mel(c, lin("3f342c") * (.7 + .5 * poil)[:, None], .7 * mus)
    # boutoir et bouche : peau nue ; intérieur de l'oreille ; tour de l'oeil ; narines
    peau_ = pas(2.655, 2.685, y) * (h > -.40); grain = fbm(p * 60, 3); c = mel(c, lin("5a4640") * (.7 + .6 * grain)[:, None], peau_); nar = np.exp(-(((x - .05) / .024) ** 2 + ((h + .222) / .033) ** 2) ** 2) * (y > 2.62); c = mel(c, lin("120c0a"), nar)
    bou = np.exp(-((h - np.interp(y, (1.9, 2.1, 2.5), (-.36, -.385, -.395))) / .014) ** 2) * pas(2.02, 2.12, y) * (y < 2.6); c = mel(c, lin("17100d"), .85 * bou); oe = np.exp(-((np.linalg.norm(p - np.array([.24, 2.035, .165]), axis=1) / .066) ** 2)); c = mel(c, lin("140f0c"), np.clip(1.25 * oe, 0, .9)); dedans = oreil * pas(.15, .6, nn @ unit(np.array([.45, .85, 0.]))); c = mel(c, lin("56443a") * (.55 + .7 * poil)[:, None], .7 * dedans)
    # boue séchée : bas des pattes, ventre, éclaboussures sur les flancs, bouts des soies collés
    sol = pas(-.55, -1.15, h + .5 * (fbm(p * 7, 4) - .5)); flanc = pas(.56, .68, fbm(p * 3.3 + 9, 5)) * pas(.25, -.35, h) * .75; boue = np.clip((sol * .8 + flanc) * (z == 0) * (.55 + .6 * moy) * (1 - peau_), 0, .85); c = mel(c, lin("6d5b46") * (.55 + .7 * fbm(p * 30, 3))[:, None], boue)
    c *= (.35 + .65 * ao)[:, None]; haut = (.0040 * moy + .0022 * fin + .0060 * gros) * (1 - .65 * ras) * (1 - .8 * peau_) * (1 - .45 * boue) + .0022 * grain * peau_ + .002 * boue * fbm(p * 45, 2) + .004 * bou * -1
    I = np.zeros((H, W, 3)); I[pris] = c; Z = np.zeros((H, W)); Z[pris] = haut; Pp = np.zeros((H, W, 3)); Pp[pris] = p; Pp = boucher(Pp, pris); Z = boucher(Z, pris); I = boucher(I, pris); Nn = relief(Z, Pp, pris, .85)
    # ---- bande du haut : soies, corne, ivoire, oeil
    b0 = int(round((1 - BANDE) * H)); X, Y = np.meshgrid((np.arange(W) + .5) / W, 1 - (np.arange(b0) + .5) / H); t = np.clip((Y - BANDE - .008) / (.994 - BANDE - .008), 0, 1); col = rng.random((W // 4 + 1, 3)).repeat(4, 0)[:W]; k = col[None, :, 0].repeat(b0, 0)
    s = mel(np.tile(lin("17110d"), (b0, W, 1)), lin("43352a"), pas(.0, .75, t) * (.4 + .6 * k)); s = mel(s, mel(np.tile(lin("8f7a60"), (b0, W, 1)), lin("6f6963"), k), pas(.62, 1, t) * (col[None, :, 1] > .45) * .8); E = np.zeros((b0, W)); q = np.stack([X * 40, Y * 40, X * 0], -1)
    def case(x0, l): return (X > x0 - .012) & (X < x0 + l + .012)
    w_ = np.clip((Y - BANDE - .008) / .064, 0, 1); a = case(.60, .10); s[a] = (mel(np.tile(lin("15110e"), (b0, W, 1)), lin("3b3129"), pas(.35, .7, fbm(q * [.6, 6, 1], 4))) * (1.15 - .5 * w_)[..., None])[a]
    a = case(.72, .06); s[a] = (mel(mel(np.tile(lin("8f7a55"), (b0, W, 1)), lin("cfc3a4"), pas(.15, .6, w_)), lin("5d4a31"), .6 * pas(.5, .75, fbm(q * [5, 1, 1], 4)) * (1 - w_)))[a]
    a = case(.80, .075); r = np.hypot((X - .80) / .075 - .5, w_ - .5) * 2; s[a] = mel(mel(mel(np.tile(lin("1e110a"), (b0, W, 1)), lin("3c2413"), pas(.48, .3, r) * fbm(q * 9, 2)), lin("060404"), pas(.27, .22, r)), lin("0d0807"), pas(.50, .62, r))[a]
    I[:b0] = s; Nn[:b0] = (0, 0, 1); Image.fromarray((srgb(I) * 255 + .5).astype(np.uint8)).save(os.path.join(d, "sanglier_boar_diff.png"), optimize=True); Image.fromarray(((Nn * .5 + .5) * 255 + .5).astype(np.uint8)).save(os.path.join(d, "sanglier_material_normal.png"), optimize=True)

# ================================================================ mouvements manquants du sanglier
# Le modèle d'origine n'avait ni course ni repos (« default » est vide : l'animal restait figé en plein pas).
def ecrire_anim(modele, dst, nom, T, poses_):
    """poses_ : {chemin: (positions, quaternions)} aux instants T (boucle fermée) ; même écriture que les autres clips"""
    x = open(modele).read(); T = np.asarray(T, float); dt = T[1] - T[0]
    def pente(V): V = np.asarray(V); d = (np.roll(V[:-1], -1, 0) - np.roll(V[:-1], 1, 0)) / (2 * dt); return np.r_[d, d[:1]]
    def bloc(V, cles, path):
        fixe = np.ptp(np.asarray(V), 0).max() < 1e-6; S, tt = pente(V), T   # os immobile : deux clés suffisent
        if fixe: V, S, tt = np.asarray(V)[[0, -1]], S[[0, -1]] * 0, T[[0, -1]]
        f = lambda a: "{" + ", ".join("%s: %.7g" % (k, c) for k, c in zip(cles, a)) + "}"; u = "{" + ", ".join("%s: 0.33333334" % k for k in cles) + "}"
        return "  - curve:\n      serializedVersion: 2\n      m_Curve:\n" + "".join("      - serializedVersion: 3\n        time: %.7g\n        value: %s\n        inSlope: %s\n        outSlope: %s\n        tangentMode: 0\n        weightedMode: 0\n        inWeight: %s\n        outWeight: %s\n" % (a, f(b), f(c), f(c), u, u) for a, b, c in zip(tt, V, S)) + "      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n    path: %s\n" % path
    rot = "".join(bloc(q, "xyzw", c) for c, (p, q) in poses_.items()); pos = "".join(bloc(p, "xyz", c) for c, (p, q) in poses_.items())
    a, b, c, d = (x.index(k) for k in ("  m_RotationCurves:", "  m_CompressedRotationCurves:", "  m_PositionCurves:", "  m_ScaleCurves:")); e = x.index("  m_FloatCurves:")
    x = x[:a] + "  m_RotationCurves:\n" + rot + x[b:c] + "  m_PositionCurves:\n" + pos + "  m_ScaleCurves: []\n" + x[e:]; open(dst, "w").write(re.sub(r"m_Name: .*", "m_Name: " + nom, x, count=1))

def mouvements_sanglier():
    from scipy.spatial.transform import Rotation as Ro
    d = os.path.join(BETES, "sanglier"); (L,), tr, A = charger("sanglier"); m, r = L[1], L[2]; ch = chemins(tr); id_ = {c: i for i, c in ch.items() if c}; nom = {tr[i]["nom"]: i for i in tr}; marche, D = A["walk"], duree(A["walk"]); att = A["attack"]
    def locales(anim, t): return {c: (np.array(_courbe(anim[c]["p"], t)), np.array(_courbe(anim[c]["q"], t))) if c in anim else (np.array(tr[id_[c]]["p"]), np.array(tr[id_[c]]["q"])) for c in id_ if tr[id_[c]]["nom"] != "boar_mesh.000"}
    def monde(X):
        a = {c: {"p": (np.zeros(1), [p], None, None), "q": (np.zeros(1), [q], None, None)} for c, (p, q) in X.items()}; return poses(tr, a, 0.)
    def tourner(X, os_, degres, axe=(1, 0, 0)):
        """rotation autour de l'os, dans les axes de l'animal (x > 0 : lève le nez, l'avant étant vers -z)"""
        W = monde(X); i = nom[os_]; P = W[tr[i]["pere"]][:3, :3]; P = P / np.linalg.norm(P, axis=0); c = ch[i]; p, q = X[c]
        X[c] = (p, (Ro.from_matrix(P.T) * Ro.from_rotvec(np.radians(degres) * np.array(axe, float)) * Ro.from_matrix(P) * Ro.from_quat(q)).as_quat())
    def boucle(F, T):
        ref = {}; R = {}
        for X in F:
            for c, (p, q) in X.items():
                q = q / np.linalg.norm(q); q = -q if c in ref and ref[c] @ q < 0 else q; ref[c] = q; R.setdefault(c, ([], []))[0].append(p); R[c][1].append(q)
        return {c: (np.array(p), np.array(q)) for c, (p, q) in R.items()}
    modele = os.path.join(d, "boar_armature|walk.anim"); bas0 = peau(m, r, poses(tr))[0][:, 1].min()
    # ---- repos : 12 s, la tête balance, renifle, puis fouille le sol
    T = np.linspace(0, 12, 49); F = []
    for t in T:
        X = locales(att, 0.); s = lambda n, k=0.: math.sin(2 * math.pi * (t / 12 * n + k)); fouille = float(pas(5, 6.6, t) * (1 - pas(9.4, 11, t)))
        tourner(X, "body.002", 1.0 * s(4) - 13 * fouille); tourner(X, "head", 2.0 * s(3, .1) - 5 * fouille + 2.2 * fouille * s(12)); tourner(X, "head", 5 * s(1, .2) * (1 - fouille) + 2.5 * fouille * s(4), (0, 1, 0)); tourner(X, "tail.001", 9 * s(6) * (.5 + .5 * s(1)), (0, 0, 1)); tourner(X, "tail.002", 12 * s(6, .12) * (.5 + .5 * s(1)), (0, 0, 1)); F.append(X)
    F[-1] = {c: (p.copy(), q.copy()) for c, (p, q) in F[0].items()}; ecrire_anim(modele, os.path.join(d, "boar_armature|default.anim"), "boar_armature|default", T, boucle(F, T))
    # ---- course : les pattes de la marche, foulée élargie, déphasées en galop, appui raccourci ; dos qui se plie
    N = 20; T = np.linspace(0, .52, N + 1); moy = {c: Ro.from_quat(np.array([locales(marche, D * k / 24)[c][1] for k in range(24)])).mean() for c in locales(marche, 0)}; F = []
    # instant du cycle de marche où chaque patte se pose, et instant du galop où elle doit se poser
    pattes = {"body.001_L": (.0, .50), "body.001_R": (.5, .62), "body_L": (.5, .0), "body_R": (.0, .10)}
    for k in range(N + 1):
        g = (k % N) / N; X = locales(marche, 0.)
        for c in X:
            n = ch[id_[c]].split("/")[-1]
            if n in ("ROOT", "boar_armature") or n.endswith(".004"): continue
            pp = next((v for a, v in pattes.items() if a in c.split("/")), None)
            if pp: h = (g - pp[1]) % 1; h = h / .36 * .5 if h < .36 else .5 + (h - .36) / .64 * .5; ph, amp = (pp[0] + h) % 1, (1.75 if "body.001_" in c else 1.55)
            else: ph, amp = g, (.0 if n.startswith("tail") else .4)
            p, q = locales(marche, D * ph)[c]; e = moy[c].inv() * Ro.from_quat(q); X[c] = (locales(marche, 0.)[c][0] if not pp else p, (moy[c] * Ro.from_rotvec(e.as_rotvec() * amp)).as_quat())
        s = lambda k_: math.sin(2 * math.pi * (g + k_))
        tourner(X, "Hips", 5.5 * s(.30)); tourner(X, "body.001", -5 * s(.12)); tourner(X, "body.002", 9 + 4 * s(-.2)); tourner(X, "head", -4 + 3 * s(-.25)); tourner(X, "tail.001", 38 + 8 * s(.1)); F.append(X)
    bas = np.array([peau(m, r, monde(X))[0][:, 1].min() for X in F]); saut = np.array([.05 * max(0, math.sin(2 * math.pi * (2 * k / N - .22))) for k in range(N + 1)]); dy = bas0 - bas + saut
    dy = np.r_[(np.roll(dy[:-1], 1) + 2 * dy[:-1] + np.roll(dy[:-1], -1)) / 4, 0]; dy[-1] = dy[0]; c = ch[nom["boar_armature"]]
    for X, y in zip(F, dy): X[c] = (X[c][0] + [0, y, 0], X[c][1])
    ecrire_anim(modele, os.path.join(d, "boar_armature|run.anim"), "boar_armature|run", T, boucle(F, T))
    # le nouveau clip rejoint la liste du prefab
    g = "c1e07a5b3d9f4826a7705e2f9b61d834"; q = os.path.join(d, "boar_armature|run.anim.meta")
    if not os.path.exists(q): open(q, "w").write(re.sub(r"guid: \w+", "guid: " + g, open(modele + ".meta").read()))
    q = os.path.join(d, "sanglier.prefab"); x = open(q).read(); u = "  - {fileID: 7400000, guid: ca9d6f8b80c0209438312ccb3465516b, type: 2}\n"
    if g not in x: assert x.count(u) == 1; open(q, "w").write(x.replace(u, u + u.replace("ca9d6f8b80c0209438312ccb3465516b", g)))

# ================================================================ le loup
# Mèches d'origine : l'opacité était inversée (les poils percés, le fond plein) et la couleur suivait le plan
# de la peau alors que les cartes sont dépliées en bandes de poils : chaque carte montrait tout l'écorché.
def depuis_git(chemin):
    import subprocess
    return subprocess.run(["git", "-C", ICI, "show", "b5553cea:" + chemin], capture_output=True, check=True).stdout

def peau_loup(d, c):
    """peau d'origine gardée ; blancs brûlés ramenés à un poil crème sale, mèches fines dans le sens du pelage, bas des pattes terreux"""
    import io; from PIL import Image
    a = np.array(Image.open(io.BytesIO(depuis_git("Assets/Resources/Animals/loup/loup_body_diff.png"))).convert("RGB")) / 255.; a = np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4); H, W = a.shape[:2]
    T, B = raster(c["uv"].astype(float), c["f"], W, H); pris = T >= 0; f = c["f"][T[pris]]; p = np.einsum("nk,nkj->nj", B[pris], c["v"][f].astype(float)); n = unit(np.einsum("nk,nkj->nj", B[pris], c["n"][f].astype(float))); x, y, z = p.T   # ici : haut = -y, avant = -z
    dirp = unit(mel(np.tile([0, .35, 1.], (len(p), 1)), np.array([0, 1., .15]), pas(-.20, -.14, y) * (z < .30))); dirp = unit(dirp - n * (dirp * n).sum(1, keepdims=True)); m = .55 * meches(p, dirp, 330, .022) + .45 * meches(p + 2.2, dirp, 170, .035)
    C = a[pris]; l = C @ [.2126, .7152, .0722]; rouge = C[:, 0] > 2.2 * C[:, 1]; k = np.where(l > .30, (.30 + .26 * (1 - np.exp(-(l - .30) / .26))) / np.maximum(l, 1e-6), 1); blanc = pas(.25, .6, l); C = C * k[:, None] * mel(np.ones((len(p), 3)), np.array([1.0, .93, .82]), blanc)
    C *= (1 + ((m - .5) * (.55 + .35 * blanc)) * ~rouge)[:, None]; s = pas(-.10, -.01, y + .03 * (fbm(p * 40, 3) - .5)) * ~rouge; C = mel(C, lin("5e4f3e") * (.6 + .8 * m)[:, None], .55 * s); C *= (.86 + .28 * fbm(p * 14, 3))[:, None]
    b = a.copy(); b[pris] = np.clip(C, 0, 1); im = Image.fromarray((srgb(boucher(b, pris)) * 255 + .5).astype(np.uint8)); im.putalpha(255); im.save(os.path.join(d, "loup_body_diff.png"), optimize=True)

def loup():
    import io, tempfile, bpy; from PIL import Image; from mathutils.bvhtree import BVHTree; from mathutils import Vector; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; from scipy.ndimage import gaussian_filter, map_coordinates
    d = os.path.join(BETES, "loup"); D = "Assets/Resources/Animals/loup/"; h = tempfile.NamedTemporaryFile(suffix=".asset", delete=False); h.write(depuis_git(D + "Wolf_obj_body_0.asset")); h.close(); m = lire_maillage(h.name); os.remove(h.name); c = lire_maillage(os.path.join(d, "Wolf_obj_body.004_0.asset"))
    peau_loup(d, c); anc = np.array(Image.open(io.BytesIO(depuis_git(D + "loup_fur_diff.png"))).convert("RGBA")) / 255.; opa = 1 - anc[..., 3]; peau_ = np.array(Image.open(os.path.join(d, "loup_body_diff.png")).convert("RGB")) / 255.; lum = lambda a: np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
    v, f, uv = m["v"].astype(float), m["f"], m["uv"].astype(float); _, inv = np.unique(v.round(5), axis=0, return_inverse=True); inv = inv.ravel(); e = inv[f]; n = inv.max() + 1; _, l = connected_components(coo_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 2]])), (n, n)), False); l = l[inv]
    # une case par carte ; deux cartes en miroir partagent la même
    cartes = []
    for k in np.unique(l):
        s = l == k; q = (v[s].mean(0) * [-1, 1, 1]); j = next((x for x in cartes if np.linalg.norm(x[1] - q) < .004 and x[3] == s.sum()), None)
        if j is not None and abs(q[0]) > .01: j[0].append(k)
        else: cartes.append([[k], v[s].mean(0), uv[s].min(0), s.sum(), uv[s].max(0)])
    W, H = 1024, 512; cartes.sort(key=lambda x: -(x[4][0] - x[2][0])); rangs = [[], [], []]; larg = lambda x: x[4][0] - x[2][0]
    for x in cartes: min(rangs, key=lambda r: sum(map(larg, r))).append(x)
    U = np.zeros_like(uv); case = np.full(len(v), -1); boites = []
    for r, R in enumerate(rangs):
        g = 6 / W; ech = (1 - g * (len(R) + 1)) / sum(map(larg, R)); x0 = g
        for x in R:
            b, a = x[2], x[4]; w = larg(x) * ech; y0, y1 = r / 3 + 5 / H, (r + 1) / 3 - 5 / H
            for k in x[0]: s = l == k; U[s] = np.c_[x0 + (uv[s, 0] - b[0]) * ech, y0 + (uv[s, 1] - b[1]) / (a[1] - b[1]) * (y1 - y0)]
            boites.append((x0, x0 + w, y0, y1, b, a, ech)); x0 += w + g
    # peinture : couleur de la peau juste dessous, mèches de la carte d'opacité redressée
    garde = np.isin(l, [x[0][0] for x in cartes]); T, B = raster(U, f[garde[f].all(1)], W, H); F = f[garde[f].all(1)]; pris = T >= 0; p = np.einsum("nk,nkj->nj", B[pris], v[F[T[pris]]]); q = np.einsum("nk,nkj->nj", B[pris], uv[F[T[pris]]])
    arbre = BVHTree.FromPolygons([tuple(x) for x in c["v"].tolist()], c["f"].tolist()); hp, wp = peau_.shape[:2]; flou = np.stack([gaussian_filter(lum(peau_[..., k]), 2) for k in range(3)], -1)
    def dessous(p):
        C = np.zeros((len(p), 3)); N = np.zeros((len(p), 3)); L = np.zeros(len(p))
        for i, x in enumerate(p):
            o, nn, k, L[i] = arbre.find_nearest(Vector(x)); t = c["f"][k]; a, b_, c_ = c["v"][t].astype(float); s, *_ = np.linalg.lstsq(np.stack([b_ - a, c_ - a], 1), np.array(o) - a, rcond=None); w = np.clip([1 - s.sum(), *s], 0, 1); w /= w.sum(); z = w @ c["uv"][t]; C[i] = flou[int(np.clip((1 - z[1]) * hp, 0, hp - 1)), int(np.clip(z[0] * wp, 0, wp - 1))]; N[i] = w @ c["n"][t]
        return C, unit(N), L
    C, _, _ = dessous(p); A = map_coordinates(opa, [np.clip((1 - q[:, 1]) * hp, 0, hp - 1), (q[:, 0] % 1) * wp], order=1, mode="wrap"); rng = np.random.default_rng(3); fil = np.zeros((H, W)); br = gaussian_filter(rng.random((H, W)), (9, .55)); br = (br - br.mean()) / br.std(); gr = gaussian_filter(rng.random((H, W)), (22, 2.2)); gr = (gr - gr.mean()) / gr.std()
    k = np.clip(1 + .20 * br[pris] + .16 * gr[pris], .45, 1.7); C = C * k[:, None] * (.62 + .48 * pas(1., .45, q[:, 1]))[:, None]; I = np.zeros((H, W, 3)); I[pris] = C; I = boucher(I, pris); al = np.zeros((H, W)); al[pris] = np.clip(A * (1 + .22 * br[pris]), 0, 1)
    Image.fromarray((np.dstack([srgb(I), al]) * 255 + .5).astype(np.uint8), "RGBA").save(os.path.join(d, "loup_fur_diff.png"), optimize=True)
    _, Np, dist = dessous(v); s = np.where((Np * m["n"]).sum(1) < 0, -1, 1); N = unit(Np * .75 + m["n"] * s[:, None] * .35); print("racine/pointe : distance à la peau", dist[uv[:, 1] > .85].mean(), dist[uv[:, 1] < .2].mean())
    f2 = f.copy(); g = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); r = (g * N[f].sum(1)).sum(1) < 0; print("cartes vues de dos", r.mean()); f2[r] = f2[r][:, ::-1]
    ecrire_maillage(m, os.path.join(d, "Wolf_obj_body_0.asset"), v, N, tangentes(v, N, U, f2), U, f2, m["w"], m["b"], U)

if __name__ == "__main__" and len(sys.argv) > 1:
    if sys.argv[1] == "sanglier":
        import subprocess, tempfile   # os et poids viennent toujours du maillage d'origine, gardé dans l'historique
        t = subprocess.run(["git", "-C", ICI, "show", "b5553cea:Assets/Resources/Animals/sanglier/boar_mesh.000.asset"], capture_output=True, check=True).stdout
        with tempfile.NamedTemporaryFile(suffix=".asset", delete=False) as h: h.write(t)
        ORIGINE = lire_maillage(h.name); os.remove(h.name); sanglier()
    if sys.argv[1] == "mouvements": mouvements_sanglier()
    if sys.argv[1] == "loup": loup()

"""Importe des modèles Poly Haven (CC0) dans Resources/Props : matières réunies en une planche, niveau allégé pour le lointain.
importer_ph.py <liste.json> <Resources/Props> <cache>
liste : [{"id": source, "nom": nom dans le jeu, "tris": max du niveau 0, "tex": taille, "morceaux": {"suffixe": "début du nom d'objet"} facultatif, "voir": true pour seulement lister}]"""
import sys, os, json, urllib.request, math, re, uuid
import bpy, numpy as np
from mathutils import Matrix, Vector
from PIL import Image
liste, P, C = json.load(open(sys.argv[-3])), sys.argv[-2], sys.argv[-1]

def get(u):
    return urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "asset-fetch/1.0"}), timeout=120).read()

def telecharge(i, res):
    d = f"{C}/{i}_{res}"; j = f"{d}/m.gltf"
    if not os.path.exists(j + ".ok"):
        os.makedirs(d, exist_ok=True)
        e = json.loads(get("https://api.polyhaven.com/files/" + i))["gltf"]; g = (e.get(res) or e[sorted(e)[0]])["gltf"]
        open(j, "wb").write(get(g["url"]))
        for r, v in g["include"].items():
            os.makedirs(os.path.dirname(f"{d}/{r}"), exist_ok=True); open(f"{d}/{r}", "wb").write(get(v["url"]))
        # découpe (feuilles, grillages) : carte à part, absente du glTF en JPG
        for k, v in json.loads(get("https://api.polyhaven.com/files/" + i)).items():
            if k.lower().endswith("alpha") and res in v:
                f = v[res].get("png") or v[res]["jpg"]; n = k[:-6] if len(k) > 5 else ""; open(f"{d}/alpha_{n}.png", "wb").write(get(f["url"]))
        open(j + ".ok", "w").close()
    return j

def pixels(n, taille, couleur):
    """image branchée sur une prise, ou couleur unie"""
    if n is None: return np.ones((taille, taille, 4), "f4") * np.array(couleur, "f4")
    p = bpy.path.abspath(n.filepath); im = Image.open(p)
    if im.mode.startswith("I"): im = Image.fromarray((np.asarray(im).astype("f4") / 257).astype("u1"))
    return np.asarray(im.convert("RGBA").resize((taille, taille), Image.LANCZOS)).astype("f4") / 255

def source(prise):
    """remonte jusqu'à l'image ; renvoie (image, canal)"""
    if not prise or not prise.is_linked: return None, None
    l = prise.links[0]; n = l.from_node; can = l.from_socket.name
    for _ in range(6):
        if n.type == "TEX_IMAGE": return n.image, can
        s = [x for x in n.inputs if x.is_linked]
        if not s: return None, None
        c = [x for x in s if x.name in ("Color", "Color1", "A", "Image")] or s
        can = c[0].links[0].from_socket.name if n.type != "SEPARATE_COLOR" else can; n = c[0].links[0].from_node
    return None, None

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

META_FBX = None
for L in liste:
    i, nom = L["id"], L.get("nom", L["id"])
    try:
        j = telecharge(i, L.get("res", "1k"))
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=j)
        obs = [o for o in bpy.data.objects if o.type == "MESH"]
        if L.get("voir"):
            print("VOIR", i, [(o.name, tris(o), [round(x, 2) for x in o.dimensions], len(o.data.materials)) for o in obs]); continue
        for o in obs:
            if o.data.shape_keys: o.shape_key_clear()
            m = o.matrix_world.copy(); o.parent = None; o.data = o.data.copy(); o.data.transform(m); o.matrix_world = Matrix.Identity(4)
        garde = L.get("morceaux")
        groupes = {"": obs} if not garde else {k: [o for o in obs if re.match(v, o.name)] for k, v in garde.items()}
        utiles = [o for g in groupes.values() for o in g]
        mats = []
        for o in utiles:
            for m in o.data.materials:
                if m and m not in mats: mats.append(m)
        n = max(1, len(mats)); cols = math.ceil(math.sqrt(n)); T = L.get("tex", 1024); c = max(256, T // cols); H = math.ceil(n / cols)
        D = np.zeros((c * H, c * cols, 4), "f4"); N = np.zeros_like(D); M = np.zeros_like(D); alpha = False
        for k, m in enumerate(mats):
            b = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None); y, x = k // cols, k % cols; z = (slice(y * c, y * c + c), slice(x * c, x * c + c))
            im, _ = source(b.inputs["Base Color"]); D[z] = pixels(im, c, tuple(b.inputs["Base Color"].default_value))
            ia, _ = source(b.inputs["Alpha"])
            fa = [x for x in os.listdir(os.path.dirname(j)) if x.startswith("alpha_") and (x == "alpha_.png" or m.name.split(".")[0].endswith(x[6:-4]))]
            if fa:
                a = Image.open(os.path.dirname(j) + "/" + fa[0]); a = np.asarray(a).astype("f4"); a = a[..., 0] if a.ndim == 3 else a; a /= max(a.max(), 1)
                D[z][..., 3] = np.asarray(Image.fromarray((a * 255).astype("u1")).resize((c, c), Image.LANCZOS)) / 255; ia = 1; alpha |= bool((D[z][..., 3] < .5).mean() > .02)
            if ia is None: D[z][..., 3] = 1
            else: alpha |= bool((D[z][..., 3] < .5).mean() > .02)
            nn = b.inputs["Normal"]; im, _ = source(nn); N[z] = pixels(im, c, (.5, .5, 1, 1))
            im, _ = source(b.inputs["Roughness"]); arm = pixels(im, c, (1, b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value, 1))
            M[z] = np.stack([arm[..., 2], arm[..., 0], np.zeros((c, c)), 1 - arm[..., 1]], 2)
        d = f"{P}/{nom}"; os.makedirs(d, exist_ok=True); s = lambda a: (a.clip(0, 1) * 255 + .5).astype("u1")
        if alpha: Image.fromarray(s(D)).save(f"{d}/{nom}_diff_decoupe_hd.png")
        else: Image.fromarray(s(D[..., :3])).save(f"{d}/{nom}_diff_hd.jpg", quality=90)
        Image.fromarray(s(N[..., :3])).save(f"{d}/{nom}_nor_gl_hd.jpg", quality=92); Image.fromarray(s(M)).save(f"{d}/{nom}_vrai_mask_hd.png")
        for suf, g in groupes.items():
            if not g: print("VIDE", i, suf); continue
            f = nom + ("__" + suf if suf else "")
            for o in g:
                uv = o.data.uv_layers.active
                if n > 1 and uv:
                    a = np.empty(len(uv.data) * 2, "f4"); uv.data.foreach_get("uv", a); a = a.reshape(-1, 2); mi = np.empty(len(o.data.polygons), "i4"); o.data.polygons.foreach_get("material_index", mi)
                    lt = np.empty(len(o.data.polygons), "i4"); o.data.polygons.foreach_get("loop_total", lt); q = np.repeat(mi, lt); idx = np.array([mats.index(m) if m in mats else 0 for m in o.data.materials] or [0])[q]
                    a = a - np.floor(a); a = a * .994 + .003
                    a[:, 0] = (idx % cols + a[:, 0]) / cols; a[:, 1] = 1 - (idx // cols + 1 - a[:, 1]) / H; uv.data.foreach_set("uv", a.ravel())
            bpy.ops.object.select_all(action="DESELECT")
            for o in g: o.select_set(True)
            bpy.context.view_layer.objects.active = g[0]
            if len(g) > 1: bpy.ops.object.join()
            o = bpy.context.view_layer.objects.active; o.data.materials.clear()
            o.data.transform(Matrix.Rotation(math.radians(L.get("tourne", 0)), 4, "Z"))
            co = np.array([v.co for v in o.data.vertices])
            if "pivot" in L: o.data.transform(Matrix.Translation(Vector((-L["pivot"][0], -L["pivot"][1], -co[:, 2].min()))))
            else: o.data.transform(Matrix.Translation(Vector((-(co[:, 0].min() + co[:, 0].max()) / 2, -(co[:, 1].min() + co[:, 1].max()) / 2, -co[:, 2].min()))))
            t0 = tris(o); X = L.get("tris", 12000); o.name = f + "_LOD0"
            def reduire(o, r):
                m = o.modifiers.new("d", "DECIMATE"); m.ratio = r; m.use_collapse_triangulate = True
                bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="d")
            if t0 > X: reduire(o, X / t0)
            niv = [o]
            for l, r in ((1, .3), (2, .1)):
                if tris(o) * r < 60: break
                e = o.copy(); e.data = o.data.copy(); bpy.context.collection.objects.link(e); e.name = f"{f}_LOD{l}"; reduire(e, r); niv.append(e)
            bpy.ops.object.select_all(action="DESELECT")
            for e in niv: e.select_set(True)
            bpy.ops.export_scene.fbx(filepath=f"{d}/{f}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_anim=False, use_tspace=False, mesh_smooth_type="FACE")
            for e in niv: bpy.data.objects.remove(e)
            print("OK", f, t0, "->", X if t0 > X else t0, "dims", [round(float(x), 2) for x in np.ptp(co, 0)], "matières", n, "découpe" if alpha else "", flush=True)
    except Exception as e:
        import traceback; print("RATE", i, repr(e)); traceback.print_exc()

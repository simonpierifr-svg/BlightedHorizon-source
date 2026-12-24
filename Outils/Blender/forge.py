"""La forge : modèles faits à la main dans Blender (géométrie biseautée + matières calculées), textures cuites par Cycles.
Écrit le format des modèles scannés du jeu : <nom>.fbx (3 niveaux), _diff_hd.jpg, _nor_gl_hd.jpg, _vrai_mask_hd.png (métal, ombre, -, lissé).
Unités : mètres. Avant de l'objet vers -Y. Utilisé par modeles_forge.py"""
import bpy, bmesh, math, os, random
import numpy as np
from mathutils import Vector, Matrix, Euler, noise
from PIL import Image, ImageDraw, ImageFont

GRAS = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
for f in ("/usr/share/fonts/truetype/liberation/LiberationSansNarrow-Bold.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"):
    if os.path.exists(f): GRAS = f; break

PIECES = []
MATS = {}

def neuf():
    bpy.ops.wm.read_factory_settings(use_empty=True); PIECES.clear(); MATS.clear()
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.use_denoising = False; s.render.bake.margin = 8

# ================================================================ matières
def _lin(c):
    if isinstance(c, str): c = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c[:3]] + [1]

class M:
    """matière : couleur, variations, usure des arêtes (dévoile une autre matière), crasse dans les creux, relief fin"""
    def __init__(s, nom, col, metal=0., rug=.6, col2=None, ech=30., var=.35, usure=0., sous=("8d8a84", 1., .38), rayon=.004, sale=.5, crasse="1d1812", poussiere=0.,
                 rouille=0., relief=.15, ech_relief=250., motif=None, image=None, grain=(1, 1, 1), rayures=0.):
        s.__dict__.update(locals()); m = s.m = bpy.data.materials.new(nom); MATS[nom] = s; m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); s.nt = nt
        N, L = s.n, s.l
        s.co = N("ShaderNodeTexCoord").outputs["Object"]
        if grain != (1, 1, 1):
            mp = N("ShaderNodeMapping"); mp.inputs["Scale"].default_value = grain; L(s.co, mp.inputs[0]); co = mp.outputs[0]
        else: co = s.co
        # couleur de base et grandes variations
        n1 = s.bruit(co, ech, 8, .6); c2 = col2 or tuple(x * .62 for x in ([int(col[i:i + 2], 16) / 255 for i in (0, 2, 4)] if isinstance(col, str) else col))
        k = s.rampe(n1, .5 - .35 * (1 - var) - .02, .5 + .35 * (1 - var) + .02); c = s.mix(s.math("MULTIPLY", k, min(1, var * 2)), _lin(col), _lin(c2)); r = s.math("ADD", rug, s.math("MULTIPLY", s.math("SUBTRACT", n1, .5), .3)); me = metal
        h = s.math("MULTIPLY", s.bruit(co, ech_relief, 4, .6), relief)
        if image is not None:
            t = N("ShaderNodeTexImage"); t.image = image; uv = N("ShaderNodeUVMap"); uv.uv_map = "img"; L(uv.outputs[0], t.inputs[0]); c = s.mix(s.math("MULTIPLY", k, var), t.outputs[0], s.mul(t.outputs[0], .72))
        if motif: c, r, me, h = motif(s, co, c, r, me, h)
        # usure des arêtes : normale arrondie comparée à la vraie
        geo = N("ShaderNodeNewGeometry"); bv = N("ShaderNodeBevel"); bv.samples = 4; bv.inputs["Radius"].default_value = rayon
        d = N("ShaderNodeVectorMath"); d.operation = "DOT_PRODUCT"; L(bv.outputs[0], d.inputs[0]); L(geo.outputs["Normal"], d.inputs[1]); arete = s.math("SUBTRACT", 1., d.outputs["Value"])
        ao = N("ShaderNodeAmbientOcclusion"); ao.samples = 4; ao.inputs["Distance"].default_value = rayon * 12; creux = s.math("SUBTRACT", 1., ao.outputs["AO"])
        if usure > 0:
            n2 = s.bruit(s.co, .55 / rayon * .5, 9, .72); w = s.rampe(s.math("ADD", s.math("MULTIPLY", s.math("MULTIPLY", arete, s.math("SUBTRACT", 1., creux)), 7. * usure), s.math("MULTIPLY", s.math("SUBTRACT", n2, .5), 1.5)), .42, .56)
            if rayures: w = s.math("MAXIMUM", w, s.math("MULTIPLY", s.griffes(rayures, .3 / rayon), .8))
            c = s.mix(w, c, _lin(sous[0])); r = s.mixf(w, r, sous[2]); me = s.mixf(w, me, sous[1]); h = s.math("SUBTRACT", h, s.math("MULTIPLY", w, .25))
        if rouille > 0:
            n3 = s.bruit(s.co, .16 / rayon, 10, .7); q = s.rampe(s.math("ADD", n3, s.math("ADD", s.math("MULTIPLY", creux, .35), s.math("MULTIPLY", arete, .6))), .74 - .3 * rouille, .86 - .3 * rouille)
            cr = s.mix(s.bruit(s.co, 1.2 / rayon, 6, .7), _lin("3a1c0f"), _lin("8c4a22")); c = s.mix(q, c, cr); r = s.mixf(q, r, .92); me = s.mixf(q, me, 0.); h = s.math("ADD", h, s.math("MULTIPLY", s.math("MULTIPLY", q, s.bruit(s.co, 3 / rayon, 5, .7)), .8))
        if sale > 0:
            n4 = s.bruit(s.co, .22 / rayon, 6, .65); z = s.math("MULTIPLY", s.rampe(s.math("ADD", creux, s.math("MULTIPLY", s.math("SUBTRACT", n4, .5), .7)), .25, .95), min(1., sale * 1.3)); c = s.mix(z, c, _lin(crasse)); r = s.mixf(z, r, .88); me = s.mixf(z, me, 0.)
        if poussiere > 0:
            se = N("ShaderNodeSeparateXYZ"); L(geo.outputs["Normal"], se.inputs[0]); p = s.math("MULTIPLY", s.rampe(s.math("ADD", se.outputs["Z"], s.math("SUBTRACT", s.bruit(s.co, .3 / rayon, 6, .6), .6)), .35, 1.), poussiere); c = s.mix(p, c, _lin("77695a")); r = s.mixf(p, r, .92); me = s.mixf(p, me, 0.)
        s.c, s.r, s.me = c, r, me
        bu = N("ShaderNodeBump"); bu.inputs["Strength"].default_value = 1.; bu.inputs["Distance"].default_value = rayon * .35; L(s.sock(h), bu.inputs["Height"]); bv2 = N("ShaderNodeBevel"); bv2.samples = 6; bv2.inputs["Radius"].default_value = rayon * .35; L(bu.outputs[0], bv2.inputs["Normal"])
        s.b = N("ShaderNodeBsdfPrincipled"); L(bv2.outputs[0], s.b.inputs["Normal"]); L(s.sockc(c), s.b.inputs["Base Color"]); L(s.sock(r), s.b.inputs["Roughness"]); L(s.sock(me), s.b.inputs["Metallic"])
        s.e = N("ShaderNodeEmission"); s.out = N("ShaderNodeOutputMaterial"); s.cible = N("ShaderNodeTexImage")
    def n(s, t): return s.nt.nodes.new(t)
    def l(s, a, b): s.nt.links.new(a, b)
    def sock(s, v):
        if isinstance(v, (int, float)): x = s.n("ShaderNodeValue"); x.outputs[0].default_value = v; return x.outputs[0]
        return v
    def sockc(s, v):
        if isinstance(v, (list, tuple)): x = s.n("ShaderNodeRGB"); x.outputs[0].default_value = v; return x.outputs[0]
        return v
    def _in(s, v, i):
        if isinstance(v, (int, float)): i.default_value = v if i.type == "VALUE" else (v, v, v, 1)
        elif isinstance(v, (list, tuple)): i.default_value = v
        else: s.l(v, i)
    def math(s, op, a, b=0., c=False):
        x = s.n("ShaderNodeMath"); x.operation = op; s._in(a, x.inputs[0]); s._in(b, x.inputs[1]); return x.outputs[0]
    def rampe(s, v, a, b):
        x = s.n("ShaderNodeMapRange"); x.interpolation_type = "SMOOTHSTEP"; s._in(v, x.inputs[0]); x.inputs[1].default_value = a; x.inputs[2].default_value = b; return x.outputs[0]
    def mix(s, k, a, b):
        x = s.n("ShaderNodeMix"); x.data_type = "RGBA"; s._in(k, x.inputs[0]); s._in(a, x.inputs[6]); s._in(b, x.inputs[7]); return x.outputs[2]
    def mul(s, a, k):
        x = s.n("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1; s._in(a, x.inputs[6]); x.inputs[7].default_value = (k, k, k, 1); return x.outputs[2]
    def mixf(s, k, a, b): return s.math("ADD", s.math("MULTIPLY", a, s.math("SUBTRACT", 1., k)), s.math("MULTIPLY", b, k))
    def bruit(s, co, e, det=6, rug=.6, dis=0.):
        x = s.n("ShaderNodeTexNoise"); s.l(co, x.inputs["Vector"]); x.inputs["Scale"].default_value = e; x.inputs["Detail"].default_value = det; x.inputs["Roughness"].default_value = rug; x.inputs["Distortion"].default_value = dis; return x.outputs[0]
    def voronoi(s, co, e, feat="F1", sortie=0):
        x = s.n("ShaderNodeTexVoronoi"); x.feature = feat; s.l(co, x.inputs["Vector"]); x.inputs["Scale"].default_value = e; return x.outputs[sortie]
    def echelle(s, co, e, rot=(0, 0, 0)):
        x = s.n("ShaderNodeMapping"); x.inputs["Scale"].default_value = e; x.inputs["Rotation"].default_value = rot; s.l(co, x.inputs[0]); return x.outputs[0]
    def onde(s, co, e, dis=0., axe="X", prof="SIN", det=2.):
        x = s.n("ShaderNodeTexWave"); s.l(co, x.inputs["Vector"]); x.bands_direction = axe; x.wave_profile = prof; x.inputs["Scale"].default_value = e; x.inputs["Distortion"].default_value = dis; x.inputs["Detail"].default_value = det; return x.outputs[1]
    def griffes(s, q, e):
        v = 0.
        for k, r in enumerate(((.4, .2, .9), (.1, .8, -.6), (.7, .3, 2.2))):
            b = s.bruit(s.echelle(s.co, (e * 14, e * .35, e * 14), r), 1., 2, .5); v = s.math("MAXIMUM", v, s.rampe(b, .86 - .13 * q, .88 - .13 * q))
        return v

def acier(nom="acier", col="85837e", rug=.42, **k): return M(nom, col, metal=1, rug=rug, **{**dict(var=.4, sale=.7, usure=.4, sous=("b5b2aa", 1, .28)), **k})
def peint(nom, col, **k): return M(nom, col, **{**dict(rug=.55, usure=.75, rouille=.18, sale=.65, rayures=.4, var=.25), **k})
def plastique(nom, col, **k): return M(nom, col, **{**dict(rug=.5, var=.15, usure=.35, sous=("6b6965", 0, .7), sale=.6, relief=.08, rayures=.3), **k})
def bois(nom, col="6d5236", col2="3b2817", e=1., axe="X", **k):
    """fibres étirées le long de l'axe, cernes, nœuds"""
    def f(s, co, c, r, me, h):
        g = {"X": (1, 14, 14), "Y": (14, 1, 14), "Z": (14, 14, 1)}[axe]; v = s.echelle(co, tuple(x * e for x in g)); fib = s.bruit(v, 5., 10, .68, .6); fin = s.bruit(v, 26., 5, .7)
        c = s.mix(s.rampe(fib, .34, .68), _lin(col), _lin(col2)); c = s.mix(s.math("MULTIPLY", s.rampe(fin, .52, .72), .55), c, _lin("1c120a")); return c, s.math("ADD", .62, s.math("MULTIPLY", fib, .25)), 0., s.math("ADD", s.math("MULTIPLY", fib, -.8), s.math("MULTIPLY", fin, -.5))
    return M(nom, col, motif=f, **{**dict(usure=.45, sous=("8f7552", 0, .8), sale=.6, crasse="120d08"), **k})
def tissu(nom, col, pas=700., gros=.6, **k):
    def f(s, co, c, r, me, h):
        a = s.onde(co, pas, 1.2, "X"); b = s.onde(co, pas, 1.2, "Y"); d = s.onde(co, pas, 1.2, "Z"); t = s.math("MULTIPLY", s.math("ADD", s.math("ADD", a, b), d), .33); return s.mix(s.math("MULTIPLY", t, .45), c, s.mul(c, .45)), .92, 0., s.math("MULTIPLY", t, gros)
    return M(nom, col, motif=f, **{**dict(rug=.92, usure=.35, sous=("9a958a", 0, .95), sale=.45, var=.4), **k})
def image(nom, w, h, dessin, **k):
    """étiquette : dessin(ImageDraw, w, h, police) sur une image posée à plat (voir decal)"""
    i = Image.new("RGB", (w, h), k.pop("fond", "#d9d2bd")); P = lambda t: ImageFont.truetype(GRAS, t); dessin(ImageDraw.Draw(i), w, h, P)
    b = bpy.data.images.new("img_" + nom, w, h); a = np.ones((h, w, 4), "f4"); a[..., :3] = np.asarray(i, "f4")[::-1] / 255; b.pixels.foreach_set(a.ravel()); b.pack()
    return M(nom, "ffffff", image=b, **{**dict(rug=.75, var=.35, sale=.35, usure=.25, sous=("b8ae98", 0, .9), relief=.05), **k})

# ================================================================ formes
def _pose(bm, mat, nom, lisse=35, garde=None):
    me = bpy.data.meshes.new(nom); bm.normal_update(); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(o)
    o.data.materials.append((mat.m if isinstance(mat, M) else mat)); PIECES.append(o)
    for p in me.polygons: p.use_smooth = True
    if lisse < 180: me.set_sharp_from_angle(angle=math.radians(lisse))
    return o
def _place(bm, c, rot):
    m = Matrix.Translation(Vector(c)) @ (Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() if len(rot) == 3 else Matrix.Identity(4)); bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
def boite(d, c=(0, 0, 0), mat=None, b=.004, seg=2, rot=(0, 0, 0), effile=None, bosse=0., decoupe=0):
    """pavé biseauté ; effile=(x,y) réduit le dessus ; bosse déforme légèrement (tôle cabossée)"""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        k = (1, 1) if not effile or v.co.z < 0 else effile; v.co = Vector((v.co.x * d[0] * k[0], v.co.y * d[1] * k[1], v.co.z * d[2]))
    if b > 0: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(b, min(d) * .49), segments=seg, profile=.5, affect="EDGES")
    if decoupe: bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > decoupe], cuts=3, use_grid_fill=True)
    if bosse:
        for v in bm.verts: v.co += Vector((noise.noise(v.co * 5 + Vector((3, 1, 7))), noise.noise(v.co * 5 + Vector((9, 4, 2))), noise.noise(v.co * 5))) * bosse
    _place(bm, c, rot); return _pose(bm, mat, "boite")
def tour(prof, mat, seg=32, c=(0, 0, 0), rot=(0, 0, 0), lisse=35, ferme=True, creneau=None):
    """solide de révolution autour de z : profil [(rayon, hauteur)…]"""
    bm = bmesh.new(); an = []
    for r, z in prof: an.append([bm.verts.new((max(r, 1e-6) * math.cos(2 * math.pi * i / seg), max(r, 1e-6) * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)] if r > 1e-5 else [bm.verts.new((0, 0, z))])
    for a, b in zip(an, an[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            if len(a) == 1 and len(b) == 1: break
            if len(a) == 1: bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1: bm.faces.new((a[i], a[j], b[0]))
            else: bm.faces.new((a[i], a[j], b[j], b[i]))
    if ferme:
        if len(an[0]) > 1: bm.faces.new(an[0][::-1])
        if len(an[-1]) > 1: bm.faces.new(an[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); _place(bm, c, rot); return _pose(bm, mat, "tour", lisse)
def cyl(r, h, c=(0, 0, 0), mat=None, axe="z", seg=24, b=.002, r2=None, lisse=35):
    r2 = r if r2 is None else r2; b = min(b, h * .45, r * .9); p = [(r - b, -h / 2), (r - b * .3, -h / 2 + b * .3), (r, -h / 2 + b), (r2, h / 2 - b), (r2 - b * .3, h / 2 - b * .3), (r2 - b, h / 2)] if b > 0 else [(r, -h / 2), (r2, h / 2)]
    return tour(p, mat, seg, c, {"z": (0, 0, 0), "x": (0, 90, 0), "y": (90, 0, 0)}[axe] if isinstance(axe, str) else axe, lisse)
def tube(pts, r, mat, seg=10, lissage=6, ferme=False, bouts=True, plat=1.):
    """tuyau le long d'une courbe ; r nombre ou liste"""
    P = [Vector(p) for p in pts]; n = len(P)
    if lissage:
        Q = []
        for i in range(n if ferme else n - 1):
            a, b, c, d = (P[(i + k) % n] if ferme else P[min(max(i + k, 0), n - 1)] for k in (-1, 0, 1, 2))
            for t in (j / lissage for j in range(lissage)): Q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        if not ferme: Q.append(P[-1])
        R = (lambda i: r) if not isinstance(r, (list, tuple)) else (lambda i: np.interp(i / lissage, range(len(r)), r)); P = Q
    else: R = (lambda i: r) if not isinstance(r, (list, tuple)) else (lambda i: r[i])
    n = len(P); bm = bmesh.new(); an = []; ref = None
    for i, p in enumerate(P):
        t = ((P[(i + 1) % n] - P[i - 1]) if ferme else (P[min(i + 1, n - 1)] - P[max(i - 1, 0)])).normalized()
        if ref is None: ref = t.orthogonal().normalized()
        ref = (ref - t * ref.dot(t)).normalized(); s = t.cross(ref); an.append([bm.verts.new(p + (ref * math.cos(2 * math.pi * k / seg) + s * math.sin(2 * math.pi * k / seg) * plat) * R(i)) for k in range(seg)])
    for i in range(n if ferme else n - 1):
        a, b = an[i], an[(i + 1) % n]
        for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    if not ferme and bouts: bm.faces.new(an[0][::-1]); bm.faces.new(an[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return _pose(bm, mat, "tube", 50)
def helice(R, pas, tours, r, mat, c=(0, 0, 0), seg=10, n=20, axe="z"):
    pts = [(R * math.cos(2 * math.pi * i / n), R * math.sin(2 * math.pi * i / n), pas * i / n) for i in range(int(tours * n) + 1)]
    M3 = Matrix.Rotation(math.pi / 2, 4, "Y") if axe == "x" else Matrix.Rotation(math.pi / 2, 4, "X") if axe == "y" else Matrix.Identity(4); return tube([M3 @ Vector(p) + Vector(c) for p in pts], r, mat, seg, 0)
def plaque(contour, ep, mat, c=(0, 0, 0), rot=(0, 0, 0), b=.001, trous=(), seg=2):
    """contour 2D extrudé (avec trous éventuels) et biseauté"""
    from mathutils.geometry import tessellate_polygon
    bm = bmesh.new(); L = [contour] + list(trous); pts = [Vector((x, y, 0)) for l in L for x, y in l]; V = [bm.verts.new((p.x, p.y, -ep / 2)) for p in pts]
    for t in tessellate_polygon([[Vector((x, y, 0)) for x, y in l] for l in L]):
        try: bm.faces.new([V[i] for i in t])
        except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bm.faces and sum(f.normal.z for f in bm.faces) > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bmesh.ops.dissolve_limit(bm, angle_limit=.01, verts=bm.verts, edges=bm.edges)
    g = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); bmesh.ops.translate(bm, vec=(0, 0, ep), verts=[v for v in g["geom"] if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if b > 0: bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > .9], offset=b, segments=seg, profile=.5, affect="EDGES", clamp_overlap=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); _place(bm, c, rot); return _pose(bm, mat, "plaque")
def decal(w, h, c, mat, rot=(90, 0, 0)):
    """étiquette plate ; rot par défaut : face vers -Y"""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("img"); v = [bm.verts.new((x * w / 2, y * h / 2, 0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f = bm.faces.new(v)
    for l, q in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = q
    _place(bm, c, rot); return _pose(bm, mat, "decal")
def nappe(f, nu, nv, mat, ep=0., ferme_u=False):
    """surface libre f(u,v) -> point, u et v de 0 à 1 ; ep : épaisseur"""
    bm = bmesh.new(); g = [[bm.verts.new(f(i / nu, j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]
    for i in range(nu):
        for j in range(nv): bm.faces.new((g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1]))
    o = _pose(bm, mat, "nappe", 60)
    if ep:
        m = o.modifiers.new("e", "SOLIDIFY"); m.thickness = ep; m.offset = 0; m.use_even_offset = False; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="e")
        for p in o.data.polygons: p.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(60))
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def roche(R, graine, mat, c=(0, 0, 0), sub=5, facettes=9, aplat=(1, 1, .78), fin=.05, rot=(0, 0, 0)):
    """caillou cassé : boule rabotée par des plans au hasard, puis grain"""
    rd = random.Random(graine); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); pl = []
    for _ in range(facettes * 3): d = Vector((rd.gauss(0, 1), rd.gauss(0, 1), rd.gauss(0, 1))).normalized(); pl.append((d, rd.uniform(.58, .86)))
    o = Vector((rd.uniform(0, 50), rd.uniform(0, 50), rd.uniform(0, 50)))
    for v in bm.verts:
        d = v.co.normalized(); k = min([1.] + [h / d.dot(q) for q, h in pl if d.dot(q) > .05]); k += noise.fractal(d * 2.2 + o, 1., 2., 5) * fin * 1.6 + noise.fractal(d * 9 + o, 1., 2., 4) * fin * .5; v.co = Vector((d.x * aplat[0], d.y * aplat[1], d.z * aplat[2])) * k * R
    _place(bm, c, rot); return _pose(bm, mat, "roche", 60)
def boulon(c, r, mat, axe="z", h=None):
    h = h or r * .7; return tour([(r, 0), (r, h * .8), (r * .86, h)], mat, 6, c, {"z": (0, 0, 0), "-z": (180, 0, 0), "-y": (90, 0, 0), "y": (-90, 0, 0), "x": (0, 90, 0), "-x": (0, -90, 0)}[axe])
def rivet(c, r, mat, axe="z"): return tour([(r, 0), (r * .85, r * .35), (r * .5, r * .55), (0, r * .62)], mat, 10, c, {"z": (0, 0, 0), "-y": (90, 0, 0), "y": (-90, 0, 0), "x": (0, 90, 0), "-x": (0, -90, 0)}[axe], 80)
def deplace(objs, c=(0, 0, 0), rot=(0, 0, 0)):
    m = Matrix.Translation(Vector(c)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
    for o in objs: o.data.transform(m)
    return objs
def depuis(n): return PIECES[n:]

# ================================================================ cuisson et écriture
def redresse(o):
    """retourne les morceaux dont les faces regardent vers l'intérieur : invisibles ou noirs dans le jeu"""
    bm = bmesh.new(); bm.from_mesh(o.data); cle = {}; tri = lambda p: tuple(round(x * 2e6) for x in p); pere = {}
    def rac(k):
        while pere[k] != k: pere[k] = pere[pere[k]]; k = pere[k]
        return k
    ar = {}
    for g in bm.faces:
        ks = [tri(v.co) for v in g.verts]
        for k in ks: pere.setdefault(k, k)
        for a, b in zip(ks, ks[1:] + ks[:1]): pere[rac(a)] = rac(b); e = (min(a, b), max(a, b)); ar[e] = ar.get(e, 0) + (a != b)
    iles = {}
    for g in bm.faces: iles.setdefault(rac(tri(g.verts[0].co)), []).append(g)
    bords = {rac(e[0]) for e, n in ar.items() if n == 1}; r = []
    for k, fs in iles.items():
        vs = [v.co for g in fs for v in g.verts]; c = sum(vs, Vector()) / len(vs); vol = sum((g.verts[0].co - c).dot((g.verts[i].co - c).cross(g.verts[i + 1].co - c)) for g in fs for i in range(1, len(g.verts) - 1)); plat = (sum((g.normal * g.calc_area() for g in fs), Vector()) / max(1e-12, sum(g.calc_area() for g in fs))).length
        if vol < 0 and (k not in bords or plat < .45): r += fs
    if r: bmesh.ops.reverse_faces(bm, faces=r); bm.to_mesh(o.data); print("REDRESSE", o.name, len(r))
    bm.free()
def ecrire(nom, dossier, tex=1024, tris=14000, lod=(.35, .12), reduire0=None):
    ob = [o for o in PIECES if o.name in bpy.data.objects]
    for o in ob:
        if "img" not in o.data.uv_layers: o.data.uv_layers.new(name="img")
        if o.data.uv_layers[0].name != "img": pass
    bpy.ops.object.select_all(action="DESELECT")
    for o in ob: o.select_set(True)
    bpy.context.view_layer.objects.active = ob[0]
    [redresse(x) for x in ob]
    if len(ob) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; me = o.data
    uv = me.uv_layers.new(name="UVMap"); me.uv_layers.active = uv
    nt = lambda: sum(len(p.vertices) - 2 for p in me.polygons)
    if nt() > tris:
        md = o.modifiers.new("d", "DECIMATE"); md.ratio = tris / nt(); bpy.ops.object.modifier_apply(modifier="d")
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=.003, area_weight=.2, scale_to_bounds=False); bpy.ops.uv.select_all(action="SELECT")
    try: bpy.ops.uv.pack_islands(rotate=True, margin=.004)
    except Exception as e: print("rangement", e)
    bpy.ops.object.mode_set(mode="OBJECT")
    co = np.array([v.co for v in me.vertices]); me.transform(Matrix.Translation(Vector((-(co[:, 0].min() + co[:, 0].max()) / 2, -(co[:, 1].min() + co[:, 1].max()) / 2, -co[:, 2].min())))) if False else None
    # sol neutre sous l'objet : l'ombre du dessous est cuite, pas celle du voisinage
    sc = bpy.context.scene; I = {}
    ms = [MATS[m.name] for m in me.materials]
    def passe(cle, quoi, type_, ech, tex=tex):
        im = bpy.data.images.new(cle, tex, tex, float_buffer=True); im.colorspace_settings.name = "Non-Color"; sc.cycles.samples = ech
        for m in ms:
            t = m.nt; m.cible.image = im; t.nodes.active = m.cible
            if quoi: t.links.new(m.sockc(getattr(m, quoi)), m.e.inputs["Color"]); t.links.new(m.e.outputs[0], m.out.inputs[0])
            else: t.links.new(m.b.outputs[0], m.out.inputs[0])
        bpy.ops.object.bake(type=type_, margin=8, use_clear=True); a = np.empty(tex * tex * 4, "f4"); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(tex, tex, 4)[::-1, :, :3]
    for m in ms: x = m.n("ShaderNodeCombineColor"); m.l(m.sock(m.r), x.inputs[0]); m.l(m.sock(m.me), x.inputs[1]); m.rm = x.outputs[0]
    gr = tex > 1024; c = passe("c", "c", "EMIT", 3 if gr else 5); q = passe("rm", "rm", "EMIT", 2 if gr else 4); r, me_ = q[..., 0], q[..., 1]; ao = passe("ao", None, "AO", 20, tex // 2)[..., 0]; n = passe("n", None, "NORMAL", 4 if gr else 6)
    d = f"{dossier}/{nom}"; os.makedirs(d, exist_ok=True); s = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype("u1"); sr = lambda x: np.where(x <= .0031308, x * 12.92, 1.055 * np.clip(x, 0, None) ** (1 / 2.4) - .055)
    Image.fromarray(s(sr(c))).save(f"{d}/{nom}_diff_hd.jpg", quality=92); Image.fromarray(s(n)).save(f"{d}/{nom}_nor_gl_hd.jpg", quality=94)
    ao = np.asarray(Image.fromarray(s(ao)).resize((tex, tex), Image.BICUBIC), "f4") / 255
    Image.fromarray(s(np.stack([me_, .25 + .75 * ao, np.zeros_like(ao), 1 - r], 2))).save(f"{d}/{nom}_vrai_mask_hd.png")
    me.uv_layers.remove(me.uv_layers["img"]); me.materials.clear(); co = np.array([v.co for v in me.vertices])
    me.transform(Matrix.Translation(Vector((-(co[:, 0].min() + co[:, 0].max()) / 2, -(co[:, 1].min() + co[:, 1].max()) / 2, -co[:, 2].min())))); o.name = nom + "_LOD0"; niv = [o]; t0 = nt()
    for k, q in enumerate(lod):
        if t0 * q < 80: break
        e = o.copy(); e.data = me.copy(); sc.collection.objects.link(e); e.name = f"{nom}_LOD{k + 1}"; md = e.modifiers.new("d", "DECIMATE"); md.ratio = q; bpy.ops.object.select_all(action="DESELECT"); e.select_set(True); bpy.context.view_layer.objects.active = e; bpy.ops.object.modifier_apply(modifier="d"); niv.append(e)
    bpy.ops.object.select_all(action="DESELECT")
    for e in niv: e.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{d}/{nom}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_anim=False, use_tspace=False, mesh_smooth_type="FACE")
    for e in niv[1:]: bpy.data.objects.remove(e)
    print("FORGE", nom, t0, "tris", [round(float(x), 3) for x in np.ptp(co, 0)], flush=True); return o

def photo(o, nom, dossier, sortie, taille=420, angle=(62, 0, 32)):
    """vérification : rend le modèle avec ses textures cuites, comme le jeu les lira"""
    sc = bpy.context.scene; d = f"{dossier}/{nom}/{nom}"; m = bpy.data.materials.new("vue"); m.use_nodes = True; nt = m.node_tree; b = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"); T = {}
    for k, f, cs in (("c", "_diff_hd.jpg", "sRGB"), ("n", "_nor_gl_hd.jpg", "Non-Color"), ("m", "_vrai_mask_hd.png", "Non-Color")):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + f); t.image.colorspace_settings.name = cs; t.image.alpha_mode = "CHANNEL_PACKED"; T[k] = t
    nt.links.new(T["c"].outputs[0], b.inputs["Base Color"]); s = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(T["m"].outputs[0], s.inputs[0]); nt.links.new(s.outputs[0], b.inputs["Metallic"]); iv = nt.nodes.new("ShaderNodeInvert"); nt.links.new(T["m"].outputs[1], iv.inputs[1]); nt.links.new(iv.outputs[0], b.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(T["n"].outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs["Normal"]); o.data.materials.clear(); o.data.materials.append(m)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.32, .37, .44, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
    D = max(o.dimensions); ce = Vector((0, 0, o.dimensions.z / 2)); R = Euler([math.radians(a) for a in angle]).to_matrix()
    ca = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", ca); sc.collection.objects.link(co); ca.lens = 70; co.location = ce + R @ Vector((0, 0, D * 2.9)); co.rotation_euler = R.to_euler(); ca.clip_start = D * .01; sc.camera = co
    for p, e, t in (((-1.6, -1.8, 2.4), 60, .5), ((2.2, .6, 1.2), 25, 1.2), ((-.5, 2.2, 1.6), 30, .8)):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e * D * D * 1.6; l.size = t * D; q = bpy.data.objects.new("l", l); sc.collection.objects.link(q); q.location = ce + Vector(p) * D; q.rotation_euler = (ce - q.location).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.mesh.primitive_plane_add(size=D * 12); so = bpy.context.object; ms = bpy.data.materials.new("sol"); ms.use_nodes = True; next(x for x in ms.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.16, .15, .14, 1); so.data.materials.append(ms)
    sc.render.resolution_x = sc.render.resolution_y = taille; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "AgX"; sc.render.filepath = f"{sortie}/{nom}.png"; bpy.ops.render.render(write_still=True)
